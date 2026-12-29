// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using CogExplorerCore;
using CogSdk.Client;
using CogSdk.Crypto;
using CogSdk.Models;
using CogSdk.Payloads;
using Microsoft.Extensions.Configuration;

namespace CogTests
{
    /// <summary>
    /// CogExplorer's session against an in-process COG node: settings (CogApi:Url), lists of blocks, transactions,
    /// resources and accounts; opening blocks, transactions, resources, accounts, grants and leases with their facts and
    /// links; searching by block number, hash, address, id; what a viewer sees without a wallet key (no private
    /// resources, grants or leases) and with one (its own items).
    /// </summary>
    public sealed class CogExplorerSessionTests : TestBase
    {
        /// <summary>Runs the explorer session checks.</summary>
        protected override void Execute()
        {
            IConfigurationRoot configuration = CogExplorerConfiguration.Load(Path.GetTempPath(), new Dictionary<String, String?>
            {
                ["CogApi:Url"] = "http://cog-node:5192/",
                ["CogExplorer:BlockPageSize"] = "5"
            });
            CogExplorerOptions fromSettings = CogExplorerOptions.From(configuration);
            Check(fromSettings.CogApiUrl == "http://cog-node:5192/" && fromSettings.BlockPageSize == 5, "Settings: CogApi:Url and the CogExplorer section");
            Check(CogExplorerConfiguration.Describe(configuration).StartsWith("Local settings only"), "Describe says where settings came from");
            CheckThrows<InvalidDataException>(() => CogExplorerOptions.From(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<String, String?> { ["CogApi:Url"] = "not a url" }).Build()), "A bad CogApi:Url is reported");

