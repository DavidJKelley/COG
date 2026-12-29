// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using System.Net.Http;
using System.Text.Json;
using CogChain;
using CogSdk.Client;
using CogSdk.Crypto;
using CogSdk.Hosting;
using CogSdk.Models;
using CogSdk.Payloads;

namespace CogCli
{
    /// <summary>
    /// The "cog" commands. RunAsync parses the arguments, runs one command and returns the exit code (0 ok, 1 failed,
    /// 2 usage). Output goes to the given writers so the commands can be tested.
    /// </summary>
    public static class CogCommandLine
    {
        #region Help

        /// <summary>The command list shown by "cog help".</summary>
        public const String Help = @"cog: the COG command line (a resource blockchain)

Options for every command:
  --url <node>        COG node (default COG_URL, else http://localhost:5192/)
  --key <file>        your key file (default COG_KEY_FILE); needed to sign
  --json              print JSON instead of text

Keys and accounts
  keygen <file> [--name n] [--force]         create a key file (keep it private)
  whoami                                     address and account of --key
  register --name n [--kind server|software|person] [--description d]
                                             register --key's account (once)
  register --publickey k --name n [--kind k] [--admin]
                                             register someone else's key (validators and admins)
  account [address]                          show an account (default: yours)
  accounts [--kind k]                        list accounts
  nonce [address]                            confirmed and next nonce

Resources
  resource register --id server:web-01 [--name n] [--kind server] [--endpoint url]
                    [--capacity cores=16,memoryGb=64] [--attr os=linux] [--tag a,b]
                    [--visibility public|private] [--parent id] [--description d]
  resource server [--id server:host] [--endpoint host] [--tag a,b]
                                             measure this machine and record (or update) it
  resource update --id id [--name n] [--endpoint url] [--capacity ...] [--status s] [--owner addr]
  resource retire --id id [--reason r]
  resource show <id>                         one resource
  resources [--kind k] [--owner a] [--tag t] [--status s] [--q text] [--all]
  heartbeat --id id [--status online] [--usage cores=2]

Access
  grant --resource id --to address --permissions use,lease [--expires 7d|2027-01-01] [--quota cores=4] [--note n]
  revoke --grant id [--reason r]
  grants (--resource id | --address addr)    grants on a resource, or held by an account
  access --resource id [--address a] [--permission use]
                                             may the account (default you) do this now?

Leases and usage
  lease --resource id [--amount cores=2,memoryGb=8] [--seconds 3600] [--purpose p]
  release --lease id
  leases (--resource id | --address addr) [--all]
  usage --resource id [--usage coreHours=3] [--lease id] [--from iso] [--to iso]
                                             report usage (without --usage: list it)

Licensed instances (ICOM installations)
  license new --id icom-01 --license-file f  make a license key; prints the public half to register
  license check --license-file f [--product icom]
                                             ask COG whether the license is good now
  instance register --id icom-01 (--license-file f | --publickey k) [--name n] [--licensee l]
                    [--product icom] [--expires 365d]
                                             register a valid instance (validators and admins); with
                                             --license-file a new license key is written to that new file
  instance rekey --id i (--license-file f | --publickey k)
                                             give it a new license key; the old one stops working
  instance renew --id i --expires 365d|never
  instance suspend | resume | revoke --id i [--reason r]
  instance show <id>
  instances [--product icom] [--status active|suspended|revoked]

Using resources
  call --resource id --path /api/x [--method GET] [--body json]
                                             signed call to a COG-protected API

Chain
  status                                     the chain: height, validators, counts
  blocks [--from n] [--limit n]              blocks (default the latest 10)
  block <index|hash>                         one block with its transactions
  tx <id>                                    one transaction
  pending                                    transactions waiting for a block
  verify                                     download the whole chain and check every block here
  validator add --address a --publickey k [--name n] [--url u]
  validator remove --address a
";

        #endregion

        #region Running

        /// <summary>Runs one command; returns 0 on success, 1 on failure, 2 on a usage error.</summary>
        public static async Task<Int32> RunAsync(String[] args, TextWriter output, TextWriter error, CancellationToken cancellationToken = default)
        {
            CliArguments arguments = new CliArguments(args);
            String command = (arguments.Word(0) ?? "help").ToLowerInvariant();
            try
            {
                CogCommandContext context = new CogCommandContext(arguments, output);
                await RunCommandAsync(command, context, cancellationToken).ConfigureAwait(false);
                context.Dispose();
                return 0;
            }
            catch (CliUsageException exception)
            {
                await error.WriteLineAsync("cog " + command + ": " + exception.Message + " (cog help shows the commands)").ConfigureAwait(false);
                return 2;
            }
            catch (Exception exception) when (exception is CogApiException || exception is HttpRequestException || exception is IOException
                || exception is InvalidOperationException || exception is InvalidDataException || exception is TimeoutException || exception is FormatException
                || exception is System.Security.Cryptography.CryptographicException || exception is TaskCanceledException)
            {
                await error.WriteLineAsync("cog " + command + " failed: " + exception.Message).ConfigureAwait(false);
                return 1;
            }
        }

        /// <summary>Dispatches to the command.</summary>
        private static Task RunCommandAsync(String command, CogCommandContext context, CancellationToken cancellationToken)
        {
            CliArguments args = context.Args;
            switch (command)
            {
                case "help":
                case "-h":
                case "--help":
                    context.Output.Write(Help);
                    return Task.CompletedTask;
                case "keygen": return KeygenAsync(context);
                case "whoami": return WhoAmIAsync(context, cancellationToken);
                case "register": return RegisterAsync(context, cancellationToken);
                case "account": return AccountAsync(context, cancellationToken);
                case "accounts": return Print(context, context.Client.GetAccountsAsync(args.Get("kind"), (Int32)args.GetInt("limit", 200), cancellationToken));
                case "nonce": return Print(context, context.Client.GetNonceAsync(args.Word(1) ?? context.RequireKey().Address, cancellationToken));
                case "resource": return ResourceAsync(context, cancellationToken);
                case "resources": return ResourcesAsync(context, cancellationToken);
                case "heartbeat": return Submit(context, context.Client.HeartbeatAsync(args.Require("id"), args.Get("status", CogResourceStatuses.Online), args.GetAmounts("usage"), cancellationToken));
                case "grant": return GrantAsync(context, cancellationToken);
                case "revoke": return Submit(context, context.Client.RevokeAsync(args.Require("grant"), args.Get("reason", String.Empty), cancellationToken));
                case "grants": return GrantsAsync(context, cancellationToken);
                case "access": return AccessAsync(context, cancellationToken);
                case "lease": return LeaseAsync(context, cancellationToken);
                case "release": return Submit(context, context.Client.ReleaseAsync(args.Require("lease"), cancellationToken));
                case "leases": return LeasesAsync(context, cancellationToken);
                case "usage": return UsageAsync(context, cancellationToken);
                case "license": return LicenseAsync(context, cancellationToken);
                case "instance": return InstanceAsync(context, cancellationToken);
                case "instances": return InstancesAsync(context, cancellationToken);
                case "call": return CallAsync(context, cancellationToken);
                case "status": return StatusAsync(context, cancellationToken);
                case "blocks": return BlocksAsync(context, cancellationToken);
                case "block": return BlockAsync(context, cancellationToken);
                case "tx": return TransactionAsync(context, cancellationToken);
                case "pending": return Print(context, context.Client.GetPendingAsync(cancellationToken));
                case "verify": return VerifyAsync(context, cancellationToken);
                case "validator": return ValidatorAsync(context, cancellationToken);
                default: throw new CliUsageException("unknown command.");
            }
        }

        #endregion

        #region Keys and accounts

        /// <summary>keygen.</summary>
        private static Task KeygenAsync(CogCommandContext context)
        {
            String file = context.Args.Word(1) ?? context.Args.Get("out") ?? throw new CliUsageException("give the key file to create, e.g. cog keygen my.cogkey");
            using CogKeyPair key = CogKeyPair.Create(context.Args.Get("name", String.Empty));
            key.Save(file, context.Args.Has("force"));
            context.Line("Created " + Path.GetFullPath(file));
            context.Line("Address:    " + key.Address);
            context.Line("Public key: " + key.PublicKey);
            context.Line("Keep the file private: it holds the private key.");
            return Task.CompletedTask;
        }

        /// <summary>whoami.</summary>
        private static async Task WhoAmIAsync(CogCommandContext context, CancellationToken cancellationToken)
        {
            CogKeyPair key = context.RequireKey();
            CogAccount? account = await context.Client.GetAccountAsync(key.Address, cancellationToken).ConfigureAwait(false);
            if (context.Json)
            {
                context.PrintJson(new { key.Address, key.PublicKey, registered = account != null, account });
                return;
            }
            context.Line("Address:    " + key.Address);
            context.Line("Node:       " + context.Client.BaseUrl);
            context.Line(account == null ? "Account:    not registered (cog register --name ...)" : $"Account:    {account.Name} ({account.Kind}){(account.Admin ? ", admin" : "")}{(account.Validator ? ", validator" : "")}, nonce {account.Nonce}");
        }

        /// <summary>register.</summary>
        private static async Task RegisterAsync(CogCommandContext context, CancellationToken cancellationToken)
        {
            CogKeyPair key = context.RequireKey();
            String? publicKey = context.Args.Get("publickey");
            if (!String.IsNullOrWhiteSpace(publicKey))
            {
                // Someone else's key: only validators and admins may register other accounts.
                context.PrintSubmit(await context.Client.RegisterAccountAsync(new AccountRegistration
                {
                    PublicKey = publicKey.Trim(),
                    Name = context.Args.Require("name"),
                    Kind = context.Args.Get("kind", CogAccountKinds.Software),
                    Description = context.Args.Get("description", String.Empty),
                    Metadata = context.Args.GetPairs("meta"),
                    Admin = context.Args.Has("admin")
                }, cancellationToken).ConfigureAwait(false));
                return;
            }
            CogSubmitResult? result = await context.Client.RegisterSelfAsync(context.Args.Get("name", key.Name.Length > 0 ? key.Name : Environment.MachineName),
                context.Args.Get("kind", CogAccountKinds.Software), context.Args.Get("description", String.Empty), context.Args.GetPairs("meta"), cancellationToken).ConfigureAwait(false);
            if (result == null)
            {
                context.Line(key.Address + " is already registered.");
                return;
            }
            context.PrintSubmit(result);
        }

        /// <summary>account.</summary>
        private static async Task AccountAsync(CogCommandContext context, CancellationToken cancellationToken)
        {
            String address = context.Args.Word(1) ?? context.RequireKey().Address;
            CogAccount account = await context.Client.GetAccountAsync(address, cancellationToken).ConfigureAwait(false)
                ?? throw new InvalidOperationException("No such account: " + address);
            context.PrintJson(account);
        }

        #endregion

        #region Resources

        /// <summary>resource register | server | update | retire | show.</summary>
        private static async Task ResourceAsync(CogCommandContext context, CancellationToken cancellationToken)
        {
            CliArguments args = context.Args;
            String action = (args.Word(1) ?? String.Empty).ToLowerInvariant();
            switch (action)
            {
                case "register":
                    await Submit(context, context.Client.RegisterResourceAsync(new ResourceRegistration
                    {
                        ResourceId = args.Require("id"),
                        Name = args.Get("name", String.Empty),
                        Kind = args.Get("kind", CogResourceKinds.Server),
                        Description = args.Get("description", String.Empty),
                        Endpoint = args.Get("endpoint", String.Empty),
                        Capacity = args.GetAmounts("capacity"),
                        Attributes = args.GetPairs("attr"),
                        Tags = args.GetList("tag"),
                        Visibility = args.Get("visibility", "public"),
                        ParentResourceId = args.Get("parent", String.Empty)
                    }, cancellationToken)).ConfigureAwait(false);
                    return;

                case "server":
                    {
                        // The agent's single pass does exactly this: register the account and machine, or update the capacity.
                        CogAgentOptions options = new CogAgentOptions
                        {
                            ServerResourceId = args.Get("id", String.Empty),
                            ServerEndpoint = args.Get("endpoint", String.Empty),
                            Tags = args.GetList("tag"),
                            Visibility = args.Get("visibility", "public")
                        };
                        context.RequireKey();
                        CogResourceAgent agent = new CogResourceAgent(options, context.Client);
                        CogAgentCycle cycle = await agent.RunOnceAsync(cancellationToken).ConfigureAwait(false);
                        if (cycle.Error.Length > 0)
                        {
                            throw new InvalidOperationException(cycle.Error);
                        }
                        context.Line((cycle.RegisteredResources.Contains(agent.ServerResourceId) ? "Registered " : cycle.UpdatedResources.Count > 0 ? "Updated " : "Heartbeat for ") + agent.ServerResourceId);
                        CogResource? resource = await context.Client.GetResourceAsync(agent.ServerResourceId, cancellationToken).ConfigureAwait(false);
                        if (resource != null)
                        {
                            PrintResource(context, resource);
                        }
                        return;
                    }

                case "update":
                    await Submit(context, context.Client.UpdateResourceAsync(new ResourceUpdate
                    {
                        ResourceId = args.Require("id"),
                        Name = args.Get("name"),
                        Description = args.Get("description"),
                        Endpoint = args.Get("endpoint"),
                        Capacity = args.Get("capacity") == null ? null : args.GetAmounts("capacity"),
                        Attributes = args.Get("attr") == null ? null : args.GetPairs("attr"),
                        Tags = args.Get("tag") == null ? null : args.GetList("tag"),
                        Visibility = args.Get("visibility"),
                        Status = args.Get("status"),
                        Owner = args.Get("owner")
                    }, cancellationToken)).ConfigureAwait(false);
                    return;

                case "retire":
                    await Submit(context, context.Client.RetireResourceAsync(args.Require("id"), args.Get("reason", String.Empty), cancellationToken)).ConfigureAwait(false);
                    return;

                case "show":
                    {
                        String id = args.Word(2) ?? args.Require("id");
                        CogResource resource = await context.Client.GetResourceAsync(id, cancellationToken).ConfigureAwait(false)
                            ?? throw new InvalidOperationException("No such resource: " + id);
                        if (context.Json) context.PrintJson(resource);
                        else PrintResource(context, resource);
                        return;
                    }

                default:
                    throw new CliUsageException("use resource register | server | update | retire | show.");
            }
        }

        /// <summary>resources.</summary>
        private static async Task ResourcesAsync(CogCommandContext context, CancellationToken cancellationToken)
        {
            CliArguments args = context.Args;
            List<CogResource> resources = await context.Client.GetResourcesAsync(new CogResourceQuery
            {
                Kind = args.Get("kind"),
                Owner = args.Get("owner"),
                Tag = args.Get("tag"),
                Status = args.Get("status"),
                Text = args.Get("q"),
                IncludeRetired = args.Has("all"),
                Limit = (Int32)args.GetInt("limit", 200)
            }, cancellationToken).ConfigureAwait(false);
            if (context.Json)
            {
                context.PrintJson(resources);
                return;
            }
            context.Line($"{"RESOURCE",-32} {"KIND",-9} {"STATUS",-11} {"CAPACITY (free)",-40} OWNER");
            foreach (CogResource resource in resources)
            {
                String capacity = String.Join(", ", resource.Capacity.Select(entry => $"{entry.Key} {entry.Value:0.##} ({resource.Free(entry.Key):0.##})"));
                context.Line($"{Cut(resource.ResourceId, 32),-32} {Cut(resource.Kind, 9),-9} {resource.Status,-11} {Cut(capacity, 40),-40} {resource.Owner}");
            }
            context.Line(resources.Count + " resource(s)");
        }

        /// <summary>Prints a resource as text.</summary>
        private static void PrintResource(CogCommandContext context, CogResource resource)
        {
            context.Line($"{resource.ResourceId}  {resource.Name}  [{resource.Kind}, {resource.Status}, {resource.Visibility}]");
            context.Line("  Owner:      " + resource.Owner);
            if (resource.Endpoint.Length > 0) context.Line("  Endpoint:   " + resource.Endpoint);
            if (resource.Description.Length > 0) context.Line("  About:      " + resource.Description);
            foreach (KeyValuePair<String, Double> entry in resource.Capacity)
            {
                Double used = resource.Usage.TryGetValue(entry.Key, out Double value) ? value : 0;
                context.Line($"  {entry.Key,-11} {entry.Value,10:0.##} total  {resource.Free(entry.Key),10:0.##} free to lease  {used,10:0.##} in use");
            }
            foreach (KeyValuePair<String, String> entry in resource.Attributes.Where(entry => entry.Value.Length > 0))
            {
                context.Line($"  {entry.Key + ":",-14}{entry.Value}");
            }
            if (resource.Tags.Count > 0) context.Line("  Tags:       " + String.Join(", ", resource.Tags));
            if (resource.LastHeartbeatUtc != null) context.Line("  Heartbeat:  " + resource.LastHeartbeatUtc.Value.ToString("u"));
            context.Line($"  Recorded in block {resource.RegisteredBlock}, last changed in block {resource.UpdatedBlock}");
        }

        #endregion

        #region Access

        /// <summary>grant.</summary>
        private static async Task GrantAsync(CogCommandContext context, CancellationToken cancellationToken)
        {
            CliArguments args = context.Args;
            List<String> permissions = args.GetList("permissions");
            if (permissions.Count == 0)
            {
                permissions.Add(CogPermissions.Use);
            }
            (CogSubmitResult result, String grantId) = await context.Client.GrantAsync(args.Require("resource"), args.Require("to"), permissions,
                CliArguments.ParseExpiry(args.Get("expires"), DateTimeOffset.UtcNow), args.GetAmounts("quota"), args.Get("note", String.Empty), cancellationToken).ConfigureAwait(false);
            context.Line("Grant: " + grantId);
            context.PrintSubmit(result);
        }

        /// <summary>grants.</summary>
        private static async Task GrantsAsync(CogCommandContext context, CancellationToken cancellationToken)
        {
            String? resource = context.Args.Get("resource");
            List<CogGrant> grants = resource != null
                ? await context.Client.GetResourceGrantsAsync(resource, cancellationToken).ConfigureAwait(false)
                : await context.Client.GetAccountGrantsAsync(context.Args.Get("address") ?? context.RequireKey().Address, cancellationToken).ConfigureAwait(false);
            if (context.Json)
            {
                context.PrintJson(grants);
                return;
            }
            DateTimeOffset now = DateTimeOffset.UtcNow;
            foreach (CogGrant grant in grants)
            {
                String state = grant.Revoked ? "revoked" : grant.IsActive(now) ? "active" : "expired";
                context.Line($"{grant.GrantId}  {grant.ResourceId}  {grant.Grantee}  {String.Join(",", grant.Permissions)}  {state}{(grant.ExpiresUtc != null ? "  until " + grant.ExpiresUtc.Value.ToString("u") : "")}");
            }
            context.Line(grants.Count + " grant(s)");
        }

        /// <summary>access.</summary>
        private static async Task AccessAsync(CogCommandContext context, CancellationToken cancellationToken)
        {
            CogAccessDecision decision = await context.Client.CheckAccessAsync(context.Args.Require("resource"),
                context.Args.Get("address") ?? context.RequireKey().Address, context.Args.Get("permission", CogPermissions.Use), cancellationToken).ConfigureAwait(false);
            if (context.Json)
            {
                context.PrintJson(decision);
                return;
            }
            context.Line($"{(decision.Allowed ? "ALLOWED" : "DENIED")}: {decision.Address} {decision.Permission} {decision.ResourceId} ({decision.Reason}{(decision.GrantId.Length > 0 ? ", grant " + decision.GrantId : "")}) at block {decision.Height}");
        }

        #endregion

        #region Leases and usage

        /// <summary>lease.</summary>
        private static async Task LeaseAsync(CogCommandContext context, CancellationToken cancellationToken)
        {
            CliArguments args = context.Args;
            (CogSubmitResult result, String leaseId) = await context.Client.LeaseAsync(args.Require("resource"), args.GetAmounts("amount"),
                TimeSpan.FromSeconds(args.GetInt("seconds", 3600)), args.Get("purpose", String.Empty), cancellationToken).ConfigureAwait(false);
            context.Line("Lease: " + leaseId);
            context.PrintSubmit(result);
        }

        /// <summary>leases.</summary>
        private static async Task LeasesAsync(CogCommandContext context, CancellationToken cancellationToken)
        {
            String? resource = context.Args.Get("resource");
            Boolean all = context.Args.Has("all");
            List<CogLease> leases = resource != null
                ? await context.Client.GetResourceLeasesAsync(resource, !all, cancellationToken).ConfigureAwait(false)
                : await context.Client.GetAccountLeasesAsync(context.Args.Get("address") ?? context.RequireKey().Address, cancellationToken).ConfigureAwait(false);
            if (context.Json)
            {
                context.PrintJson(leases);
                return;
            }
            foreach (CogLease lease in leases)
            {
                String amounts = lease.Amounts.Count == 0 ? "whole resource" : String.Join(", ", lease.Amounts.Select(entry => $"{entry.Key} {entry.Value:0.##}"));
                context.Line($"{lease.LeaseId}  {lease.ResourceId}  {amounts}  {lease.Status}  until {lease.ExpiresUtc:u}  {lease.Holder}");
            }
            context.Line(leases.Count + " lease(s)");
        }

        /// <summary>usage (report with --usage, else list).</summary>
        private static async Task UsageAsync(CogCommandContext context, CancellationToken cancellationToken)
        {
            CliArguments args = context.Args;
            String resource = args.Require("resource");
            if (args.Get("usage") == null)
            {
                await Print(context, context.Client.GetResourceUsageAsync(resource, (Int32)args.GetInt("limit", 50), cancellationToken)).ConfigureAwait(false);
                return;
            }
            DateTimeOffset end = CliArguments.ParseExpiry(args.Get("to"), DateTimeOffset.UtcNow) ?? DateTimeOffset.UtcNow;
            DateTimeOffset start = args.Get("from") is String from ? DateTimeOffset.Parse(from, System.Globalization.CultureInfo.InvariantCulture) : end.AddHours(-1);
            await Submit(context, context.Client.ReportUsageAsync(new UsageReport
            {
                ResourceId = resource,
                LeaseId = args.Get("lease", String.Empty),
                Usage = args.GetAmounts("usage"),
                PeriodStartUtc = start,
                PeriodEndUtc = end
            }, cancellationToken)).ConfigureAwait(false);
        }

        #endregion

        #region Instances and licenses

        /// <summary>license new | check.</summary>
        private static async Task LicenseAsync(CogCommandContext context, CancellationToken cancellationToken)
        {
            CliArguments args = context.Args;
            switch ((args.Word(1) ?? String.Empty).ToLowerInvariant())
            {
                case "new":
                    {
                        using CogLicenseKey created = NewLicense(context, args.Require("id"), args.Require("license-file"));
                        context.Line("Public key: " + created.PublicKey);
                        context.Line("Register it with: cog instance register --id " + created.InstanceId + " --publickey <public key>");
                        return;
                    }

                case "check":
                    {
                        using CogLicenseKey license = CogLicenseKey.Load(args.Require("license-file"));
                        using CogClient client = new CogClient(context.Client.BaseUrl, license.Key, TimeSpan.FromSeconds(args.GetInt("timeout", 30)));
                        CogLicenseDecision decision = await client.CheckLicenseAsync(args.Get("product", CogInstance.IcomProduct), cancellationToken).ConfigureAwait(false);
                        if (context.Json)
                        {
                            context.PrintJson(decision);
                            return;
                        }
                        context.Line($"{(decision.Valid ? "VALID" : "NOT VALID")}: {license.InstanceId} for {decision.Product} ({decision.Reason}){Until(decision.ExpiresUtc)} at block {decision.Height} of {decision.ChainId}");
                        return;
                    }

                default:
                    throw new CliUsageException("use license new | check.");
            }
        }

        /// <summary>instance register | rekey | renew | suspend | resume | revoke | show.</summary>
        private static async Task InstanceAsync(CogCommandContext context, CancellationToken cancellationToken)
        {
            CliArguments args = context.Args;
            String action = (args.Word(1) ?? String.Empty).ToLowerInvariant();
            switch (action)
            {
                case "register":
                    await WithLicenseAsync(context, publicKey => context.Client.RegisterInstanceAsync(new InstanceRegistration
                    {
                        InstanceId = args.Require("id"),
                        Product = args.Get("product", CogInstance.IcomProduct),
                        Name = args.Get("name", String.Empty),
                        Licensee = args.Get("licensee", String.Empty),
                        LicensePublicKey = publicKey,
                        ExpiresUtc = CliArguments.ParseExpiry(args.Get("expires"), DateTimeOffset.UtcNow)
                    }, cancellationToken)).ConfigureAwait(false);
                    return;

                case "rekey":
                    await WithLicenseAsync(context, publicKey => context.Client.UpdateInstanceAsync(
                        new InstanceUpdate { InstanceId = args.Require("id"), LicensePublicKey = publicKey }, cancellationToken)).ConfigureAwait(false);
                    return;

                case "renew":
                    {
                        Boolean never = args.Require("expires").Equals("never", StringComparison.OrdinalIgnoreCase);
                        await Submit(context, context.Client.UpdateInstanceAsync(new InstanceUpdate
                        {
                            InstanceId = args.Require("id"),
                            ExpiresUtc = never ? null : CliArguments.ParseExpiry(args.Get("expires"), DateTimeOffset.UtcNow),
                            NeverExpires = never ? true : null
                        }, cancellationToken)).ConfigureAwait(false);
                        return;
                    }

                case "suspend":
                case "resume":
                    await Submit(context, context.Client.UpdateInstanceAsync(new InstanceUpdate
                    {
                        InstanceId = args.Require("id"),
                        Status = action == "suspend" ? CogInstanceStatuses.Suspended : CogInstanceStatuses.Active,
                        Reason = args.Get("reason", String.Empty)
                    }, cancellationToken)).ConfigureAwait(false);
                    return;

                case "revoke":
                    await Submit(context, context.Client.RevokeInstanceAsync(args.Require("id"), args.Get("reason", String.Empty), cancellationToken)).ConfigureAwait(false);
                    return;

                case "show":
                    {
                        String id = args.Word(2) ?? args.Require("id");
                        context.PrintJson(await context.Client.GetInstanceAsync(id, cancellationToken).ConfigureAwait(false) ?? throw new InvalidOperationException("No such instance: " + id));
                        return;
                    }

                default:
                    throw new CliUsageException("use instance register | rekey | renew | suspend | resume | revoke | show.");
            }
        }

        /// <summary>instances.</summary>
        private static async Task InstancesAsync(CogCommandContext context, CancellationToken cancellationToken)
        {
            List<CogInstance> instances = await context.Client.GetInstancesAsync(context.Args.Get("product"), context.Args.Get("status"), (Int32)context.Args.GetInt("limit", 200), cancellationToken).ConfigureAwait(false);
            if (context.Json)
            {
                context.PrintJson(instances);
                return;
            }
            foreach (CogInstance instance in instances)
            {
                context.Line($"{instance.InstanceId}  {instance.Product}  {instance.Name}  {instance.Status}{Until(instance.ExpiresUtc)}");
            }
            context.Line(instances.Count + " instance(s)");
        }

        /// <summary>
        /// Sends a transaction that needs a license's public key: the one given with --publickey, or that of a new license
        /// key written to --license-file. The file is written before the transaction, so a registered key is never lost, and
        /// removed again when COG refuses the transaction.
        /// </summary>
        private static async Task WithLicenseAsync(CogCommandContext context, Func<String, Task<CogSubmitResult>> send)
        {
            CliArguments args = context.Args;
            context.RequireKey();
            if (args.Get("publickey") is String publicKey)
            {
                context.PrintSubmit(await send(publicKey).ConfigureAwait(false));
                return;
            }
            String file = args.Require("license-file");
            using CogLicenseKey license = NewLicense(context, args.Require("id"), file);
            try
            {
                context.PrintSubmit(await send(license.PublicKey).ConfigureAwait(false));
            }
            catch (CogApiException exception) when (exception.StatusCode == System.Net.HttpStatusCode.BadRequest)
            {
                File.Delete(file);
                context.Line("Removed " + Path.GetFullPath(file) + " again: its key was not registered.");
                throw;
            }
        }

        /// <summary>Makes a license key and writes it to a new file. The key itself is never printed.</summary>
        private static CogLicenseKey NewLicense(CogCommandContext context, String instanceId, String file)
        {
            if (!CogLicenseKey.IsValidInstanceId(instanceId))
            {
                throw new CliUsageException("--id takes lower-case letters, digits, . and - (up to 64).");
            }
            CogLicenseKey license = CogLicenseKey.Create(instanceId);
            license.Save(file);
            context.Line("License key of " + instanceId + " written to " + Path.GetFullPath(file));
            context.Line("Put it in the instance's key vault, then delete the file: whoever has it can use the license.");
            return license;
        }

        /// <summary>", until ..." or nothing.</summary>
        private static String Until(DateTimeOffset? expires)
        {
            return expires == null ? String.Empty : ", until " + expires.Value.ToString("u");
        }

        #endregion

        #region Using resources

        /// <summary>call: a signed request to a COG-protected API.</summary>
        private static async Task CallAsync(CogCommandContext context, CancellationToken cancellationToken)
        {
            CliArguments args = context.Args;
            context.RequireKey();
            using HttpResponseMessage response = await context.Client.CallResourceAsync(args.Require("resource"), new HttpMethod(args.Get("method", "GET").ToUpperInvariant()),
                args.Get("path", "/"), args.Get("body"), cancellationToken).ConfigureAwait(false);
            String body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            context.Line($"HTTP {(Int32)response.StatusCode} {response.ReasonPhrase}");
            context.Line(body);
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException("The resource answered " + (Int32)response.StatusCode + ".");
            }
        }

