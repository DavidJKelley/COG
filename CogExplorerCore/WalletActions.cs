// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using CogSdk.Client;
using CogSdk.Models;
using CogSdk.Payloads;

namespace CogExplorerCore
{
    /// <summary>The wallet actions CogExplorer offers: each builds, signs and sends one kind of COG transaction.</summary>
    public static class WalletActions
    {
        #region Catalog

        /// <summary>Every action, in the order the command deck shows them.</summary>
        public static IReadOnlyList<WalletAction> All { get; } = new[]
        {
            RegisterAccount(), RegisterOther(), RegisterResource(), Grant(), Revoke(), Lease(), Release(), ReportUsage(), Heartbeat(), Retire()
        };

        /// <summary>An action by key; throws KeyNotFoundException.</summary>
        public static WalletAction Find(String key)
        {
            return All.FirstOrDefault(action => String.Equals(action.Key, key, StringComparison.OrdinalIgnoreCase))
                ?? throw new KeyNotFoundException("No wallet action " + key + ".");
        }

        /// <summary>A field's value, trimmed (empty when absent).</summary>
        private static String Value(IReadOnlyDictionary<String, String> values, String name)
        {
            return (values.GetValueOrDefault(name) ?? String.Empty).Trim();
        }

        /// <summary>The result of a sent transaction.</summary>
        private static WalletActionResult Done(String message, CogSubmitResult result, String openKind = "", String openId = "")
        {
            String where = result.Block != null ? $" (block #{result.Block})" : " (" + result.Status + ")";
            return new WalletActionResult(message + where, result.TransactionId, result.Block, openKind, openId);
        }

        #endregion

        #region Actions

        /// <summary>Registers the wallet key's own account.</summary>
        private static WalletAction RegisterAccount()
        {
            return new WalletAction("register", "Register account",
                "Records this wallet key on the chain as an account, so it can own resources and hold grants. Needs open registration, or ask a validator or admin to register the key.",
                new[]
                {
                    new WalletActionField("name", "Name", "How the account is shown.", Required: true),
                    new WalletActionField("kind", "Kind", "", CogAccountKinds.Person, Choices: new[] { CogAccountKinds.Person, CogAccountKinds.Software, CogAccountKinds.Server }),
                    new WalletActionField("description", "Description")
                },
                async (session, values, cancellationToken) =>
                {
                    CogSubmitResult? result = await session.Client.RegisterSelfAsync(Value(values, "name"), Value(values, "kind"), Value(values, "description"), null, cancellationToken).ConfigureAwait(false);
                    await session.RefreshAccountAsync(cancellationToken).ConfigureAwait(false);
                    String address = session.Key!.Address;
                    return result == null
                        ? new WalletActionResult("This key is already registered.", String.Empty, null, "account", address)
                        : Done("Account registered", result, "account", address);
                });
        }

        /// <summary>Registers someone else's key (validators and admins).</summary>
        private static WalletAction RegisterOther()
        {
            return new WalletAction("account", "Register another key",
                "Records someone else's key as an account, for example a CogAgent's or a new colleague's (validators and admins; needed when registration is closed). The public key is in their .cogkey file.",
                new[]
                {
                    new WalletActionField("publicKey", "Public key", "Base64, from their key file or 'cog whoami'.", Required: true, Multiline: true),
                    new WalletActionField("name", "Name", Required: true),
                    new WalletActionField("kind", "Kind", "", CogAccountKinds.Server, Choices: new[] { CogAccountKinds.Server, CogAccountKinds.Software, CogAccountKinds.Person }),
                    new WalletActionField("description", "Description"),
                    new WalletActionField("admin", "Admin", "Only a validator may make an admin.", "no", Choices: new[] { "no", "yes" })
                },
                async (session, values, cancellationToken) =>
                {
                    String publicKey = String.Concat(Value(values, "publicKey").Where(character => !Char.IsWhiteSpace(character)));
                    String address = CogSdk.Crypto.CogAddress.FromPublicKey(publicKey);
                    CogSubmitResult result = await session.Client.RegisterAccountAsync(new AccountRegistration
                    {
                        PublicKey = publicKey,
                        Name = Value(values, "name"),
                        Kind = Value(values, "kind").Length > 0 ? Value(values, "kind") : CogAccountKinds.Server,
                        Description = Value(values, "description"),
                        Admin = Value(values, "admin").Equals("yes", StringComparison.OrdinalIgnoreCase)
                    }, cancellationToken).ConfigureAwait(false);
                    return Done("Registered " + Value(values, "name"), result, "account", address);
                });
        }

