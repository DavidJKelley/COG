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
using CogSdk.Client;
using CogSdk.Models;

namespace CogApi.Services
{
    /// <summary>
    /// The COG node's HTTP API (see Program.cs for the list). The chain itself (blocks, transactions, public resources) can be
    /// read by anyone who can reach the node, unless Cog:RequireSignedReads is on; who holds which grants and leases, private
    /// resources and access answers are only shown to the accounts they concern, the resource's managers, admins and validators.
    /// </summary>
    public static class CogEndpoints
    {
        #region Mapping

        /// <summary>Maps every endpoint.</summary>
        public static WebApplication MapCogApi(this WebApplication app)
        {
            ArgumentNullException.ThrowIfNull(app);
            app.MapHealthChecks("/health");
            MapStatus(app);
            MapBlocks(app);
            MapTransactions(app);
            MapAccounts(app);
            MapResources(app);
            MapAccess(app);
            MapInstances(app);
            return app;
        }

        #endregion

        #region Status

        /// <summary>GET /, /api/cog/status, /api/cog/validators, /api/cog/verify.</summary>
        private static void MapStatus(WebApplication app)
        {
            app.MapGet("/", (CogNode node, IConfiguration configuration) => Results.Ok(new
            {
                service = "CogApi",
                status = "running",
                settings = CogNodeHost.DescribeSettings(configuration),
                node = new
                {
                    address = node.Key.Address,
                    sealing = node.IsSealing,
                    blocksSealed = node.BlocksSealed,
                    store = node.Ledger.StoreDescription,
                    peers = node.PeerStatus
                },
                chain = node.Ledger.GetStatus(node.Key.Address)
            }));

            app.MapGet("/api/cog/status", (CogNode node) => Results.Ok(node.Ledger.GetStatus(node.Key.Address)));

            app.MapGet("/api/cog/validators", (HttpContext context, CogNode node) => Read(context, node, _ => Results.Ok(node.Ledger.GetValidators())));

            app.MapGet("/api/cog/verify", (HttpContext context, CogNode node) => Read(context, node, _ => Results.Ok(node.Ledger.Verify())));
        }

        #endregion

        #region Blocks

        /// <summary>Block reads and blocks from peers.</summary>
        private static void MapBlocks(WebApplication app)
        {
            app.MapGet("/api/cog/blocks", (HttpContext context, CogNode node, Int64? from, Int32? limit) =>
                Read(context, node, _ => Results.Ok(node.Ledger.GetBlocks(from ?? 0, limit ?? 50))));

            app.MapGet("/api/cog/blocks/latest", (HttpContext context, CogNode node, Int32? limit) =>
                Read(context, node, _ => Results.Ok(node.Ledger.GetLatestBlocks(limit ?? 20))));

            app.MapGet("/api/cog/blocks/{indexOrHash}", (HttpContext context, CogNode node, String indexOrHash) =>
                Read(context, node, _ => node.Ledger.GetBlock(indexOrHash) is CogBlock block ? Results.Ok(block) : NotFound("No such block: " + indexOrHash)));

            // A block sealed by another validator; the sender must sign as a validator.
            app.MapPost("/api/cog/blocks", async (HttpContext context, CogNode node, CogBlock block, CancellationToken cancellationToken) =>
            {
                CogRequestVerification caller = await node.AuthenticateAsync(context);
                if (!caller.Valid)
                {
                    return Error(StatusCodes.Status401Unauthorized, "Blocks must be sent signed by a validator. " + caller.Error);
                }
                if (!node.Ledger.IsValidator(caller.Address))
                {
                    return Error(StatusCodes.Status403Forbidden, "Only validators may send blocks.");
                }
                (CogBlockAcceptance result, String error) = await node.Ledger.AcceptBlockAsync(block, cancellationToken);
                return result switch
                {
                    CogBlockAcceptance.Accepted or CogBlockAcceptance.Known => Results.Ok(new { result = result.ToString().ToLowerInvariant(), height = node.Ledger.Height }),
                    CogBlockAcceptance.Invalid => Error(StatusCodes.Status400BadRequest, error),
                    _ => Results.Json(new { result = result.ToString().ToLowerInvariant(), error, height = node.Ledger.Height }, statusCode: StatusCodes.Status409Conflict)
                };
            });
        }