        #endregion

        #region Chain

        /// <summary>status.</summary>
        private static async Task StatusAsync(CogCommandContext context, CancellationToken cancellationToken)
        {
            CogChainStatus status = await context.Client.GetStatusAsync(cancellationToken).ConfigureAwait(false);
            if (context.Json)
            {
                context.PrintJson(status);
                return;
            }
            context.Line($"Chain {status.ChainId} at {context.Client.BaseUrl}");
            context.Line($"  Height {status.Height}, last block {status.LastBlockUtc:u}, hash {status.LastHash}");
            context.Line($"  {status.Accounts} accounts, {status.Resources} resources, {status.ActiveGrants} active grants, {status.ActiveLeases} active leases, {status.ActiveInstances} licensed instances");
            context.Line($"  {status.Transactions} transactions, {status.Pending} pending; registration {(status.OpenRegistration ? "open" : "closed")}");
            foreach (CogValidatorInfo validator in status.Validators)
            {
                context.Line($"  Validator {validator.Address} {validator.Name}{(validator.Address == status.NodeAddress ? " (this node)" : "")}");
            }
        }

        /// <summary>blocks.</summary>
        private static async Task BlocksAsync(CogCommandContext context, CancellationToken cancellationToken)
        {
            List<CogBlock> blocks = context.Args.Get("from") is String
                ? await context.Client.GetBlocksAsync(context.Args.GetInt("from", 0), (Int32)context.Args.GetInt("limit", 10), cancellationToken).ConfigureAwait(false)
                : await context.Client.GetLatestBlocksAsync((Int32)context.Args.GetInt("limit", 10), cancellationToken).ConfigureAwait(false);
            if (context.Json)
            {
                context.PrintJson(blocks);
                return;
            }
            foreach (CogBlock block in blocks)
            {
                context.Line($"#{block.Index,-7} {block.Timestamp:u}  {block.Transactions.Count,4} tx  {block.Hash.Substring(0, 16)}…  {(block.Index == 0 ? "genesis" : block.Validator)}");
            }
        }

