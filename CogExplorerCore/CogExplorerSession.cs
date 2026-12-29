// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using System.Globalization;
using CogSdk.Client;
using CogSdk.Crypto;
using CogSdk.Models;

namespace CogExplorerCore
{
    /// <summary>
    /// CogExplorer's connection to a COG node and its open wallet key. Without a key it shows what anyone may see (blocks,
    /// transactions, public resources, accounts); with a wallet key open, requests are signed, so it also shows the key's
    /// private resources, grants and leases, and the wallet actions and signed API calls work.
    /// </summary>
    public sealed class CogExplorerSession : Notifier, IDisposable
    {
        #region Fields and construction

        private CogClient _client;
        private CogKeyPair? _key;
        private WalletEntry? _walletEntry;
        private CogAccount? _account;
        private readonly Func<DateTimeOffset> _clock;

        /// <summary>Creates the session for the options (no wallet key open).</summary>
        public CogExplorerSession(CogExplorerOptions options, Func<DateTimeOffset>? clock = null)
        {
            Options = options ?? throw new ArgumentNullException(nameof(options));
            Wallet = new CogWallet(options.ResolvedWalletFolder);
            _clock = clock ?? (() => DateTimeOffset.UtcNow);
            _client = NewClient(null);
        }

        /// <summary>The settings.</summary>
        public CogExplorerOptions Options { get; }

        /// <summary>The wallet folder.</summary>
        public CogWallet Wallet { get; }

        /// <summary>The client (signing with the open key, if any).</summary>
        public CogClient Client => _client;

        /// <summary>The open key, or null.</summary>
        public CogKeyPair? Key => _key;

        /// <summary>The open wallet entry, or null.</summary>
        public WalletEntry? WalletEntry => _walletEntry;

        /// <summary>The open key's account on the chain (null when none is open or it is not registered).</summary>
        public CogAccount? Account { get => _account; private set => Set(ref _account, value); }

        /// <summary>Whether a wallet key is open.</summary>
        public Boolean HasWallet => _key != null;

        /// <summary>For the command deck: the open key's name and address, or "No wallet open".</summary>
        public String WalletText => _walletEntry == null ? "No wallet open" : $"{_walletEntry.Name} · {ExplorerFormat.Short(_walletEntry.Address, 16)}";

        /// <summary>A new client signing with the key.</summary>
        private CogClient NewClient(CogKeyPair? key)
        {
            return new CogClient(new Uri(Options.CogApiUrl), key, TimeSpan.FromSeconds(Math.Max(1, Options.TimeoutSeconds)))
            {
                ConfirmationTimeout = TimeSpan.FromSeconds(Math.Max(5, Options.ConfirmationTimeoutSeconds))
            };
        }

        #endregion

        #region Wallet

