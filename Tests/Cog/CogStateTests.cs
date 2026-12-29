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
using CogSdk.Payloads;

namespace CogTests
{
    /// <summary>
    /// The COG rules, applied by the ledger: registering accounts (open and closed registration), recording resources,
    /// who may grant and what grants allow (permission order, parent resources, "*" grants, expiry, revocation), leases
    /// (capacity, quotas, whole-resource leases, expiry at block time, release), usage reports, heartbeats, retiring, and
    /// nonces.
    /// </summary>
    public sealed class CogStateTests : TestBase
    {
        /// <summary>Runs the rule checks.</summary>
        protected override void Execute()
        {
            using CogTestChain chain = new CogTestChain();
            CogKeyPair owner = chain.Account("owner", CogAccountKinds.Server);
            CogKeyPair alice = chain.Account("alice", CogAccountKinds.Person);
            CogKeyPair bob = chain.Account("bob");
            using CogKeyPair stranger = CogKeyPair.Create("stranger");

            // Accounts.
            CheckEqual(4, chain.Ledger.GetAccounts(null, 100).Count, "Validator and three self-registered accounts");
            Check(chain.Send(alice, (b, n) => b.RegisterSelf(n, "again")).Contains("already registered"), "An account registers once");
            Check(chain.Send(stranger, (b, n) => b.Grant(n, new AccessGrant { GrantId = "grant-x", ResourceId = "*", Grantee = alice.Address, Permissions = new() { "use" } })).Contains("not a registered account"), "An unregistered key can only register itself");
            Check(chain.Send(alice, (b, n) => b.RegisterAccount(n, new AccountRegistration { PublicKey = stranger.PublicKey, Name = "s" })).Contains("Only validators and admins"), "Others are registered by validators and admins only");

            // Resources.
            Check(chain.Send(owner, (b, n) => b.RegisterResource(n, Server("server:web-01"))).Length == 0, "The owner records server:web-01");
            Check(chain.Send(owner, (b, n) => b.RegisterResource(n, Server("server:web-01"))).Contains("already registered"), "Resource ids are unique");
            Check(chain.Send(owner, (b, n) => b.RegisterResource(n, Server("Bad Id!"))).Contains("Invalid resource id"), "Resource ids are checked");
            Check(chain.Send(owner, (b, n) => b.RegisterResource(n, new ResourceRegistration { ResourceId = "api:forecast", Kind = CogResourceKinds.Api, ParentResourceId = "server:web-01", Endpoint = "http://web-01/forecast/", Visibility = "private" })).Length == 0, "An API running on the server is recorded as part of it");
            CogResource web = chain.Ledger.GetResource("server:web-01")!;
            Check(web.Owner == owner.Address && web.Capacity["cores"] == 8 && web.Status == CogResourceStatuses.Online, "The resource has its owner, capacity and status");

            // Access without and with grants.
            Check(Decide(chain, "server:web-01", stranger.Address, "read").Allowed, "Anyone may read a public resource");
            Check(!Decide(chain, "api:forecast", stranger.Address, "read").Allowed, "...but not a private one");
            CheckEqual("no-grant", Decide(chain, "server:web-01", alice.Address, "use").Reason, "No grant: no use");
            CheckEqual("owner", Decide(chain, "api:forecast", owner.Address, "admin").Reason, "The owner may do anything");
            CheckEqual("admin", Decide(chain, "api:forecast", chain.Validator.Address, "admin").Reason, "So may a validator");

            Check(chain.Send(alice, (b, n) => b.Grant(n, new AccessGrant { GrantId = "grant-self", ResourceId = "server:web-01", Grantee = alice.Address, Permissions = new() { "use" } })).Contains("may not grant access"), "Without manage, nobody may grant");
            Check(chain.Send(owner, (b, n) => b.Grant(n, new AccessGrant { GrantId = "grant-a", ResourceId = "server:web-01", Grantee = alice.Address, Permissions = new() { "lease" }, Quota = new() { ["cores"] = 4 }, ExpiresUtc = chain.Now.AddDays(7) })).Length == 0, "The owner grants alice lease with a quota of 4 cores for 7 days");
            CogAccessDecision use = Decide(chain, "server:web-01", alice.Address, "use");
            Check(use.Allowed && use.Reason == "grant" && use.GrantId == "grant-a", "lease implies use, through the grant");
            Check(!Decide(chain, "server:web-01", alice.Address, "manage").Allowed, "...but not manage");
            Check(Decide(chain, "api:forecast", alice.Address, "use").Allowed, "A grant on the server covers the API that is part of it");
            Check(chain.Send(owner, (b, n) => b.Grant(n, new AccessGrant { GrantId = "grant-old", ResourceId = "server:web-01", Grantee = bob.Address, Permissions = new() { "use" }, ExpiresUtc = chain.Now.AddSeconds(-1) })).Contains("already have expired"), "A grant cannot start expired");
            Check(chain.Send(owner, (b, n) => b.Grant(n, new AccessGrant { GrantId = "grant-b", ResourceId = "*", Grantee = bob.Address, Permissions = new() { "use" }, ExpiresUtc = chain.Now.AddMinutes(10) })).Length == 0, "The owner gives bob use of all its resources for 10 minutes");
            Check(Decide(chain, "api:forecast", bob.Address, "use").Allowed, "A \"*\" grant covers the owner's resources");
            CheckEqual("expired", Decide(chain, "api:forecast", bob.Address, "use", chain.Now.AddMinutes(11)).Reason, "...until it expires");
            Check(chain.Send(owner, (b, n) => b.Grant(n, new AccessGrant { GrantId = "grant-m", ResourceId = "api:forecast", Grantee = bob.Address, Permissions = new() { "manage" } })).Length == 0, "The owner makes bob a manager of the API");
            Check(chain.Send(bob, (b, n) => b.Grant(n, new AccessGrant { GrantId = "grant-c", ResourceId = "api:forecast", Grantee = alice.Address, Permissions = new() { "read" } })).Length == 0, "A manager may grant use and read");
            Check(chain.Send(bob, (b, n) => b.Grant(n, new AccessGrant { GrantId = "grant-d", ResourceId = "api:forecast", Grantee = alice.Address, Permissions = new() { "manage" } })).Contains("needs admin"), "...but giving manage needs admin on the resource");

            // Leases.
            Check(chain.Send(alice, (b, n) => b.OpenLease(n, Lease("lease-1", "server:web-01", 3))).Length == 0, "alice leases 3 cores");
            CheckEqual(5.0, chain.Ledger.GetResource("server:web-01")!.Free("cores"), "5 of 8 cores are free");
            Check(chain.Send(alice, (b, n) => b.OpenLease(n, Lease("lease-2", "server:web-01", 2))).Contains("quota allows 4"), "Her quota stops a second lease over 4 cores");
            Check(chain.Send(bob, (b, n) => b.OpenLease(n, Lease("lease-3", "server:web-01", 1))).Contains("may not lease"), "use does not allow leasing");
            Check(chain.Send(owner, (b, n) => b.OpenLease(n, Lease("lease-4", "server:web-01", 6))).Contains("Only 5"), "Nobody leases more than is free, not even the owner");
            Check(chain.Send(owner, (b, n) => b.OpenLease(n, new LeaseRequest { LeaseId = "lease-5", ResourceId = "server:web-01", DurationSeconds = 600 })).Contains("other leases are open"), "The whole resource cannot be leased while others hold leases");
            Check(chain.Send(owner, (b, n) => b.OpenLease(n, Lease("lease-6", "server:web-01", 1, "gpus"))).Contains("no \"gpus\" capacity"), "Unknown capacity is refused");
            Check(chain.Send(bob, (b, n) => b.ReleaseLease(n, "lease-1")).Length > 0, "Only the holder (or a manager) releases a lease");
            Check(chain.Send(alice, (b, n) => b.ReleaseLease(n, "lease-1")).Length == 0, "alice releases her lease");
            CheckEqual(CogLeaseStatuses.Released, chain.Ledger.GetLease("lease-1")!.Status, "...it is released");
            CheckEqual(8.0, chain.Ledger.GetResource("server:web-01")!.Free("cores"), "...and its cores are free again");

            Check(chain.Send(alice, (b, n) => b.OpenLease(n, new LeaseRequest { LeaseId = "lease-7", ResourceId = "server:web-01", Amounts = new() { ["cores"] = 4 }, DurationSeconds = 60 })).Length == 0, "alice leases 4 cores for a minute");
            chain.Now = chain.Now.AddMinutes(2);
            chain.Send(owner, (b, n) => b.Heartbeat(n, "server:web-01", CogResourceStatuses.Online, new() { ["cores"] = 1.5 }));
            CheckEqual(CogLeaseStatuses.Expired, chain.Ledger.GetLease("lease-7")!.Status, "A lease expires at the first block after its end");
            CheckEqual(1.5, chain.Ledger.GetResource("server:web-01")!.Usage["cores"], "The heartbeat recorded the usage");
            Check(chain.Send(alice, (b, n) => b.Heartbeat(n, "server:web-01")).Contains("may not"), "Only a manager sends heartbeats");

            Check(chain.Send(owner, (b, n) => b.OpenLease(n, new LeaseRequest { LeaseId = "lease-8", ResourceId = "server:web-01", DurationSeconds = 600 })).Length == 0, "The owner leases the whole server");
            Check(chain.Ledger.GetResource("server:web-01")!.ExclusivelyLeased, "...it is marked leased whole");
            Check(chain.Send(alice, (b, n) => b.OpenLease(n, Lease("lease-9", "server:web-01", 1))).Contains("whole resource is leased"), "Nobody else can lease part of it meanwhile");
            chain.Send(owner, (b, n) => b.ReleaseLease(n, "lease-8"));

            // Usage.
            Check(chain.Send(alice, (b, n) => b.ReportUsage(n, new UsageReport { ResourceId = "server:web-01", LeaseId = "lease-7", Usage = new() { ["cpuHours"] = 0.1 }, PeriodStartUtc = chain.Now.AddMinutes(-5), PeriodEndUtc = chain.Now })).Length == 0, "The lease holder reports usage for her lease");
            Check(chain.Send(bob, (b, n) => b.ReportUsage(n, new UsageReport { ResourceId = "server:web-01", LeaseId = "lease-7", Usage = new() { ["cpuHours"] = 9 } })).Contains("holder"), "Others may not report usage of her lease");
            CheckEqual(1, chain.Ledger.GetUsage("server:web-01", 10).Count, "One usage record");

            // Revoking.
            Check(chain.Send(bob, (b, n) => b.Revoke(n, "grant-a")).Contains("Only the grantor"), "Someone who is not the grantor, owner or an admin cannot revoke alice's grant");
            Check(chain.Send(owner, (b, n) => b.Revoke(n, "grant-a", "project ended")).Length == 0, "The owner revokes alice's grant");
            CheckEqual("revoked", Decide(chain, "server:web-01", alice.Address, "use").Reason, "...and alice may no longer use the server");
            Check(chain.Send(owner, (b, n) => b.Revoke(n, "grant-a")).Contains("already revoked"), "A grant is revoked once");

            // Retiring.
            Check(chain.Send(owner, (b, n) => b.RetireResource(n, "server:web-01")).Contains("part of"), "A server with live parts cannot be retired");
            Check(chain.Send(owner, (b, n) => b.RetireResource(n, "api:forecast")).Length == 0 && chain.Send(owner, (b, n) => b.RetireResource(n, "server:web-01", "decommissioned")).Length == 0, "Retire the API, then the server");
            CheckEqual("retired", Decide(chain, "server:web-01", owner.Address, "use").Reason, "Nothing is allowed on a retired resource");
            Check(chain.Send(owner, (b, n) => b.OpenLease(n, Lease("lease-10", "server:web-01", 1))).Length > 0, "...not even leasing by its owner");

            // Nonces and duplicates.
            CogTransaction first = chain.Build(alice, (b, n) => b.RegisterResource(n, Server("server:db-01")));
            CogTransaction second = chain.Build(alice, (b, n) => b.RegisterResource(n + 1, Server("server:db-02")));
            CogTransaction skipped = chain.Build(alice, (b, n) => b.RegisterResource(n + 5, Server("server:db-03")));
            Check(chain.Submit(first).Accepted && chain.Submit(second).Accepted, "Two pending transactions with consecutive nonces are accepted");
            Check(chain.Submit(skipped).Error.Contains("Wrong nonce"), "A gap in the nonces is refused");
            CheckEqual("pending", chain.Submit(first).Status, "Submitting the same transaction again is harmless");
            CogBlock? block = chain.Seal();
            CheckEqual(2, block?.Transactions.Count, "Both go into one block");
            CheckEqual("confirmed", chain.Submit(first).Status, "Once sealed it is confirmed");
            Check(chain.Ledger.Verify().Valid, "The whole chain verifies");
        }