        /// <summary>block.</summary>
        private static async Task BlockAsync(CogCommandContext context, CancellationToken cancellationToken)
        {
            String id = context.Args.Word(1) ?? throw new CliUsageException("give a block index or hash.");
            CogBlock block = await context.Client.GetBlockAsync(id, cancellationToken).ConfigureAwait(false) ?? throw new InvalidOperationException("No such block: " + id);
            context.PrintJson(block);
        }

        /// <summary>tx.</summary>
        private static async Task TransactionAsync(CogCommandContext context, CancellationToken cancellationToken)
        {
            String id = context.Args.Word(1) ?? throw new CliUsageException("give a transaction id.");
            CogTransactionInfo info = await context.Client.GetTransactionAsync(id, cancellationToken).ConfigureAwait(false) ?? throw new InvalidOperationException("No such transaction: " + id);
            context.PrintJson(info);
        }

        /// <summary>verify: downloads the chain and checks it here.</summary>
        private static async Task VerifyAsync(CogCommandContext context, CancellationToken cancellationToken)
        {
            CogChainStatus status = await context.Client.GetStatusAsync(cancellationToken).ConfigureAwait(false);
            List<CogBlock> blocks = new List<CogBlock>();
            while (blocks.Count <= status.Height)
            {
                List<CogBlock> page = await context.Client.GetBlocksAsync(blocks.Count, 500, cancellationToken).ConfigureAwait(false);
                if (page.Count == 0)
                {
                    break;
                }
                blocks.AddRange(page);
            }
            CogChainVerification verification = CogLedger.VerifyBlocks(blocks);
            if (context.Json)
            {
                context.PrintJson(verification);
            }
            else if (verification.Valid)
            {
                context.Line($"VALID: {verification.Blocks} blocks and {verification.Transactions} transactions checked here; last hash {verification.LastHash}");
            }
            if (!verification.Valid)
            {
                throw new InvalidDataException($"INVALID at block {verification.FailedBlock}: {verification.Error}");
            }
        }