        #endregion

        #region Transactions

        /// <summary>Submitting and reading transactions.</summary>
        private static void MapTransactions(WebApplication app)
        {
            // The transaction carries its own signature, so the request need not be signed.
            app.MapPost("/api/cog/transactions", async (CogNode node, CogPeerClient peers, CogTransaction transaction, CancellationToken cancellationToken) =>
            {
                CogSubmitResult result = await node.Ledger.SubmitAsync(transaction, cancellationToken);
                if (!result.Accepted)
                {
                    return Results.BadRequest(result);
                }
                if (result.Status == "pending" && !node.IsSealing)
                {
                    // Not a sealing node: pass it on so a validator gets it.
                    _ = peers.ForwardTransactionAsync(transaction, CancellationToken.None);
                }
                return Results.Accepted("/api/cog/transactions/" + result.TransactionId, result);
            });

            app.MapGet("/api/cog/transactions/{id}", (HttpContext context, CogNode node, String id) =>
                Read(context, node, _ => node.Ledger.GetTransaction(id) is CogTransactionInfo info ? Results.Ok(info) : NotFound("No such transaction: " + id)));

            app.MapGet("/api/cog/transactions", (HttpContext context, CogNode node, String? address, String? type, Int32? limit) =>
                Read(context, node, _ => Results.Ok(node.Ledger.GetTransactions(Empty(address), Empty(type), Math.Clamp(limit ?? 50, 1, 1000)))));

            app.MapGet("/api/cog/pending", (HttpContext context, CogNode node) => Read(context, node, _ => Results.Ok(node.Ledger.GetPending())));
        }

        #endregion

        #region Accounts

        /// <summary>Accounts, nonces, and what an account holds.</summary>
        private static void MapAccounts(WebApplication app)
        {
            app.MapGet("/api/cog/accounts", (HttpContext context, CogNode node, String? kind, Int32? limit) =>
                Read(context, node, _ => Results.Ok(node.Ledger.GetAccounts(Empty(kind), Math.Clamp(limit ?? 200, 1, 5000)))));

            app.MapGet("/api/cog/accounts/{address}", (HttpContext context, CogNode node, String address) =>
                Read(context, node, _ => node.Ledger.GetAccount(address) is CogAccount account ? Results.Ok(account) : NotFound("No such account: " + address)));

            app.MapGet("/api/cog/accounts/{address}/nonce", (CogNode node, String address) =>
            {
                (Int64 confirmed, Int64 next) = node.Ledger.GetNonce(address);
                return Results.Ok(new CogNonceInfo { Address = address, Confirmed = confirmed, Next = next });
            });

            app.MapGet("/api/cog/accounts/{address}/grants", (HttpContext context, CogNode node, String address) =>
                Signed(context, node, caller => SelfOrAdmin(node, caller, address)
                    ? Results.Ok(node.Ledger.GetGrants(grantee: address))
                    : Error(StatusCodes.Status403Forbidden, "Only the account itself, an admin or a validator may list its grants.")));

            app.MapGet("/api/cog/accounts/{address}/leases", (HttpContext context, CogNode node, String address, Boolean? active) =>
                Signed(context, node, caller => SelfOrAdmin(node, caller, address)
                    ? Results.Ok(node.Ledger.GetLeases(holder: address, activeOnly: active ?? false))
                    : Error(StatusCodes.Status403Forbidden, "Only the account itself, an admin or a validator may list its leases.")));
        }

        #endregion

        #region Resources, grants and leases

