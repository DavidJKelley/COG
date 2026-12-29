// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using CogSdk.Crypto;
using CogSdk.Models;
using CogChain.Store;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace CogChain
{
    /// <summary>
    /// The COG ledger of one node: the blocks, the state they add up to, and the transactions waiting for the next block.
    /// <list type="bullet">
    /// <item>Submit checks a signed transaction against the state with the other pending transactions applied, and queues it.</item>
    /// <item>SealAsync (validators only) puts the pending transactions in a block, signs it and stores it.</item>
    /// <item>AcceptBlockAsync and ReplaceChainAsync take blocks from other validators, checking every hash, signature and rule.</item>
    /// <item>The query methods answer from the confirmed state (copies, so callers cannot change it).</item>
    /// </list>
    /// Consensus is proof of authority: only validators listed in genesis (or added by validator.add) may seal, they take turns
    /// by time slot, and when two chains differ the longer valid one wins. All blocks are kept in memory as well as in the store.
    /// Thread-safe.
    /// </summary>
    public sealed class CogLedger
    {
        #region Fields and construction

        private readonly ICogBlockStore _store;
        private readonly CogChainOptions _options;
        private readonly ILogger _logger;
        private readonly Func<DateTimeOffset> _clock;
        private readonly SemaphoreSlim _lock = new SemaphoreSlim(1, 1);
        private readonly List<CogBlock> _blocks = new List<CogBlock>();
        private readonly Dictionary<String, (Int64 Block, Int32 Position)> _locations = new Dictionary<String, (Int64, Int32)>(StringComparer.Ordinal);
        private readonly List<CogTransaction> _pending = new List<CogTransaction>();
        private CogState _state;
        private CogState _pendingState;

        /// <summary>Creates a ledger on a store; call InitializeAsync before anything else.</summary>
        public CogLedger(ICogBlockStore store, CogChainOptions options, ILogger<CogLedger>? logger = null, Func<DateTimeOffset>? clock = null)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _options = options ?? throw new ArgumentNullException(nameof(options));
            _logger = (ILogger?)logger ?? NullLogger.Instance;
            _clock = clock ?? (() => DateTimeOffset.UtcNow);
            _state = new CogState(options);
            _pendingState = _state;
        }

        /// <summary>The store's description.</summary>
        public String StoreDescription => _store.Describe();

        /// <summary>The settings.</summary>
        public CogChainOptions Options => _options;

        /// <summary>Whether InitializeAsync has run.</summary>
        public Boolean Initialized { get; private set; }

        #endregion

        #region Start-up

        /// <summary>
        /// Loads the stored blocks and replays them (checking each). With no blocks, creates genesis from the options; when
        /// the options name no validators, the given key becomes the only one. Returns the chain height.
        /// </summary>
        public async Task<Int64> InitializeAsync(CogKeyPair? nodeKey = null, CancellationToken cancellationToken = default)
        {
            await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                List<CogBlock> stored = await _store.LoadAsync(cancellationToken).ConfigureAwait(false);
                if (stored.Count == 0)
                {
                    List<CogValidatorInfo> validators = _options.Validators.Where(validator => !String.IsNullOrWhiteSpace(validator.PublicKey)).ToList();
                    if (validators.Count == 0)
                    {
                        if (nodeKey == null)
                        {
                            throw new InvalidOperationException("A new COG chain needs validators: set Cog:Validators or give the node a validator key.");
                        }
                        validators.Add(new CogValidatorInfo { Address = nodeKey.Address, PublicKey = nodeKey.PublicKey, Name = String.IsNullOrWhiteSpace(nodeKey.Name) ? Environment.MachineName : nodeKey.Name });
                    }
                    foreach (CogValidatorInfo validator in validators.Where(validator => String.IsNullOrWhiteSpace(validator.Address)))
                    {
                        validator.Address = CogAddress.FromPublicKey(validator.PublicKey);
                    }
                    CogBlock genesis = CogGenesis.Create(_options.ChainId, validators, _options.OpenRegistration, _clock(), "COG resource chain");
                    await _store.AppendAsync(genesis, cancellationToken).ConfigureAwait(false);
                    stored.Add(genesis);
                    _logger.LogInformation("Created COG chain {ChainId} with {Count} validator(s); genesis {Hash}", _options.ChainId, validators.Count, genesis.Hash);
                }

                (CogState state, String? error, Int64 failed) = Replay(stored);
                if (error != null)
                {
                    throw new InvalidDataException($"The stored COG chain is invalid at block {failed}: {error}");
                }
                Load(stored, state);
                Initialized = true;
                return _blocks.Count - 1;
            }
            finally
            {
                _lock.Release();
            }
        }

        /// <summary>Takes a replayed chain as the current one.</summary>
        private void Load(List<CogBlock> blocks, CogState state)
        {
            _blocks.Clear();
            _blocks.AddRange(blocks);
            _locations.Clear();
            foreach (CogBlock block in blocks)
            {
                IndexBlock(block);
            }
            _state = state;
            RebuildPending();
        }

        /// <summary>Records where each transaction of a block is.</summary>
        private void IndexBlock(CogBlock block)
        {
            for (Int32 position = 0; position < block.Transactions.Count; position++)
            {
                _locations[block.Transactions[position].Id] = (block.Index, position);
            }
        }

        #endregion

        #region Checking blocks

        /// <summary>Replays blocks from genesis; returns the state, or the first error and the block it was in.</summary>
        private (CogState State, String? Error, Int64 FailedBlock) Replay(IReadOnlyList<CogBlock> blocks)
        {
            CogState state = new CogState(_options);
            if (blocks.Count == 0)
            {
                return (state, "There is no genesis block.", 0);
            }
            String? genesisError = CheckGenesis(blocks[0]);
            if (genesisError != null)
            {
                return (state, genesisError, 0);
            }
            try
            {
                state.ApplyGenesis(blocks[0]);
            }
            catch (Exception exception) when (exception is CogValidationException || exception is InvalidDataException)
            {
                return (state, exception.Message, 0);
            }
            for (Int32 index = 1; index < blocks.Count; index++)
            {
                String? error = ApplyBlock(state, blocks[index - 1], blocks[index], checkFuture: false, inPlace: true);
                if (error != null)
                {
                    return (state, error, index);
                }
            }
            return (state, null, -1);
        }

        /// <summary>Checks a genesis block's shape and hash.</summary>
        private static String? CheckGenesis(CogBlock genesis)
        {
            if (genesis.Index != 0 || genesis.PreviousHash != CogGenesis.ZeroHash || genesis.Transactions.Count > 0 || String.IsNullOrWhiteSpace(genesis.GenesisData))
            {
                return "The first block is not a genesis block.";
            }
            if (genesis.Hash != genesis.ComputeHash() || genesis.MerkleRoot != genesis.ComputeMerkleRoot())
            {
                return "The genesis block's hash does not match its contents.";
            }
            return null;
        }

        /// <summary>
        /// Checks a block that follows previous against the state and applies it. Returns null, or what is wrong. Unless
        /// inPlace, the state is changed only when the whole block is valid; inPlace (replaying a whole chain, which is thrown
        /// away on the first error) skips the copy.
        /// </summary>
        private String? ApplyBlock(CogState state, CogBlock previous, CogBlock block, Boolean checkFuture, Boolean inPlace = false)
        {
            if (block.Index != previous.Index + 1)
            {
                return $"Block {block.Index} does not follow block {previous.Index}.";
            }
            if (block.PreviousHash != previous.Hash)
            {
                return "The block does not link to the previous block's hash.";
            }
            if (block.TimestampMs <= previous.TimestampMs)
            {
                return "The block is not later than the previous block.";
            }
            if (checkFuture && block.TimestampMs > _clock().ToUnixTimeMilliseconds() + _options.MaxClockSkewSeconds * 1000L)
            {
                return "The block is stamped in the future.";
            }
            if (block.GenesisData != null)
            {
                return "Only block 0 may carry genesis data.";
            }
            if (block.Transactions.Count == 0 || block.Transactions.Count > _options.MaxTransactionsPerBlock)
            {
                return $"A block holds 1 to {_options.MaxTransactionsPerBlock} transactions.";
            }
            if (block.MerkleRoot != block.ComputeMerkleRoot())
            {
                return "The block's Merkle root does not match its transactions.";
            }
            if (block.Hash != block.ComputeHash())
            {
                return "The block's hash does not match its header.";
            }
            CogValidatorInfo? validator = state.Validators.FirstOrDefault(item => item.Address == block.Validator);
            if (validator == null)
            {
                return "The block was sealed by " + block.Validator + ", which is not a validator.";
            }
            if (!CogKeyPair.Verify(validator.PublicKey, block.Hash, block.Signature))
            {
                return "The validator's signature on the block is not valid.";
            }
            CogState next = inPlace ? state : state.Clone();
            next.ExpireLeases(block.Timestamp);
            foreach (CogTransaction transaction in block.Transactions)
            {
                try
                {
                    next.Apply(transaction, block.Index, block.Timestamp);
                }
                catch (CogValidationException exception)
                {
                    return $"Transaction {transaction.Id} ({transaction.Type}): {exception.Message}";
                }
            }
            if (!inPlace)
            {
                state.ApplySnapshot(next);
            }
            return null;
        }

        #endregion

        #region Transactions

        /// <summary>Checks a signed transaction and queues it for the next block.</summary>
        public async Task<CogSubmitResult> SubmitAsync(CogTransaction transaction, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(transaction);
            await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                CogSubmitResult result = new CogSubmitResult { TransactionId = transaction.Id ?? String.Empty };
                if (_locations.TryGetValue(transaction.Id ?? String.Empty, out (Int64 Block, Int32 Position) location))
                {
                    result.Accepted = true;
                    result.Status = "confirmed";
                    result.Block = location.Block;
                    return result;
                }
                if (_pending.Any(item => item.Id == transaction.Id))
                {
                    result.Accepted = true;
                    result.Status = "pending";
                    return result;
                }
                if (_pending.Count >= _options.MaxPendingTransactions)
                {
                    result.Status = "rejected";
                    result.Error = "Too many transactions are waiting; try again shortly.";
                    return result;
                }
                CogState trial = _pendingState.Clone();
                DateTimeOffset now = NextBlockTime();
                trial.ExpireLeases(now);
                try
                {
                    trial.Apply(transaction, _blocks.Count, now);
                }
                catch (CogValidationException exception)
                {
                    result.Status = "rejected";
                    result.Error = exception.Message;
                    return result;
                }
                _pending.Add(transaction);
                _pendingState = trial;
                result.Accepted = true;
                result.Status = "pending";
                return result;
            }
            finally
            {
                _lock.Release();
            }
        }

        /// <summary>The transactions waiting for a block, oldest first.</summary>
        public IReadOnlyList<CogTransaction> GetPending()
        {
            _lock.Wait();
            try
            {
                return _pending.Select(CogState.Copy).ToList();
            }
            finally
            {
                _lock.Release();
            }
        }

        /// <summary>Re-checks the pending transactions against the current state, dropping those that no longer apply.</summary>
        private void RebuildPending()
        {
            CogState trial = _state.Clone();
            DateTimeOffset now = NextBlockTime();
            trial.ExpireLeases(now);
            List<CogTransaction> kept = new List<CogTransaction>();
            foreach (CogTransaction transaction in _pending)
            {
                if (_locations.ContainsKey(transaction.Id))
                {
                    continue;
                }
                try
                {
                    trial.Apply(transaction, _blocks.Count, now);
                    kept.Add(transaction);
                }
                catch (CogValidationException exception)
                {
                    _logger.LogInformation("Dropped pending COG transaction {Id}: {Error}", transaction.Id, exception.Message);
                }
            }
            _pending.Clear();
            _pending.AddRange(kept);
            _pendingState = trial;
        }

        /// <summary>The time the next block would get: now, but always after the last block.</summary>
        private DateTimeOffset NextBlockTime()
        {
            Int64 now = _clock().ToUnixTimeMilliseconds();
            Int64 last = _blocks.Count > 0 ? _blocks[^1].TimestampMs : 0;
            return DateTimeOffset.FromUnixTimeMilliseconds(Math.Max(now, last + 1));
        }

        #endregion

        #region Sealing

        /// <summary>
        /// Whether a validator should seal now: it is its turn (validators take turns by time slot of BlockIntervalSeconds),
        /// or the validator whose turn it was has let two slots pass. Always true with one validator.
        /// </summary>
        public Boolean IsTurnOf(String address)
        {
            _lock.Wait();
            try
            {
                List<CogValidatorInfo> validators = _state.Validators;
                Int32 position = validators.FindIndex(validator => validator.Address == address);
                if (position < 0)
                {
                    return false;
                }
                if (validators.Count == 1)
                {
                    return true;
                }
                Double interval = Math.Max(0.5, _options.BlockIntervalSeconds);
                Int64 slot = (Int64)(_clock().ToUnixTimeMilliseconds() / (interval * 1000));
                if (slot % validators.Count == position)
                {
                    return true;
                }
                // The validator whose turn it is may be down: anyone may seal once the chain has been quiet for 3 slots.
                Int64 lastMs = _blocks.Count > 0 ? _blocks[^1].TimestampMs : 0;
                return _pending.Count > 0 && _clock().ToUnixTimeMilliseconds() - lastMs > interval * 3000 * Math.Max(1, position);
            }
            finally
            {
                _lock.Release();
            }
        }

        /// <summary>
        /// Seals the pending transactions into a new block signed by the validator key and stores it. Returns the block, or
        /// null when nothing is pending. Throws when the key is not a validator's.
        /// </summary>
        public async Task<CogBlock?> SealAsync(CogKeyPair validatorKey, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(validatorKey);
            await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                if (!_state.Validators.Any(validator => validator.Address == validatorKey.Address))
                {
                    throw new InvalidOperationException("This node's key is not a validator of the chain.");
                }
                if (_pending.Count == 0)
                {
                    return null;
                }
                CogBlock previous = _blocks[^1];
                DateTimeOffset time = NextBlockTime();
                CogState next = _state.Clone();
                next.ExpireLeases(time);
                List<CogTransaction> included = new List<CogTransaction>();
                foreach (CogTransaction transaction in _pending.Take(_options.MaxTransactionsPerBlock))
                {
                    try
                    {
                        next.Apply(transaction, previous.Index + 1, time);
                        included.Add(transaction);
                    }
                    catch (CogValidationException exception)
                    {
                        _logger.LogInformation("Left COG transaction {Id} out of the block: {Error}", transaction.Id, exception.Message);
                    }
                }
                if (included.Count == 0)
                {
                    _pending.Clear();
                    RebuildPending();
                    return null;
                }
                CogBlock block = new CogBlock
                {
                    Index = previous.Index + 1,
                    PreviousHash = previous.Hash,
                    TimestampMs = time.ToUnixTimeMilliseconds(),
                    Validator = validatorKey.Address,
                    Transactions = included
                };
                block.MerkleRoot = block.ComputeMerkleRoot();
                block.Hash = block.ComputeHash();
                block.Signature = validatorKey.Sign(block.Hash);

                await _store.AppendAsync(block, cancellationToken).ConfigureAwait(false);
                _blocks.Add(block);
                IndexBlock(block);
                _state = next;
                _pending.RemoveAll(transaction => _locations.ContainsKey(transaction.Id));
                RebuildPending();
                return block;
            }
            finally
            {
                _lock.Release();
            }
        }

        #endregion

        #region Blocks from peers

        /// <summary>Takes a block another validator sealed, when it is the next one and valid.</summary>
        public async Task<(CogBlockAcceptance Result, String Error)> AcceptBlockAsync(CogBlock block, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(block);
            await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                Int64 height = _blocks.Count - 1;
                if (block.Index <= height)
                {
                    return _blocks[(Int32)block.Index].Hash == block.Hash ? (CogBlockAcceptance.Known, String.Empty) : (CogBlockAcceptance.Fork, "This node has a different block " + block.Index + ".");
                }
                if (block.Index > height + 1)
                {
                    return (CogBlockAcceptance.Ahead, $"This node is at block {height}; the block is {block.Index}.");
                }
                CogState state = _state.Clone();
                String? error = ApplyBlock(state, _blocks[^1], block, checkFuture: true);
                if (error != null)
                {
                    return (block.PreviousHash != _blocks[^1].Hash ? CogBlockAcceptance.Fork : CogBlockAcceptance.Invalid, error);
                }
                await _store.AppendAsync(block, cancellationToken).ConfigureAwait(false);
                _blocks.Add(block);
                IndexBlock(block);
                _state = state;
                RebuildPending();
                return (CogBlockAcceptance.Accepted, String.Empty);
            }
            finally
            {
                _lock.Release();
            }
        }

        /// <summary>
        /// Replaces this chain with a peer's when the peer's is longer, starts from the same genesis and is valid throughout.
        /// Transactions of the dropped blocks go back to pending when they still apply. Returns whether it was replaced.
        /// </summary>
        public async Task<(Boolean Replaced, String Error)> ReplaceChainAsync(IReadOnlyList<CogBlock> blocks, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(blocks);
            await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                if (blocks.Count <= _blocks.Count)
                {
                    return (false, "The other chain is not longer.");
                }
                if (blocks[0].Hash != _blocks[0].Hash)
                {
                    return (false, "The other chain has a different genesis block.");
                }
                (CogState state, String? error, Int64 failed) = Replay(blocks);
                if (error != null)
                {
                    return (false, $"The other chain is invalid at block {failed}: {error}");
                }
                Int64 common = 0;
                while (common < _blocks.Count && _blocks[(Int32)common].Hash == blocks[(Int32)common].Hash)
                {
                    common++;
                }
                List<CogTransaction> orphaned = _blocks.Skip((Int32)common).SelectMany(block => block.Transactions).ToList();
                await _store.ReplaceFromAsync(common, blocks.Skip((Int32)common).ToList(), cancellationToken).ConfigureAwait(false);
                List<CogTransaction> pending = orphaned.Concat(_pending).ToList();
                _pending.Clear();
                _pending.AddRange(pending);
                Load(blocks.ToList(), state);
                _logger.LogWarning("Replaced the COG chain from block {Common}: now at {Height}", common, _blocks.Count - 1);
                return (true, String.Empty);
            }
            finally
            {
                _lock.Release();
            }
        }

        /// <summary>Checks the whole chain again from genesis.</summary>
        public CogChainVerification Verify()
        {
            List<CogBlock> blocks;
            _lock.Wait();
            try
            {
                blocks = _blocks.ToList();
            }
            finally
            {
                _lock.Release();
            }
            return VerifyBlocks(blocks, _options);
        }

        /// <summary>Checks a list of blocks from genesis (CogCli checks a chain downloaded from a node this way).</summary>
        public static CogChainVerification VerifyBlocks(IReadOnlyList<CogBlock> blocks, CogChainOptions? options = null)
        {
            CogLedger checker = new CogLedger(new InMemoryCogBlockStore(), options ?? new CogChainOptions());
            (CogState _, String? error, Int64 failed) = checker.Replay(blocks);
            return new CogChainVerification
            {
                Valid = error == null,
                Blocks = blocks.Count,
                Transactions = blocks.Sum(block => (Int64)block.Transactions.Count),
                FailedBlock = error == null ? null : failed,
                Error = error ?? String.Empty,
                LastHash = error == null && blocks.Count > 0 ? blocks[^1].Hash : (failed > 0 ? blocks[(Int32)failed - 1].Hash : String.Empty)
            };
        }

        #endregion

        #region Queries

        /// <summary>Runs a read against the confirmed state under the lock.</summary>
        private T Read<T>(Func<CogState, IReadOnlyList<CogBlock>, T> read)
        {
            _lock.Wait();
            try
            {
                return read(_state, _blocks);
            }
            finally
            {
                _lock.Release();
            }
        }

        /// <summary>Index of the newest block.</summary>
        public Int64 Height => Read((_, blocks) => (Int64)blocks.Count - 1);

        /// <summary>The chain's id.</summary>
        public String ChainId => Read((state, _) => state.ChainId);

        /// <summary>The chain's status.</summary>
        public CogChainStatus GetStatus(String nodeAddress = "")
        {
            DateTimeOffset now = _clock();
            return Read((state, blocks) => new CogChainStatus
            {
                ChainId = state.ChainId,
                Height = blocks.Count - 1,
                LastHash = blocks[^1].Hash,
                LastBlockUtc = blocks[^1].Timestamp,
                GenesisHash = blocks[0].Hash,
                Pending = _pending.Count,
                Accounts = state.Accounts.Count,
                Resources = state.Resources.Values.Count(resource => resource.Status != CogResourceStatuses.Retired),
                ActiveGrants = state.Grants.Values.Count(grant => grant.IsActive(now)),
                ActiveLeases = state.Leases.Values.Count(lease => lease.Status == CogLeaseStatuses.Active && lease.ExpiresUtc > now),
                ActiveInstances = state.Instances.Values.Count(instance => instance.Status == CogInstanceStatuses.Active && (instance.ExpiresUtc == null || instance.ExpiresUtc > now)),
                Transactions = _locations.Count,
                Validators = state.Validators.Select(CogState.Copy).ToList(),
                NodeAddress = nodeAddress,
                OpenRegistration = state.OpenRegistration
            });
        }

        /// <summary>The validators.</summary>
        public List<CogValidatorInfo> GetValidators()
        {
            return Read((state, _) => state.Validators.Select(CogState.Copy).ToList());
        }

        /// <summary>Whether an address is a validator now.</summary>
        public Boolean IsValidator(String address)
        {
            return Read((state, _) => state.Validators.Any(validator => validator.Address == address));
        }

        /// <summary>Blocks from an index on.</summary>
        public List<CogBlock> GetBlocks(Int64 from, Int32 limit)
        {
            return Read((_, blocks) => blocks.Skip((Int32)Math.Clamp(from, 0, blocks.Count)).Take(Math.Clamp(limit, 1, 1000)).ToList());
        }

        /// <summary>The newest blocks, newest first.</summary>
        public List<CogBlock> GetLatestBlocks(Int32 limit)
        {
            return Read((_, blocks) => blocks.AsEnumerable().Reverse().Take(Math.Clamp(limit, 1, 500)).ToList());
        }

        /// <summary>A block by index or hash, or null.</summary>
        public CogBlock? GetBlock(String indexOrHash)
        {
            return Read((_, blocks) =>
            {
                if (Int64.TryParse(indexOrHash, out Int64 index))
                {
                    return index >= 0 && index < blocks.Count ? blocks[(Int32)index] : null;
                }
                return blocks.FirstOrDefault(block => String.Equals(block.Hash, indexOrHash, StringComparison.OrdinalIgnoreCase));
            });
        }

        /// <summary>A transaction, pending or confirmed, or null.</summary>
        public CogTransactionInfo? GetTransaction(String id)
        {
            return Read((_, blocks) =>
            {
                if (_locations.TryGetValue(id, out (Int64 Block, Int32 Position) location))
                {
                    CogBlock block = blocks[(Int32)location.Block];
                    return new CogTransactionInfo { Status = "confirmed", Block = block.Index, BlockHash = block.Hash, ConfirmedUtc = block.Timestamp, Transaction = block.Transactions[location.Position] };
                }
                CogTransaction? pending = _pending.FirstOrDefault(transaction => transaction.Id == id);
                return pending == null ? null : new CogTransactionInfo { Status = "pending", Transaction = pending };
            });
        }

        /// <summary>Confirmed transactions, newest first, filtered by sender (or an address in the payload) and type.</summary>
        public List<CogTransactionInfo> GetTransactions(String? address, String? type, Int32 limit)
        {
            return Read((_, blocks) =>
            {
                List<CogTransactionInfo> found = new List<CogTransactionInfo>();
                for (Int32 index = blocks.Count - 1; index >= 0 && found.Count < limit; index--)
                {
                    CogBlock block = blocks[index];
                    for (Int32 position = block.Transactions.Count - 1; position >= 0 && found.Count < limit; position--)
                    {
                        CogTransaction transaction = block.Transactions[position];
                        if (!String.IsNullOrEmpty(type) && transaction.Type != type)
                        {
                            continue;
                        }
                        if (!String.IsNullOrEmpty(address) && transaction.Sender != address && !transaction.Payload.Contains(address, StringComparison.Ordinal))
                        {
                            continue;
                        }
                        found.Add(new CogTransactionInfo { Status = "confirmed", Block = block.Index, BlockHash = block.Hash, ConfirmedUtc = block.Timestamp, Transaction = transaction });
                    }
                }
                return found;
            });
        }

        /// <summary>An account's confirmed nonce and the nonce of its next transaction (after pending ones).</summary>
        public (Int64 Confirmed, Int64 Next) GetNonce(String address)
        {
            return Read((state, _) =>
            {
                Int64 confirmed = state.Accounts.TryGetValue(address, out CogAccount? account) ? account.Nonce : 0;
                Int64 pending = _pendingState.Accounts.TryGetValue(address, out CogAccount? pendingAccount) ? pendingAccount.Nonce : 0;
                return (confirmed, Math.Max(confirmed, pending) + 1);
            });
        }

        /// <summary>An account, or null.</summary>
        public CogAccount? GetAccount(String address)
        {
            return Read((state, _) => state.Accounts.TryGetValue(address, out CogAccount? account) ? CogState.Copy(account) : null);
        }

        /// <summary>Accounts, optionally of a kind.</summary>
        public List<CogAccount> GetAccounts(String? kind, Int32 limit)
        {
            return Read((state, _) => state.Accounts.Values.Where(account => String.IsNullOrEmpty(kind) || account.Kind == kind)
                .OrderBy(account => account.RegisteredBlock).ThenBy(account => account.Address).Take(limit).Select(CogState.Copy).ToList());
        }

        /// <summary>A resource, or null.</summary>
        public CogResource? GetResource(String resourceId)
        {
            return Read((state, _) => state.Resources.TryGetValue(resourceId, out CogResource? resource) ? CogState.Copy(resource) : null);
        }

        /// <summary>Every resource (the API filters by query and visibility).</summary>
        public List<CogResource> GetResources()
        {
            return Read((state, _) => state.Resources.Values.OrderBy(resource => resource.ResourceId, StringComparer.Ordinal).Select(CogState.Copy).ToList());
        }

        /// <summary>Grants on a resource (including "*" grants that cover it), or held by an account.</summary>
        public List<CogGrant> GetGrants(String? resourceId = null, String? grantee = null)
        {
            return Read((state, _) => state.Grants.Values
                .Where(grant => resourceId == null || grant.ResourceId == resourceId
                    || (grant.ResourceId == "*" && state.Resources.TryGetValue(resourceId, out CogResource? resource) && resource.Owner == grant.Grantor))
                .Where(grant => grantee == null || grant.Grantee == grantee)
                .OrderBy(grant => grant.GrantedBlock).Select(CogState.Copy).ToList());
        }

        /// <summary>A grant, or null.</summary>
        public CogGrant? GetGrant(String grantId)
        {
            return Read((state, _) => state.Grants.TryGetValue(grantId, out CogGrant? grant) ? CogState.Copy(grant) : null);
        }

        /// <summary>Leases on a resource and/or of a holder.</summary>
        public List<CogLease> GetLeases(String? resourceId = null, String? holder = null, Boolean activeOnly = false)
        {
            DateTimeOffset now = _clock();
            return Read((state, _) => state.Leases.Values
                .Where(lease => (resourceId == null || lease.ResourceId == resourceId) && (holder == null || lease.Holder == holder))
                .Where(lease => !activeOnly || (lease.Status == CogLeaseStatuses.Active && lease.ExpiresUtc > now))
                .OrderByDescending(lease => lease.OpenedBlock).Select(CogState.Copy).ToList());
        }

        /// <summary>A lease, or null.</summary>
        public CogLease? GetLease(String leaseId)
        {
            return Read((state, _) => state.Leases.TryGetValue(leaseId, out CogLease? lease) ? CogState.Copy(lease) : null);
        }

        /// <summary>Usage reported for a resource, newest first.</summary>
        public List<CogUsageRecord> GetUsage(String resourceId, Int32 limit)
        {
            return Read((state, _) => state.Usage.Where(record => record.ResourceId == resourceId).Reverse().Take(limit).Select(CogState.Copy).ToList());
        }

        /// <summary>A registered instance, or null.</summary>
        public CogInstance? GetInstance(String instanceId)
        {
            return Read((state, _) => state.Instances.TryGetValue(instanceId, out CogInstance? instance) ? CogState.Copy(instance) : null);
        }

        /// <summary>Registered instances, optionally of a product and in a status.</summary>
        public List<CogInstance> GetInstances(String? product, String? status, Int32 limit)
        {
            return Read((state, _) => state.Instances.Values
                .Where(instance => (product == null || instance.Product == product) && (status == null || instance.Status == status))
                .OrderBy(instance => instance.InstanceId, StringComparer.Ordinal).Take(limit).Select(CogState.Copy).ToList());
        }

        /// <summary>Whether the license key with this address is good for the product now.</summary>
        public CogLicenseDecision CheckLicense(String address, String product)
        {
            DateTimeOffset now = _clock();
            return Read((state, blocks) =>
            {
                CogLicenseDecision decision = state.DecideLicense(address, product, now);
                decision.Height = blocks.Count - 1;
                return decision;
            });
        }

        /// <summary>Whether an account may do something with a resource now.</summary>
        public CogAccessDecision CheckAccess(String resourceId, String address, String permission)
        {
            DateTimeOffset now = _clock();
            return Read((state, blocks) =>
            {
                CogAccessDecision decision = state.Decide(resourceId, address, permission, now);
                decision.Height = blocks.Count - 1;
                return decision;
            });
        }

        #endregion
    }
}