        /// <summary>validator add | remove.</summary>
        private static Task ValidatorAsync(CogCommandContext context, CancellationToken cancellationToken)
        {
            CliArguments args = context.Args;
            return (args.Word(1) ?? String.Empty).ToLowerInvariant() switch
            {
                "add" => Submit(context, context.Client.SendAsync((builder, nonce) => builder.AddValidator(nonce, new ValidatorChange
                {
                    Address = args.Require("address"),
                    PublicKey = args.Require("publickey"),
                    Name = args.Get("name", String.Empty),
                    Url = args.Get("url", String.Empty)
                }), cancellationToken)),
                "remove" => Submit(context, context.Client.SendAsync((builder, nonce) => builder.RemoveValidator(nonce, args.Require("address")), cancellationToken)),
                _ => throw new CliUsageException("use validator add | remove.")
            };
        }

        #endregion

        #region Output helpers

        /// <summary>Prints a result as JSON.</summary>
        private static async Task Print<T>(CogCommandContext context, Task<T> task)
        {
            context.PrintJson(await task.ConfigureAwait(false));
        }

        /// <summary>Prints a submitted transaction's result.</summary>
        private static async Task Submit(CogCommandContext context, Task<CogSubmitResult> task)
        {
            context.PrintSubmit(await task.ConfigureAwait(false));
        }

        /// <summary>Text cut to a width.</summary>
        private static String Cut(String text, Int32 width)
        {
            return text.Length <= width ? text : text.Substring(0, width - 1) + "…";
        }

        #endregion
    }
}