        /// <summary>Records a resource owned by the wallet key.</summary>
        private static WalletAction RegisterResource()
        {
            return new WalletAction("resource", "Record a resource",
                "Records a server, service, API or other resource on the chain, owned by this wallet key. Capacity is what can be leased.",
                new[]
                {
                    new WalletActionField("resourceId", "Resource id", "Unique, for example server:web-01 or api:billing.", Required: true),
                    new WalletActionField("name", "Name"),
                    new WalletActionField("kind", "Kind", "", "server", Choices: CogResourceKinds.All),
                    new WalletActionField("endpoint", "Endpoint", "Where it is reached, for example https://web-01:8443/ (APIs are tested at this address)."),
                    new WalletActionField("capacity", "Capacity", "name=amount, for example cores=8, memoryGb=32."),
                    new WalletActionField("visibility", "Visibility", "Public resources can be read by anyone.", "public", Choices: new[] { "public", "private" }),
                    new WalletActionField("parent", "Part of", "Optional parent resource id; grants on the parent cover this one."),
                    new WalletActionField("tags", "Tags", "Comma separated."),
                    new WalletActionField("attributes", "Attributes", "name=value per line.", Multiline: true),
                    new WalletActionField("description", "Description", Multiline: true)
                },
                async (session, values, cancellationToken) =>
                {
                    ResourceRegistration registration = new ResourceRegistration
                    {
                        ResourceId = Value(values, "resourceId"),
                        Name = Value(values, "name"),
                        Kind = Value(values, "kind").Length > 0 ? Value(values, "kind") : "server",
                        Endpoint = Value(values, "endpoint"),
                        Capacity = InputParser.Amounts(Value(values, "capacity")),
                        Visibility = Value(values, "visibility").Length > 0 ? Value(values, "visibility") : "public",
                        ParentResourceId = Value(values, "parent"),
                        Tags = InputParser.List(Value(values, "tags")),
                        Attributes = InputParser.Pairs(Value(values, "attributes")),
                        Description = Value(values, "description")
                    };
                    CogSubmitResult result = await session.Client.RegisterResourceAsync(registration, cancellationToken).ConfigureAwait(false);
                    return Done("Recorded " + registration.ResourceId, result, "resource", registration.ResourceId);
                });
        }

        /// <summary>Grants an account access to a resource.</summary>
        private static WalletAction Grant()
        {
            return new WalletAction("grant", "Grant access",
                "Gives an account permissions on a resource this key owns or manages. use lets it call the resource's API; lease lets it reserve capacity.",
                new[]
                {
                    new WalletActionField("resourceId", "Resource id", "Or * for every resource this key owns.", Required: true),
                    new WalletActionField("grantee", "Grantee address", "The cog... address of the account.", Required: true),
                    new WalletActionField("permissions", "Permissions", "Comma separated: read, use, lease, manage, admin.", CogPermissions.Use, Required: true),
                    new WalletActionField("expires", "Expires after", "For example 30d; empty for never."),
                    new WalletActionField("quota", "Lease quota", "Most it may lease at once, for example cores=4."),
                    new WalletActionField("note", "Note")
                },
                async (session, values, cancellationToken) =>
                {
                    TimeSpan? expires = InputParser.Duration(Value(values, "expires"));
                    (CogSubmitResult result, String grantId) = await session.Client.GrantAsync(Value(values, "resourceId"), Value(values, "grantee"),
                        InputParser.List(Value(values, "permissions")), expires == null ? null : DateTimeOffset.UtcNow + expires.Value,
                        InputParser.Amounts(Value(values, "quota")), Value(values, "note"), cancellationToken).ConfigureAwait(false);
                    return Done("Granted " + grantId, result, "grant", grantId);
                });
        }

        /// <summary>Revokes a grant.</summary>
        private static WalletAction Revoke()
        {
            return new WalletAction("revoke", "Revoke a grant", "Ends a grant at once. Its holder's open leases run until they end.",
                new[]
                {
                    new WalletActionField("grantId", "Grant id", Required: true),
                    new WalletActionField("reason", "Reason")
                },
                async (session, values, cancellationToken) =>
                {
                    String grantId = Value(values, "grantId");
                    CogSubmitResult result = await session.Client.RevokeAsync(grantId, Value(values, "reason"), cancellationToken).ConfigureAwait(false);
                    return Done("Revoked " + grantId, result, "grant", grantId);
                });
        }