            using CogTestNode node = CogTestNode.Start();
            String folder = Path.Combine(Path.GetTempPath(), "cog-explorer-tests-" + Guid.NewGuid().ToString("N"));
            try
            {
                using CogKeyPair ownerKey = CogKeyPair.Create("owner");
                String grantId, leaseId;
                using (CogClient owner = node.Client(ownerKey))
                {
                    owner.RegisterSelfAsync("owner", CogAccountKinds.Server).GetAwaiter().GetResult();
                    owner.RegisterResourceAsync(new ResourceRegistration { ResourceId = "server:x1", Name = "X1", Capacity = new() { ["cores"] = 8 }, Endpoint = "http://x1:8080/" }).GetAwaiter().GetResult();
                    owner.RegisterResourceAsync(new ResourceRegistration { ResourceId = "api:hidden", Kind = "api", Visibility = "private" }).GetAwaiter().GetResult();
                    grantId = owner.GrantAsync("server:x1", node.Validator.Address, new[] { "lease" }).GetAwaiter().GetResult().GrantId;
                    leaseId = owner.LeaseAsync("server:x1", new() { ["cores"] = 2 }, TimeSpan.FromHours(2), "tests").GetAwaiter().GetResult().LeaseId;
                }

                CogExplorerOptions options = new CogExplorerOptions { CogApiUrl = node.Url, WalletFolder = folder, BlockPageSize = 3, ConfirmationTimeoutSeconds = 15 };
                using CogExplorerSession session = new CogExplorerSession(options);
                Check(!session.HasWallet && session.WalletText == "No wallet open", "Without a key: looking only");

                CogChainStatus status = session.StatusAsync().GetAwaiter().GetResult();
                List<ExplorerRow> blocks = session.BlockRowsAsync().GetAwaiter().GetResult();
                Check(blocks.Count == 3 && blocks[0].Id == status.Height.ToString(), "BLOCKS: the newest page, newest first");
                List<ExplorerRow> page = session.BlockRowsAsync(0).GetAwaiter().GetResult();
                Check(page.Last().Title == "#0" && page.Last().Status == "genesis", "...or a page from an index (genesis last)");
                List<ExplorerRow> transactions = session.TransactionRowsAsync().GetAwaiter().GetResult();
                Check(transactions.Count >= 5 && transactions.All(row => row.Kind == "transaction"), "TRANSACTIONS: the newest confirmed");
                Check(transactions.Any(row => row.Title.Contains("server:x1")), "...described in words");
                List<ExplorerRow> resources = session.ResourceRowsAsync().GetAwaiter().GetResult();
                Check(resources.Select(row => row.Id).SequenceEqual(new[] { "server:x1" }), "RESOURCES: only the public one without a key");
                CheckEqual(1, session.ResourceRowsAsync(new CogResourceQuery { Text = "X1" }).GetAwaiter().GetResult().Count, "...filtered by words");
                CheckEqual(2, session.AccountRowsAsync().GetAwaiter().GetResult().Count, "ACCOUNTS: the validator and the owner");

                ExplorerDetail genesis = session.OpenAsync("block", "0").GetAwaiter().GetResult()!;
                Check(genesis.Caption == "GENESIS BLOCK" && genesis.Facts.Any(fact => fact.Contains("Genesis validator")), "Genesis shows the chain and its validators");
                ExplorerDetail block = session.SearchAsync("#2").GetAwaiter().GetResult()!;
                Check(block.Kind == "block" && block.Id == "2", "Search #2 opens block 2");
                Check(block.Links.Any(link => link.Kind == "transaction") && block.Links.Any(link => link.Label.StartsWith("◀")), "...linking its transactions and the block before");
                String txId = block.Links.First(link => link.Kind == "transaction").Id;
                ExplorerDetail tx = session.SearchAsync(txId.ToUpperInvariant()).GetAwaiter().GetResult()!;
                Check(tx.Kind == "transaction" && tx.Facts.Any(fact => fact.Contains("valid (checked here)")), "Search by transaction id; the signature is checked in the explorer");
                ExplorerDetail byHash = session.SearchAsync(session.Client.GetBlockAsync("1").GetAwaiter().GetResult()!.Hash).GetAwaiter().GetResult()!;
                Check(byHash.Kind == "block" && byHash.Id == "1", "Search by block hash");
                ExplorerDetail account = session.SearchAsync(ownerKey.Address.ToUpperInvariant()).GetAwaiter().GetResult()!;
                Check(account.Kind == "account" && account.Title == "owner", "Search by address (any case)");
                ExplorerDetail resource = session.SearchAsync("server:x1").GetAwaiter().GetResult()!;
                Check(resource.Kind == "resource" && resource.CanTestApi, "Search by resource id; an HTTP endpoint can be tested");
                Check(resource.Facts.Any(fact => fact.StartsWith("Capacity cores: 8 total, 6 free to lease")), "The resource shows its capacity and what is free");
                CheckEqual(null, session.SearchAsync("api:hidden").GetAwaiter().GetResult(), "A private resource is not found without a key");
                CheckEqual(null, session.SearchAsync(grantId).GetAwaiter().GetResult(), "Grants are not shown without a key");
                CheckEqual(null, session.SearchAsync("nothing-like-this").GetAwaiter().GetResult(), "Nothing matches: null");

                // With the validator's key (it holds a grant, and may see everything).
                WalletEntry entry = session.Wallet.ImportPrivateKey("validator", node.Validator.ExportPrivateKey());
                session.OpenWalletAsync(entry, null).GetAwaiter().GetResult();
                Check(session.HasWallet && session.Account?.Validator == true, "Opening a wallet key reads its account");
                Check(session.WalletText.StartsWith("validator"), "The deck shows the key's name");
                Check(session.ResourceRowsAsync().GetAwaiter().GetResult().Any(row => row.Id == "api:hidden"), "With a key that may read it, the private resource is listed");
                ExplorerDetail grant = session.SearchAsync(grantId).GetAwaiter().GetResult()!;
                Check(grant.Kind == "grant" && grant.Caption.Contains("ACTIVE") && grant.Links.Any(link => link.Id == "server:x1"), "Search by grant id opens the grant");
                ExplorerDetail lease = session.OpenAsync("lease", leaseId).GetAwaiter().GetResult()!;
                Check(lease.Caption.Contains("ACTIVE") && lease.Title.Contains("cores 2"), "A lease shows its amounts and state");
                WalletSummary summary = session.WalletSummaryAsync().GetAwaiter().GetResult();
                Check(summary.Grants.Count == 1 && summary.Owned.Count == 0, "The wallet summary: the grant it holds, no resources");
                List<ExplorerRow> mine = session.WalletRowsAsync().GetAwaiter().GetResult();
                Check(mine.Count == 1 && mine[0].Kind == "grant", "MY ITEMS lists it");
                session.CloseWallet();
                Check(!session.HasWallet && session.Account == null, "Locking closes the key");
                CheckThrows<InvalidOperationException>(() => session.WalletSummaryAsync().GetAwaiter().GetResult(), "Without a key there is no wallet summary");
            }
            finally
            {
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, recursive: true);
                }
            }
        }
    }
}
