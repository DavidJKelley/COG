// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using CogChain;
using CogChain.Store;
using CogSdk.Crypto;
using CogSdk.Models;
using CogSdk.Payloads;

namespace CogTests
{
    /// <summary>
    /// The COG ledger: genesis, sealing (validators only), replaying a stored chain into the same state, closed
    /// registration, adding a second validator and taking turns, taking blocks from another node (accepted, known, ahead,
    /// invalid, forged), switching to a longer valid chain, and verifying a tampered chain.
    /// </summary>
    public sealed class CogLedgerTests : TestBase
    {
        /// <summary>Runs the ledger checks.</summary>
        protected override void Execute()
        {
            using CogTestChain chain = new CogTestChain();
            CogChainStatus status = chain.Ledger.GetStatus();
            CheckEqual(0L, status.Height, "A new chain is at block 0 (genesis)");
            CheckEqual("cog-test", status.ChainId, "...with the chain id");
            Check(status.Validators.Count == 1 && status.Validators[0].Address == chain.Validator.Address, "...and the node key as its only validator");
            Check(chain.Ledger.GetAccount(chain.Validator.Address)?.Validator == true, "The validator has an account");
            CogBlock genesis = chain.Ledger.GetBlock("0")!;
            Check(genesis.GenesisData != null && genesis.PreviousHash == CogGenesis.ZeroHash, "Genesis carries the chain data and a zero previous hash");

            CheckEqual(null, chain.Seal(), "Nothing pending: no block");
            using (CogKeyPair outsider = CogKeyPair.Create())
            {
                CheckThrows<InvalidOperationException>(() => chain.Ledger.SealAsync(outsider).GetAwaiter().GetResult(), "Only a validator may seal");
            }

            CogKeyPair owner = chain.Account("owner");
            chain.Send(owner, (b, n) => b.RegisterResource(n, new ResourceRegistration { ResourceId = "server:a", Capacity = new() { ["cores"] = 4 } }));
            CogKeyPair user = chain.Account("user");
            chain.Send(owner, (b, n) => b.Grant(n, new AccessGrant { GrantId = "grant-u", ResourceId = "server:a", Grantee = user.Address, Permissions = new() { "lease" } }));
            chain.Send(user, (b, n) => b.OpenLease(n, new LeaseRequest { LeaseId = "lease-u", ResourceId = "server:a", Amounts = new() { ["cores"] = 1 }, DurationSeconds = 3600 }));
            CheckEqual(5L, chain.Ledger.Height, "Five blocks sealed");
            CogBlock last = chain.Ledger.GetBlock("5")!;
            Check(CogKeyPair.Verify(chain.Validator.PublicKey, last.Hash, last.Signature), "Blocks are signed by the validator");
            CheckEqual(last.ComputeHash(), last.Hash, "...over their header hash");
            CogTransactionInfo? info = chain.Ledger.GetTransaction(last.Transactions[0].Id);
            Check(info?.Status == "confirmed" && info.Block == 5, "A transaction is found with its block");
            CheckEqual(3, chain.Ledger.GetTransactions(owner.Address, null, 10).Count, "The owner's three transactions (registration, resource, grant)");

            // Replay: a second ledger over the same blocks reaches the same state.
            CogLedger replayed = new CogLedger(chain.Store, chain.Options, clock: () => chain.Now);
            CheckEqual(5L, replayed.InitializeAsync().GetAwaiter().GetResult(), "Replaying the stored blocks reaches block 5");
            CheckEqual(CogJson.Serialize(chain.Ledger.GetResource("server:a")), CogJson.Serialize(replayed.GetResource("server:a")), "...with the same resource state");
            CheckEqual(CogJson.Serialize(chain.Ledger.GetLease("lease-u")), CogJson.Serialize(replayed.GetLease("lease-u")), "...and the same lease");
            CheckEqual(chain.Ledger.GetNonce(owner.Address).Next, replayed.GetNonce(owner.Address).Next, "...and the same nonces");

            // Another node with the same genesis takes the blocks one by one.
            InMemoryCogBlockStore peerStore = new InMemoryCogBlockStore();
            peerStore.AppendAsync(genesis).GetAwaiter().GetResult();
            CogLedger peer = new CogLedger(peerStore, chain.Options, clock: () => chain.Now);
            peer.InitializeAsync().GetAwaiter().GetResult();
            CheckEqual(CogBlockAcceptance.Ahead, peer.AcceptBlockAsync(chain.Ledger.GetBlock("2")!).GetAwaiter().GetResult().Result, "A block ahead of the node is not taken yet");
            CheckEqual(CogBlockAcceptance.Accepted, peer.AcceptBlockAsync(chain.Ledger.GetBlock("1")!).GetAwaiter().GetResult().Result, "The next block is accepted");
            CheckEqual(CogBlockAcceptance.Known, peer.AcceptBlockAsync(chain.Ledger.GetBlock("1")!).GetAwaiter().GetResult().Result, "The same block again is known");
            CogBlock tampered = CogJson.Deserialize<CogBlock>(CogJson.Serialize(chain.Ledger.GetBlock("2")!));
            tampered.Transactions[0].Payload = tampered.Transactions[0].Payload.Replace("\"cores\":4", "\"cores\":400");
            CheckEqual(CogBlockAcceptance.Invalid, peer.AcceptBlockAsync(tampered).GetAwaiter().GetResult().Result, "A block with a changed transaction is invalid");
            using (CogKeyPair forger = CogKeyPair.Create())
            {
                CogBlock forged = CogJson.Deserialize<CogBlock>(CogJson.Serialize(chain.Ledger.GetBlock("2")!));
                forged.Validator = forger.Address;
                forged.Hash = forged.ComputeHash();
                forged.Signature = forger.Sign(forged.Hash);
                CheckEqual(CogBlockAcceptance.Invalid, peer.AcceptBlockAsync(forged).GetAwaiter().GetResult().Result, "A block sealed by a non-validator is invalid");
            }
            (Boolean replaced, String _) = peer.ReplaceChainAsync(chain.Ledger.GetBlocks(0, 100)).GetAwaiter().GetResult();
            Check(replaced && peer.Height == 5, "A longer valid chain from the same genesis replaces the node's");
            Check(!peer.ReplaceChainAsync(chain.Ledger.GetBlocks(0, 3)).GetAwaiter().GetResult().Replaced, "A shorter one does not");

            // Verify a tampered copy.
            List<CogBlock> copy = chain.Ledger.GetBlocks(0, 100).Select(block => CogJson.Deserialize<CogBlock>(CogJson.Serialize(block))).ToList();
            Check(CogLedger.VerifyBlocks(copy, chain.Options).Valid, "The chain verifies");
            copy[4].Transactions[0].Payload = copy[4].Transactions[0].Payload.Replace("lease", "use");
            CogChainVerification broken = CogLedger.VerifyBlocks(copy, chain.Options);
            Check(!broken.Valid && broken.FailedBlock == 4, "A changed grant in block 4 is found at block 4 (" + broken.Error + ")");

            // Closed registration and a second validator.
            using CogTestChain closed = new CogTestChain(openRegistration: false);
            using CogKeyPair newcomer = CogKeyPair.Create("newcomer");
            Check(closed.Send(newcomer, (b, n) => b.RegisterSelf(n, "newcomer")).Contains("closed"), "With closed registration a key cannot register itself");
            Check(closed.Send(closed.Validator, (b, n) => b.RegisterAccount(n, new AccountRegistration { PublicKey = newcomer.PublicKey, Name = "newcomer", Kind = CogAccountKinds.Server })).Length == 0, "...a validator registers it");
            CheckEqual(closed.Validator.Address, closed.Ledger.GetAccount(newcomer.Address)?.RegisteredBy, "...and is recorded as who registered it");
            using CogKeyPair second = CogKeyPair.Create("second");
            Check(closed.Send(newcomer, (b, n) => b.AddValidator(n, new ValidatorChange { Address = second.Address, PublicKey = second.PublicKey, Name = "second" })).Contains("Only a validator"), "Only validators add validators");
            Check(closed.Send(closed.Validator, (b, n) => b.AddValidator(n, new ValidatorChange { Address = second.Address, PublicKey = second.PublicKey, Name = "second" })).Length == 0, "The validator adds a second one");
            CheckEqual(2, closed.Ledger.GetValidators().Count, "Two validators");
            Check(closed.Ledger.IsTurnOf(closed.Validator.Address) != closed.Ledger.IsTurnOf(second.Address), "They take turns: one of them seals now");
            Check(!closed.Ledger.IsTurnOf(newcomer.Address), "A non-validator never has a turn");
            Check(closed.Send(closed.Validator, (b, n) => b.RemoveValidator(n, second.Address)).Length == 0 && closed.Ledger.GetValidators().Count == 1, "...and removes it again");
            Check(closed.Send(closed.Validator, (b, n) => b.RemoveValidator(n, closed.Validator.Address)).Contains("last validator"), "The last validator cannot be removed");
        }
    }
}
