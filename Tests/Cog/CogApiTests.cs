// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using System.Net;
using CogSdk.Client;
using CogSdk.Crypto;
using CogSdk.Models;
using CogSdk.Payloads;

namespace CogTests
{
    /// <summary>
    /// CogApi in-process (memory chain, blocks every 0.2 s) through CogClient: status and blocks, registering accounts and
    /// resources, grants and leases end to end, who may see private resources and others' grants, the access endpoint,
    /// rejected transactions, a forged block, and a node that only answers signed requests.
    /// </summary>
    public sealed class CogApiTests : TestBase
    {
        /// <summary>Runs the CogApi checks.</summary>
        protected override void Execute()
        {
            using CogTestNode node = CogTestNode.Start();
            using CogClient anonymous = node.Client();

            CogChainStatus status = Wait(anonymous.GetStatusAsync());
            Check(status.ChainId == "cog-test" && status.Height == 0 && status.Validators.Count == 1, "GET /api/cog/status: a new chain with one validator");
            CheckEqual(node.Validator.Address, status.NodeAddress, "...run by the node's key");
            using HttpClient http = new HttpClient { BaseAddress = new Uri(node.Url) };
            String root = Wait(http.GetStringAsync(""));
            Check(root.Contains("\"service\":\"CogApi\"") && !root.Contains("PrivateKey", StringComparison.OrdinalIgnoreCase), "GET / names the service and shows no key");
            CheckEqual(HttpStatusCode.OK, Wait(http.GetAsync("health")).StatusCode, "GET /health");

            using CogKeyPair ownerKey = CogKeyPair.Create("owner");
            using CogKeyPair userKey = CogKeyPair.Create("user");
            using CogKeyPair otherKey = CogKeyPair.Create("other");
            using CogClient owner = node.Client(ownerKey);
            using CogClient user = node.Client(userKey);
            using CogClient other = node.Client(otherKey);
            CogSubmitResult? registered = Wait(owner.RegisterSelfAsync("owner", CogAccountKinds.Server));
            Check(registered?.Status == "confirmed" && registered.Block >= 1, "An account registers itself and waits for its block");
            CheckEqual(null, Wait(owner.RegisterSelfAsync("owner")), "RegisterSelf again: already registered (null)");
            Wait(user.RegisterSelfAsync("user", CogAccountKinds.Person));
            Wait(other.RegisterSelfAsync("other"));
            CheckEqual("owner", Wait(anonymous.GetAccountAsync(ownerKey.Address))?.Name, "Anyone reads an account");
            CheckEqual(4, Wait(anonymous.GetAccountsAsync()).Count, "Four accounts (with the validator)");

            Wait(owner.RegisterResourceAsync(new ResourceRegistration { ResourceId = "server:api-01", Kind = "server", Capacity = new() { ["cores"] = 4 }, Tags = new() { "linux" } }));
            Wait(owner.RegisterResourceAsync(new ResourceRegistration { ResourceId = "api:secret", Kind = "api", Endpoint = "http://127.0.0.1:1/", Visibility = "private", ParentResourceId = "server:api-01" }));
            Check(Wait(anonymous.GetResourcesAsync()).Select(resource => resource.ResourceId).SequenceEqual(new[] { "server:api-01" }), "Unsigned, only public resources are listed");
            CheckEqual(null, Wait(anonymous.GetResourceAsync("api:secret")), "...and a private one is not found");
            CheckEqual(2, Wait(owner.GetResourcesAsync()).Count, "The owner sees both");
            CheckEqual(1, Wait(anonymous.GetResourcesAsync(new CogResourceQuery { Tag = "linux" })).Count, "Filter by tag");
            CheckEqual(0, Wait(anonymous.GetResourcesAsync(new CogResourceQuery { Kind = "gpu" })).Count, "Filter by kind");

            CogAccessDecision before = Wait(user.CheckAccessAsync("server:api-01", userKey.Address, CogPermissions.Lease));
            Check(!before.Allowed && before.Reason == "no-grant", "GET /api/cog/access: no grant yet");
            (CogSubmitResult granted, String grantId) = Wait(owner.GrantAsync("server:api-01", userKey.Address, new[] { CogPermissions.Lease }, DateTimeOffset.UtcNow.AddDays(1), new() { ["cores"] = 2 }));
            Check(granted.Accepted && grantId.StartsWith("grant-"), "The owner grants lease, with a quota");
            Check(Wait(user.CheckAccessAsync("server:api-01", userKey.Address, CogPermissions.Lease)).Allowed, "...and the user may lease");
            Check(Wait(user.GetResourceAsync("api:secret")) != null, "The grant on the server lets the user see the private API on it");
            CheckEqual(grantId, Wait(user.GetAccountGrantsAsync(userKey.Address)).Single().GrantId, "The user lists the grants it holds");
            CheckApiError(() => Wait(other.GetAccountGrantsAsync(userKey.Address)), HttpStatusCode.Forbidden, "Another account may not list them");
            CheckApiError(() => Wait(other.CheckAccessAsync("server:api-01", userKey.Address)), HttpStatusCode.Forbidden, "...nor ask about the user's access");
            CheckApiError(() => Wait(anonymous.CheckAccessAsync("server:api-01", userKey.Address)), HttpStatusCode.Unauthorized, "The access endpoint needs a signature");
            CheckEqual(grantId, Wait(owner.GetGrantAsync(grantId))?.GrantId, "The grantor reads the grant");
            CheckEqual(null, Wait(other.GetGrantAsync(grantId)), "...others do not find it");

            (CogSubmitResult leased, String leaseId) = Wait(user.LeaseAsync("server:api-01", new() { ["cores"] = 2 }, TimeSpan.FromHours(1), "build"));
            Check(leased.Status == "confirmed", "The user leases 2 cores");
            CheckEqual(2.0, Wait(anonymous.GetResourceAsync("server:api-01"))!.Free("cores"), "2 cores stay free");
            CogApiException? rejected = CatchApi(() => Wait(user.LeaseAsync("server:api-01", new() { ["cores"] = 1 }, TimeSpan.FromHours(1))));
            Check(rejected?.StatusCode == HttpStatusCode.BadRequest && rejected.Message.Contains("quota"), "A lease over the quota is rejected with the reason");
            CheckEqual(1, Wait(owner.GetResourceLeasesAsync("server:api-01")).Count, "The owner lists the resource's leases");
            CheckApiError(() => Wait(other.GetResourceLeasesAsync("server:api-01")), HttpStatusCode.Forbidden, "...others may not");
            Wait(user.ReportUsageAsync(new UsageReport { ResourceId = "server:api-01", LeaseId = leaseId, Usage = new() { ["coreHours"] = 0.5 }, PeriodStartUtc = DateTimeOffset.UtcNow.AddMinutes(-30), PeriodEndUtc = DateTimeOffset.UtcNow }));
            CheckEqual(0.5, Wait(owner.GetResourceUsageAsync("server:api-01")).Single().Usage["coreHours"], "Usage is recorded");
            Wait(user.ReleaseAsync(leaseId));
            CheckEqual(CogLeaseStatuses.Released, Wait(user.GetLeaseAsync(leaseId))?.Status, "The lease is released");
            Wait(owner.RevokeAsync(grantId, "done"));
            CheckEqual("revoked", Wait(user.CheckAccessAsync("server:api-01", userKey.Address, CogPermissions.Lease)).Reason, "After revoking, access is refused");

            List<CogTransactionInfo> mine = Wait(anonymous.GetTransactionsAsync(ownerKey.Address));
            Check(mine.Count >= 5 && mine.All(info => info.Transaction.Sender == ownerKey.Address), "Transactions by sender, newest first");
            CogBlock? latest = Wait(anonymous.GetLatestBlocksAsync(1)).FirstOrDefault();
            Check(latest != null && latest.Index == Wait(anonymous.GetStatusAsync()).Height, "The latest block is the chain height");
            CheckEqual(latest!.Hash, Wait(anonymous.GetBlockAsync(latest.Hash))?.Hash, "A block is found by hash");
            Check(Wait(anonymous.VerifyChainAsync()).Valid, "GET /api/cog/verify: the chain is valid");

            using (HttpRequestMessage forged = new HttpRequestMessage(HttpMethod.Post, "api/cog/blocks") { Content = new StringContent(CogJson.Serialize(latest), System.Text.Encoding.UTF8, "application/json") })
            {
                CheckEqual(HttpStatusCode.Unauthorized, Wait(http.SendAsync(forged)).StatusCode, "POST /api/cog/blocks unsigned: 401");
            }

            CogTransaction stale = new CogSdk.Transactions.CogTransactionBuilder(otherKey).RegisterSelf(99, "x");
            CogSubmitResult bad = Wait(other.SubmitAsync(stale));
            Check(!bad.Accepted && bad.Error.Length > 0, "A transaction that breaks a rule comes back rejected with the reason");

            using CogTestNode closed = CogTestNode.Start(new Dictionary<String, String?> { ["Cog:RequireSignedReads"] = "true" });
            using CogClient closedAnonymous = closed.Client();
            CheckApiError(() => Wait(closedAnonymous.GetBlocksAsync()), HttpStatusCode.Unauthorized, "RequireSignedReads: unsigned reads are refused");
            using CogClient closedSigned = closed.Client(otherKey);
            Check(Wait(closedSigned.GetBlocksAsync()).Count == 1, "...signed reads work (even before registering)");
        }

        /// <summary>Waits for a task.</summary>
        private static T Wait<T>(Task<T> task) => task.GetAwaiter().GetResult();

        /// <summary>The CogApiException the action throws, or null.</summary>
        private static CogApiException? CatchApi(Action action)
        {
            try
            {
                action();
                return null;
            }
            catch (CogApiException exception)
            {
                return exception;
            }
        }

        /// <summary>Checks that the action fails with the HTTP status.</summary>
        private void CheckApiError(Action action, HttpStatusCode status, String description)
        {
            CogApiException? exception = CatchApi(action);
            Check(exception?.StatusCode == status, description + (exception == null ? " (no error)" : exception.StatusCode == status ? "" : $" (got {(Int32)exception.StatusCode})"));
        }
    }
}