        /// <summary>Leases capacity of a resource.</summary>
        private static WalletAction Lease()
        {
            return new WalletAction("lease", "Lease capacity",
                "Reserves part of a resource's capacity for this key for a time (needs a lease grant, or ownership). Leave amounts empty to lease the whole resource.",
                new[]
                {
                    new WalletActionField("resourceId", "Resource id", Required: true),
                    new WalletActionField("amounts", "Amounts", "For example cores=2, memoryGb=4; empty for the whole resource."),
                    new WalletActionField("duration", "For", "For example 30m, 2h or 7d.", "1h", Required: true),
                    new WalletActionField("purpose", "Purpose")
                },
                async (session, values, cancellationToken) =>
                {
                    Dictionary<String, Double> amounts = InputParser.Amounts(Value(values, "amounts"));
                    (CogSubmitResult result, String leaseId) = await session.Client.LeaseAsync(Value(values, "resourceId"), amounts.Count == 0 ? null : amounts,
                        InputParser.Duration(Value(values, "duration"), TimeSpan.FromHours(1))!.Value, Value(values, "purpose"), cancellationToken).ConfigureAwait(false);
                    return Done("Leased " + leaseId, result, "lease", leaseId);
                });
        }

        /// <summary>Releases a lease early.</summary>
        private static WalletAction Release()
        {
            return new WalletAction("release", "Release a lease", "Gives leased capacity back before the lease ends.",
                new[] { new WalletActionField("leaseId", "Lease id", Required: true) },
                async (session, values, cancellationToken) =>
                {
                    String leaseId = Value(values, "leaseId");
                    CogSubmitResult result = await session.Client.ReleaseAsync(leaseId, cancellationToken).ConfigureAwait(false);
                    return Done("Released " + leaseId, result, "lease", leaseId);
                });
        }

        /// <summary>Records usage of a resource.</summary>
        private static WalletAction ReportUsage()
        {
            return new WalletAction("usage", "Report usage", "Records how much of a resource was used (by the owner, or by a lease holder for its lease).",
                new[]
                {
                    new WalletActionField("resourceId", "Resource id", Required: true),
                    new WalletActionField("usage", "Usage", "For example cpuHours=1.5, requests=1200.", Required: true),
                    new WalletActionField("leaseId", "Lease id", "Optional."),
                    new WalletActionField("consumer", "Consumer address", "Optional: who used it."),
                    new WalletActionField("period", "Over the last", "For example 1h.", "1h")
                },
                async (session, values, cancellationToken) =>
                {
                    DateTimeOffset end = DateTimeOffset.UtcNow;
                    UsageReport report = new UsageReport
                    {
                        ResourceId = Value(values, "resourceId"),
                        LeaseId = Value(values, "leaseId"),
                        Consumer = Value(values, "consumer"),
                        Usage = InputParser.Amounts(Value(values, "usage")),
                        PeriodStartUtc = end - InputParser.Duration(Value(values, "period"), TimeSpan.FromHours(1))!.Value,
                        PeriodEndUtc = end
                    };
                    CogSubmitResult result = await session.Client.ReportUsageAsync(report, cancellationToken).ConfigureAwait(false);
                    return Done("Usage recorded for " + report.ResourceId, result, "resource", report.ResourceId);
                });
        }

        /// <summary>Sends a heartbeat (status and current usage) for an owned resource.</summary>
        private static WalletAction Heartbeat()
        {
            return new WalletAction("heartbeat", "Heartbeat", "Records that a resource this key owns is alive, with its status and current usage.",
                new[]
                {
                    new WalletActionField("resourceId", "Resource id", Required: true),
                    new WalletActionField("status", "Status", "", CogResourceStatuses.Online, Choices: CogResourceStatuses.Settable),
                    new WalletActionField("usage", "Usage now", "For example cores=3.5, memoryGb=20.")
                },
                async (session, values, cancellationToken) =>
                {
                    String resourceId = Value(values, "resourceId");
                    Dictionary<String, Double> usage = InputParser.Amounts(Value(values, "usage"));
                    CogSubmitResult result = await session.Client.HeartbeatAsync(resourceId, Value(values, "status").Length > 0 ? Value(values, "status") : CogResourceStatuses.Online,
                        usage.Count == 0 ? null : usage, cancellationToken).ConfigureAwait(false);
                    return Done("Heartbeat for " + resourceId, result, "resource", resourceId);
                });
        }

        /// <summary>Retires an owned resource.</summary>
        private static WalletAction Retire()
        {
            return new WalletAction("retire", "Retire a resource", "Marks a resource as gone for good: no new grants or leases. Its history stays on the chain.",
                new[]
                {
                    new WalletActionField("resourceId", "Resource id", Required: true),
                    new WalletActionField("reason", "Reason")
                },
                async (session, values, cancellationToken) =>
                {
                    String resourceId = Value(values, "resourceId");
                    CogSubmitResult result = await session.Client.RetireResourceAsync(resourceId, Value(values, "reason"), cancellationToken).ConfigureAwait(false);
                    return Done("Retired " + resourceId, result, "resource", resourceId);
                });
        }

        #endregion
    }
}