        /// <summary>Resources and what is granted and leased on them.</summary>
        private static void MapResources(WebApplication app)
        {
            app.MapGet("/api/cog/resources", (HttpContext context, CogNode node, String? kind, String? owner, String? tag, String? status, String? q, Boolean? includeRetired, Int32? limit) =>
                Read(context, node, caller =>
                {
                    IEnumerable<CogResource> resources = node.Ledger.GetResources()
                        .Where(resource => includeRetired == true || resource.Status != CogResourceStatuses.Retired)
                        .Where(resource => String.IsNullOrEmpty(kind) || resource.Kind == kind)
                        .Where(resource => String.IsNullOrEmpty(owner) || resource.Owner == owner)
                        .Where(resource => String.IsNullOrEmpty(tag) || resource.Tags.Contains(tag.ToLowerInvariant()))
                        .Where(resource => String.IsNullOrEmpty(status) || resource.Status == status)
                        .Where(resource => String.IsNullOrEmpty(q) || resource.ResourceId.Contains(q, StringComparison.OrdinalIgnoreCase)
                            || resource.Name.Contains(q, StringComparison.OrdinalIgnoreCase) || resource.Description.Contains(q, StringComparison.OrdinalIgnoreCase))
                        .Where(resource => Visible(node, caller, resource));
                    return Results.Ok(resources.Take(Math.Clamp(limit ?? 200, 1, 5000)).ToList());
                }));

            app.MapGet("/api/cog/resources/{id}", (HttpContext context, CogNode node, String id) =>
                Read(context, node, caller => node.Ledger.GetResource(id) is CogResource resource && Visible(node, caller, resource)
                    ? Results.Ok(resource) : NotFound("No such resource: " + id)));

            app.MapGet("/api/cog/resources/{id}/grants", (HttpContext context, CogNode node, String id) =>
                Signed(context, node, caller => Manages(node, caller, id)
                    ? Results.Ok(node.Ledger.GetGrants(resourceId: id))
                    : Error(StatusCodes.Status403Forbidden, "Only the resource's owner, managers and admins may list its grants.")));

            app.MapGet("/api/cog/resources/{id}/leases", (HttpContext context, CogNode node, String id, Boolean? active) =>
                Signed(context, node, caller => Manages(node, caller, id)
                    ? Results.Ok(node.Ledger.GetLeases(resourceId: id, activeOnly: active ?? true))
                    : Error(StatusCodes.Status403Forbidden, "Only the resource's owner, managers and admins may list its leases.")));

            app.MapGet("/api/cog/resources/{id}/usage", (HttpContext context, CogNode node, String id, Int32? limit) =>
                Signed(context, node, caller =>
                {
                    List<CogUsageRecord> usage = node.Ledger.GetUsage(id, Math.Clamp(limit ?? 50, 1, 5000));
                    return Results.Ok(Manages(node, caller, id) ? usage : usage.Where(record => record.Consumer == caller || record.ReportedBy == caller).ToList());
                }));

            app.MapGet("/api/cog/grants/{id}", (HttpContext context, CogNode node, String id) =>
                Signed(context, node, caller => node.Ledger.GetGrant(id) is CogGrant grant
                    && (grant.Grantee == caller || grant.Grantor == caller || Manages(node, caller, grant.ResourceId) || SelfOrAdmin(node, caller, String.Empty))
                    ? Results.Ok(grant) : NotFound("No such grant: " + id)));

            app.MapGet("/api/cog/leases/{id}", (HttpContext context, CogNode node, String id) =>
                Signed(context, node, caller => node.Ledger.GetLease(id) is CogLease lease && (lease.Holder == caller || Manages(node, caller, lease.ResourceId))
                    ? Results.Ok(lease) : NotFound("No such lease: " + id)));
        }

        #endregion

        #region Access

        /// <summary>GET /api/cog/access: may an account do something with a resource now?</summary>
        private static void MapAccess(WebApplication app)
        {
            app.MapGet("/api/cog/access", (HttpContext context, CogNode node, String? resource, String? address, String? permission) =>
                Signed(context, node, caller =>
                {
                    if (String.IsNullOrWhiteSpace(resource))
                    {
                        return Error(StatusCodes.Status400BadRequest, "resource is required.");
                    }
                    String who = String.IsNullOrWhiteSpace(address) ? caller : address.Trim();
                    if (who != caller && !Manages(node, caller, resource) && !SelfOrAdmin(node, caller, String.Empty))
                    {
                        return Error(StatusCodes.Status403Forbidden, "Ask about yourself, or about a resource you own or manage.");
                    }
                    return Results.Ok(node.Ledger.CheckAccess(resource.Trim(), who, String.IsNullOrWhiteSpace(permission) ? CogPermissions.Use : permission.Trim()));
                }));
        }