        /// <summary>Opens a wallet key (its password when protected) and reads its account.</summary>
        public async Task OpenWalletAsync(WalletEntry entry, String? password, CancellationToken cancellationToken = default)
        {
            CogKeyPair key = Wallet.Open(entry, password);
            CloseWallet();
            _key = key;
            _walletEntry = entry;
            _client.Dispose();
            _client = NewClient(key);
            Changed(nameof(HasWallet));
            Changed(nameof(WalletText));
            await RefreshAccountAsync(cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Closes the wallet key: back to looking only.</summary>
        public void CloseWallet()
        {
            if (_key == null)
            {
                return;
            }
            _client.Dispose();
            _client = NewClient(null);
            _key.Dispose();
            _key = null;
            _walletEntry = null;
            Account = null;
            Changed(nameof(HasWallet));
            Changed(nameof(WalletText));
        }

        /// <summary>Reads the open key's account again.</summary>
        public async Task RefreshAccountAsync(CancellationToken cancellationToken = default)
        {
            Account = _key == null ? null : await _client.GetAccountAsync(_key.Address, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>What the open key has on the chain: its account, resources it owns, grants and leases it holds.</summary>
        public async Task<WalletSummary> WalletSummaryAsync(CancellationToken cancellationToken = default)
        {
            CogKeyPair key = _key ?? throw new InvalidOperationException("Open a wallet key first.");
            await RefreshAccountAsync(cancellationToken).ConfigureAwait(false);
            WalletSummary summary = new WalletSummary { Address = key.Address, PublicKey = key.PublicKey, Account = Account };
            if (Account == null)
            {
                return summary;
            }
            summary.Owned = await _client.GetResourcesAsync(new CogResourceQuery { Owner = key.Address, IncludeRetired = true, Limit = Options.ListLimit }, cancellationToken).ConfigureAwait(false);
            summary.Grants = await _client.GetAccountGrantsAsync(key.Address, cancellationToken).ConfigureAwait(false);
            summary.Leases = await _client.GetAccountLeasesAsync(key.Address, cancellationToken).ConfigureAwait(false);
            return summary;
        }

        #endregion

        #region Lists

        /// <summary>The chain's status.</summary>
        public Task<CogChainStatus> StatusAsync(CancellationToken cancellationToken = default)
        {
            return _client.GetStatusAsync(cancellationToken);
        }

        /// <summary>The newest blocks (or a page from an index), newest first.</summary>
        public async Task<List<ExplorerRow>> BlockRowsAsync(Int64? from = null, CancellationToken cancellationToken = default)
        {
            List<CogBlock> blocks = from == null
                ? await _client.GetLatestBlocksAsync(Options.BlockPageSize, cancellationToken).ConfigureAwait(false)
                : (await _client.GetBlocksAsync(from.Value, Options.BlockPageSize, cancellationToken).ConfigureAwait(false)).AsEnumerable().Reverse().ToList();
            DateTimeOffset now = _clock();
            return blocks.Select(block => new ExplorerRow("block", block.Index.ToString(CultureInfo.InvariantCulture), "#" + block.Index,
                block.Index == 0 ? "genesis" : block.Transactions.Count + " tx", ExplorerFormat.Ago(now - block.Timestamp),
                $"{block.Hash}\nSealed {block.Timestamp:u} by {(block.Index == 0 ? "genesis" : block.Validator)}")).ToList();
        }

        /// <summary>The newest transactions, of an address and/or a type.</summary>
        public async Task<List<ExplorerRow>> TransactionRowsAsync(String? address = null, String? type = null, CancellationToken cancellationToken = default)
        {
            List<CogTransactionInfo> transactions = await _client.GetTransactionsAsync(address, type, Options.ListLimit, cancellationToken).ConfigureAwait(false);
            return transactions.Select(TransactionRow).ToList();
        }

        /// <summary>Transactions waiting for a block.</summary>
        public async Task<List<ExplorerRow>> PendingRowsAsync(CancellationToken cancellationToken = default)
        {
            List<CogTransaction> pending = await _client.GetPendingAsync(cancellationToken).ConfigureAwait(false);
            return pending.Select(transaction => TransactionRow(new CogTransactionInfo { Status = "pending", Transaction = transaction })).ToList();
        }

        /// <summary>Resources matching the query.</summary>
        public async Task<List<ExplorerRow>> ResourceRowsAsync(CogResourceQuery? query = null, CancellationToken cancellationToken = default)
        {
            CogResourceQuery q = query ?? new CogResourceQuery();
            q.Limit = Math.Min(q.Limit <= 0 ? Options.ListLimit : q.Limit, Options.ListLimit);
            List<CogResource> resources = await _client.GetResourcesAsync(q, cancellationToken).ConfigureAwait(false);
            return resources.Select(ResourceRow).ToList();
        }

        /// <summary>Accounts, optionally of a kind.</summary>
        public async Task<List<ExplorerRow>> AccountRowsAsync(String? kind = null, CancellationToken cancellationToken = default)
        {
            List<CogAccount> accounts = await _client.GetAccountsAsync(kind, Options.ListLimit, cancellationToken).ConfigureAwait(false);
            return accounts.Select(account => new ExplorerRow("account", account.Address, account.Name.Length > 0 ? account.Name : ExplorerFormat.Short(account.Address, 16),
                account.Kind + (account.Validator ? ", validator" : account.Admin ? ", admin" : "") + (account.Disabled ? ", disabled" : ""),
                ExplorerFormat.Short(account.Address, 16), account.Address + (account.Description.Length > 0 ? "\n" + account.Description : ""))).ToList();
        }

        /// <summary>The open key's resources, grants and leases as rows.</summary>
        public async Task<List<ExplorerRow>> WalletRowsAsync(CancellationToken cancellationToken = default)
        {
            WalletSummary summary = await WalletSummaryAsync(cancellationToken).ConfigureAwait(false);
            DateTimeOffset now = _clock();
            List<ExplorerRow> rows = new List<ExplorerRow>();
            rows.AddRange(summary.Owned.Select(ResourceRow));
            rows.AddRange(summary.Grants.Select(grant => new ExplorerRow("grant", grant.GrantId, grant.ResourceId,
                grant.Revoked ? "revoked" : grant.IsActive(now) ? "grant" : "expired", String.Join(",", grant.Permissions), grant.GrantId)));
            rows.AddRange(summary.Leases.Select(lease => new ExplorerRow("lease", lease.LeaseId, lease.ResourceId,
                lease.Status == CogLeaseStatuses.Active && lease.ExpiresUtc <= now ? CogLeaseStatuses.Expired : "lease " + lease.Status,
                ExplorerFormat.Amounts(lease.Amounts, "whole"), lease.LeaseId + "\nuntil " + lease.ExpiresUtc.ToString("u", CultureInfo.InvariantCulture))));
            return rows;
        }

        /// <summary>A row for a transaction.</summary>
        private ExplorerRow TransactionRow(CogTransactionInfo info)
        {
            CogTransaction transaction = info.Transaction;
            return new ExplorerRow("transaction", transaction.Id, ExplorerFormat.Describe(transaction), transaction.Type,
                info.Block == null ? "pending" : "#" + info.Block, transaction.Id + "\nfrom " + transaction.Sender);
        }

        /// <summary>A row for a resource.</summary>
        private static ExplorerRow ResourceRow(CogResource resource)
        {
            return new ExplorerRow("resource", resource.ResourceId, resource.ResourceId, resource.Status,
                resource.Kind + " · " + ExplorerFormat.Amounts(resource.Capacity, "—"), resource.Name + (resource.Endpoint.Length > 0 ? "\n" + resource.Endpoint : ""));
        }

        #endregion

        #region Opening items

        /// <summary>Opens an item by kind and id; null when it does not exist (or may not be seen).</summary>
        public async Task<ExplorerDetail?> OpenAsync(String kind, String id, CancellationToken cancellationToken = default)
        {
            switch (kind)
            {
                case "block":
                    CogBlock? block = await _client.GetBlockAsync(id, cancellationToken).ConfigureAwait(false);
                    return block == null ? null : BlockDetail(block);
                case "transaction":
                    CogTransactionInfo? transaction = await _client.GetTransactionAsync(id, cancellationToken).ConfigureAwait(false);
                    return transaction == null ? null : TransactionDetail(transaction);
                case "resource":
                    CogResource? resource = await _client.GetResourceAsync(id, cancellationToken).ConfigureAwait(false);
                    return resource == null ? null : ResourceDetail(resource);
                case "account":
                    CogAccount? account = await _client.GetAccountAsync(id, cancellationToken).ConfigureAwait(false);
                    return account == null ? null : AccountDetail(account);
                case "grant":
                    CogGrant? grant = _key == null ? null : await _client.GetGrantAsync(id, cancellationToken).ConfigureAwait(false);
                    return grant == null ? null : GrantDetail(grant);
                case "lease":
                    CogLease? lease = _key == null ? null : await _client.GetLeaseAsync(id, cancellationToken).ConfigureAwait(false);
                    return lease == null ? null : LeaseDetail(lease);
                default:
                    return null;
            }
        }

        /// <summary>
        /// Finds what the text names: a block index, an address (cog...), a transaction id or block hash (64 hex), a grant or
        /// lease id, or a resource id. Null when nothing matches.
        /// </summary>
        public async Task<ExplorerDetail?> SearchAsync(String text, CancellationToken cancellationToken = default)
        {
            String query = (text ?? String.Empty).Trim();
            if (query.Length == 0)
            {
                return null;
            }
            if (Int64.TryParse(query.TrimStart('#'), NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
            {
                return await OpenAsync("block", query.TrimStart('#'), cancellationToken).ConfigureAwait(false);
            }
            if (CogAddress.IsValid(query.ToLowerInvariant()))
            {
                return await OpenAsync("account", query.ToLowerInvariant(), cancellationToken).ConfigureAwait(false);
            }
            if (query.Length == 64 && query.All(Uri.IsHexDigit))
            {
                return await OpenAsync("transaction", query.ToLowerInvariant(), cancellationToken).ConfigureAwait(false)
                    ?? await OpenAsync("block", query.ToLowerInvariant(), cancellationToken).ConfigureAwait(false);
            }
            if (query.StartsWith("grant-", StringComparison.OrdinalIgnoreCase) && await OpenAsync("grant", query, cancellationToken).ConfigureAwait(false) is ExplorerDetail grant)
            {
                return grant;
            }
            if (query.StartsWith("lease-", StringComparison.OrdinalIgnoreCase) && await OpenAsync("lease", query, cancellationToken).ConfigureAwait(false) is ExplorerDetail lease)
            {
                return lease;
            }
            return await OpenAsync("resource", query, cancellationToken).ConfigureAwait(false);
        }

        #endregion

        #region Details

        /// <summary>A block.</summary>
        public ExplorerDetail BlockDetail(CogBlock block)
        {
            DateTimeOffset now = _clock();
            List<String> facts = new List<String>
            {
                "Hash: " + block.Hash,
                "Previous: " + block.PreviousHash,
                "Sealed: " + ExplorerFormat.When(block.Timestamp, now),
                "Validator: " + (block.Index == 0 ? "(genesis)" : block.Validator),
                "Merkle root: " + block.MerkleRoot,
                "Transactions: " + block.Transactions.Count
            };
            if (block.GenesisData != null)
            {
                CogGenesisData genesis = CogJson.Deserialize<CogGenesisData>(block.GenesisData);
                facts.Add("Chain: " + genesis.ChainId + (genesis.OpenRegistration ? " (open registration)" : " (closed registration)"));
                facts.AddRange(genesis.Validators.Select(validator => "Genesis validator: " + validator.Address + " " + validator.Name));
            }
            List<ExplorerLink> links = block.Transactions.Select(transaction => new ExplorerLink(ExplorerFormat.Describe(transaction), "transaction", transaction.Id)).ToList();
            if (block.Index > 0)
            {
                links.Insert(0, new ExplorerLink("◀ Block #" + (block.Index - 1), "block", (block.Index - 1).ToString(CultureInfo.InvariantCulture)));
                links.Insert(1, new ExplorerLink("Validator " + ExplorerFormat.Short(block.Validator, 16), "account", block.Validator));
            }
            links.Add(new ExplorerLink("Block #" + (block.Index + 1) + " ▶", "block", (block.Index + 1).ToString(CultureInfo.InvariantCulture)));
            return new ExplorerDetail
            {
                Kind = "block",
                Id = block.Index.ToString(CultureInfo.InvariantCulture),
                Caption = block.Index == 0 ? "GENESIS BLOCK" : "BLOCK",
                Title = "Block #" + block.Index,
                Facts = facts,
                Links = links,
                Json = CogJson.Serialize(block) is String json ? ExplorerFormat.Pretty(json) : String.Empty
            };
        }

        /// <summary>A transaction.</summary>
        public ExplorerDetail TransactionDetail(CogTransactionInfo info)
        {
            CogTransaction transaction = info.Transaction;
            DateTimeOffset now = _clock();
            Boolean signatureOk = transaction.VerifySignature(out String? signatureError);
            List<String> facts = new List<String>
            {
                "Id: " + transaction.Id,
                "Type: " + transaction.Type,
                "Status: " + info.Status + (info.Block != null ? " in block #" + info.Block : ""),
                "Sender: " + transaction.Sender,
                "Nonce: " + transaction.Nonce,
                "Signed: " + ExplorerFormat.When(DateTimeOffset.FromUnixTimeMilliseconds(transaction.TimestampMs), now),
                "Signature: " + (signatureOk ? "valid (checked here)" : "INVALID: " + signatureError)
            };
            List<ExplorerLink> links = new List<ExplorerLink> { new ExplorerLink("Sender " + ExplorerFormat.Short(transaction.Sender, 16), "account", transaction.Sender) };
            if (info.Block != null)
            {
                links.Insert(0, new ExplorerLink("Block #" + info.Block, "block", info.Block.Value.ToString(CultureInfo.InvariantCulture)));
            }
            String resource = ExplorerFormat.ResourceOf(transaction);
            if (resource.Length > 0 && resource != "*")
            {
                links.Add(new ExplorerLink("Resource " + resource, "resource", resource));
            }
            return new ExplorerDetail
            {
                Kind = "transaction",
                Id = transaction.Id,
                Caption = "TRANSACTION · " + info.Status.ToUpperInvariant(),
                Title = ExplorerFormat.Describe(transaction),
                Facts = facts,
                Links = links,
                Json = ExplorerFormat.Pretty(transaction.Payload)
            };
        }

        /// <summary>A resource.</summary>
        public ExplorerDetail ResourceDetail(CogResource resource)
        {
            DateTimeOffset now = _clock();
            List<String> facts = new List<String>
            {
                "Id: " + resource.ResourceId,
                "Kind: " + resource.Kind,
                "Status: " + resource.Status + (resource.ExclusivelyLeased ? " (leased whole)" : ""),
                "Visibility: " + resource.Visibility,
                "Owner: " + resource.Owner
            };
            if (resource.Endpoint.Length > 0) facts.Add("Endpoint: " + resource.Endpoint);
            if (resource.Description.Length > 0) facts.Add("About: " + resource.Description);
            foreach (KeyValuePair<String, Double> capacity in resource.Capacity)
            {
                Double used = resource.Usage.TryGetValue(capacity.Key, out Double value) ? value : 0;
                facts.Add(String.Format(CultureInfo.InvariantCulture, "Capacity {0}: {1:0.##} total, {2:0.##} free to lease, {3:0.##} in use", capacity.Key, capacity.Value, resource.Free(capacity.Key), used));
            }
            facts.AddRange(resource.Attributes.Where(entry => entry.Value.Length > 0).Select(entry => entry.Key + ": " + entry.Value));
            if (resource.Tags.Count > 0) facts.Add("Tags: " + String.Join(", ", resource.Tags));
            if (resource.LastHeartbeatUtc is DateTimeOffset heartbeat) facts.Add("Last heartbeat: " + ExplorerFormat.When(heartbeat, now));
            facts.Add($"Recorded in block #{resource.RegisteredBlock}, last changed in #{resource.UpdatedBlock}");
            List<ExplorerLink> links = new List<ExplorerLink>
            {
                new ExplorerLink("Owner " + ExplorerFormat.Short(resource.Owner, 16), "account", resource.Owner),
                new ExplorerLink("Recorded in block #" + resource.RegisteredBlock, "block", resource.RegisteredBlock.ToString(CultureInfo.InvariantCulture))
            };
            if (resource.ParentResourceId.Length > 0)
            {
                links.Add(new ExplorerLink("Part of " + resource.ParentResourceId, "resource", resource.ParentResourceId));
            }
            return new ExplorerDetail
            {
                Kind = "resource",
                Id = resource.ResourceId,
                Caption = resource.Kind.ToUpperInvariant() + " · " + resource.Status.ToUpperInvariant(),
                Title = resource.Name.Length > 0 ? resource.Name : resource.ResourceId,
                Facts = facts,
                Links = links,
                Json = ExplorerFormat.Pretty(CogJson.Serialize(resource)),
                CanTestApi = Uri.TryCreate(resource.Endpoint, UriKind.Absolute, out Uri? endpoint) && (endpoint.Scheme == Uri.UriSchemeHttp || endpoint.Scheme == Uri.UriSchemeHttps)
            };
        }

        /// <summary>An account.</summary>
        public ExplorerDetail AccountDetail(CogAccount account)
        {
            List<String> facts = new List<String>
            {
                "Address: " + account.Address,
                "Kind: " + account.Kind + (account.Validator ? " (validator)" : account.Admin ? " (admin)" : ""),
                "State: " + (account.Disabled ? "disabled" : "enabled"),
                "Transactions sent: " + account.Nonce,
                "Registered: block #" + account.RegisteredBlock + " by " + (account.RegisteredBy == account.Address ? "itself" : account.RegisteredBy),
                "Public key: " + account.PublicKey
            };
            if (account.Description.Length > 0) facts.Insert(2, "About: " + account.Description);
            facts.AddRange(account.Metadata.Select(entry => entry.Key + ": " + entry.Value));
            return new ExplorerDetail
            {
                Kind = "account",
                Id = account.Address,
                Caption = "ACCOUNT · " + account.Kind.ToUpperInvariant(),
                Title = account.Name.Length > 0 ? account.Name : account.Address,
                Facts = facts,
                Links = new List<ExplorerLink> { new ExplorerLink("Registered in block #" + account.RegisteredBlock, "block", account.RegisteredBlock.ToString(CultureInfo.InvariantCulture)) },
                Json = ExplorerFormat.Pretty(CogJson.Serialize(account))
            };
        }

        /// <summary>A grant.</summary>
        public ExplorerDetail GrantDetail(CogGrant grant)
        {
            DateTimeOffset now = _clock();
            return new ExplorerDetail
            {
                Kind = "grant",
                Id = grant.GrantId,
                Caption = "GRANT · " + (grant.Revoked ? "REVOKED" : grant.IsActive(now) ? "ACTIVE" : "EXPIRED"),
                Title = String.Join(", ", grant.Permissions) + " on " + grant.ResourceId,
                Facts = new List<String>
                {
                    "Id: " + grant.GrantId,
                    "Grantee: " + grant.Grantee,
                    "Grantor: " + grant.Grantor,
                    "Expires: " + (grant.ExpiresUtc is DateTimeOffset expires ? ExplorerFormat.When(expires, now) : "never"),
                    "Lease quota: " + ExplorerFormat.Amounts(grant.Quota, "no limit"),
                    "Granted: block #" + grant.GrantedBlock,
                    grant.Revoked ? "Revoked: " + grant.RevokedReason : "Note: " + grant.Note
                },
                Links = new List<ExplorerLink>
                {
                    new ExplorerLink("Resource " + grant.ResourceId, "resource", grant.ResourceId),
                    new ExplorerLink("Grantee " + ExplorerFormat.Short(grant.Grantee, 16), "account", grant.Grantee),
                    new ExplorerLink("Grantor " + ExplorerFormat.Short(grant.Grantor, 16), "account", grant.Grantor)
                },
                Json = ExplorerFormat.Pretty(CogJson.Serialize(grant))
            };
        }

        /// <summary>A lease.</summary>
        public ExplorerDetail LeaseDetail(CogLease lease)
        {
            DateTimeOffset now = _clock();
            return new ExplorerDetail
            {
                Kind = "lease",
                Id = lease.LeaseId,
                Caption = "LEASE · " + (lease.Status == CogLeaseStatuses.Active && lease.ExpiresUtc <= now ? "EXPIRED" : lease.Status.ToUpperInvariant()),
                Title = ExplorerFormat.Amounts(lease.Amounts, "All") + " of " + lease.ResourceId,
                Facts = new List<String>
                {
                    "Id: " + lease.LeaseId,
                    "Holder: " + lease.Holder,
                    "Started: " + ExplorerFormat.When(lease.StartUtc, now),
                    "Expires: " + ExplorerFormat.When(lease.ExpiresUtc, now),
                    "Purpose: " + lease.Purpose,
                    "Through grant: " + (lease.GrantId.Length > 0 ? lease.GrantId : "(owner or admin)")
                },
                Links = new List<ExplorerLink>
                {
                    new ExplorerLink("Resource " + lease.ResourceId, "resource", lease.ResourceId),
                    new ExplorerLink("Opened in block #" + lease.OpenedBlock, "block", lease.OpenedBlock.ToString(CultureInfo.InvariantCulture))
                },
                Json = ExplorerFormat.Pretty(CogJson.Serialize(lease))
            };
        }

        #endregion

        /// <summary>Closes the key and the client.</summary>
        public void Dispose()
        {
            _key?.Dispose();
            _client.Dispose();
        }
    }
}