        /// <summary>A server with 8 cores and 32 GB.</summary>
        private static ResourceRegistration Server(String id) => new ResourceRegistration
        {
            ResourceId = id, Name = id, Kind = CogResourceKinds.Server, Capacity = new Dictionary<String, Double> { ["cores"] = 8, ["memoryGb"] = 32 }
        };

        /// <summary>A ten-minute lease of an amount of one unit.</summary>
        private static LeaseRequest Lease(String id, String resource, Double amount, String unit = "cores") => new LeaseRequest
        {
            LeaseId = id, ResourceId = resource, Amounts = new Dictionary<String, Double> { [unit] = amount }, DurationSeconds = 600
        };

        /// <summary>The ledger's access decision at the chain's time (or the given time).</summary>
        private static CogAccessDecision Decide(CogTestChain chain, String resource, String address, String permission, DateTimeOffset? at = null)
        {
            return at == null ? chain.Ledger.CheckAccess(resource, address, permission) : DecideAt(chain, resource, address, permission, at.Value);
        }

        /// <summary>The decision at another time (the ledger's clock is moved and put back).</summary>
        private static CogAccessDecision DecideAt(CogTestChain chain, String resource, String address, String permission, DateTimeOffset at)
        {
            DateTimeOffset was = chain.Now;
            chain.Now = at;
            try
            {
                return chain.Ledger.CheckAccess(resource, address, permission);
            }
            finally
            {
                chain.Now = was;
            }
        }
    }
}