        #endregion

        #region Instances and licenses

        /// <summary>Registered instances, and GET /api/cog/license: is the license key that signed this request good now?</summary>
        private static void MapInstances(WebApplication app)
        {
            app.MapGet("/api/cog/instances", (HttpContext context, CogNode node, String? product, String? status, Int32? limit) =>
                Read(context, node, _ => Results.Ok(node.Ledger.GetInstances(Empty(product), Empty(status), Math.Clamp(limit ?? 200, 1, 5000)))));

            app.MapGet("/api/cog/instances/{id}", (HttpContext context, CogNode node, String id) =>
                Read(context, node, _ => node.Ledger.GetInstance(id) is CogInstance instance ? Results.Ok(instance) : NotFound("No such instance: " + id)));

            // The signature proves the caller has the license key; the key itself is never sent.
            app.MapGet("/api/cog/license", (HttpContext context, CogNode node, String? product) =>
                Signed(context, node, caller => Results.Ok(node.Ledger.CheckLicense(caller, Empty(product) ?? CogInstance.IcomProduct))));
        }

        #endregion

        #region Who may see what

        /// <summary>Runs a read: checks a signature when there is one, and requires one when RequireSignedReads.</summary>
        private static async Task<IResult> Read(HttpContext context, CogNode node, Func<String, IResult> read)
        {
            CogRequestVerification caller = await node.AuthenticateAsync(context);
            if (caller.Signed && !caller.Valid)
            {
                return Error(StatusCodes.Status401Unauthorized, caller.Error);
            }
            if (!caller.Signed && node.Options.RequireSignedReads)
            {
                return Error(StatusCodes.Status401Unauthorized, "This node only answers signed requests.");
            }
            return read(caller.Valid ? caller.Address : String.Empty);
        }

        /// <summary>Runs a call that needs to know the caller (a valid signature).</summary>
        private static async Task<IResult> Signed(HttpContext context, CogNode node, Func<String, IResult> call)
        {
            CogRequestVerification caller = await node.AuthenticateAsync(context);
            if (!caller.Valid)
            {
                return Error(StatusCodes.Status401Unauthorized, "Sign the request with your COG key. " + caller.Error);
            }
            return call(caller.Address);
        }

        /// <summary>Whether the caller is the account, an admin or a validator (address empty: admin or validator).</summary>
        private static Boolean SelfOrAdmin(CogNode node, String caller, String address)
        {
            if (caller.Length == 0)
            {
                return false;
            }
            if (caller == address)
            {
                return true;
            }
            CogAccount? account = node.Ledger.GetAccount(caller);
            return account != null && !account.Disabled && (account.Admin || account.Validator);
        }

        /// <summary>Whether the caller holds manage on the resource.</summary>
        private static Boolean Manages(CogNode node, String caller, String resourceId)
        {
            return caller.Length > 0 && node.Ledger.CheckAccess(resourceId, caller, CogPermissions.Manage).Allowed;
        }

        /// <summary>Public resources for everyone; private ones for those who may read them.</summary>
        private static Boolean Visible(CogNode node, String caller, CogResource resource)
        {
            return resource.Visibility == "public" || (caller.Length > 0 && node.Ledger.CheckAccess(resource.ResourceId, caller, CogPermissions.Read).Allowed);
        }

        /// <summary>A JSON error.</summary>
        private static IResult Error(Int32 status, String error)
        {
            return Results.Json(new { error }, statusCode: status);
        }

        /// <summary>A JSON 404.</summary>
        private static IResult NotFound(String error)
        {
            return Error(StatusCodes.Status404NotFound, error);
        }

        /// <summary>Null for empty text.</summary>
        private static String? Empty(String? value)
        {
            return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        #endregion
    }
}
