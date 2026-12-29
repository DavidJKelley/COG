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
using CogSdk.Models;

namespace CogTests
{
    /// <summary>
    /// CogExplorer's wallet actions against an in-process COG node: what people type is read (amounts, durations, lists,
    /// pairs), actions need an open key and their required fields, and each action (register, record a resource, grant,
    /// lease, usage, heartbeat, release, revoke, retire) signs, sends and waits for its block, saying what to open next;
    /// COG's refusals come back as errors with the reason.
    /// </summary>
    public sealed class WalletActionsTests : TestBase
    {
        /// <summary>Runs the wallet action checks.</summary>
        protected override void Execute()
        {
            // Reading what people type.
            Dictionary<String, Double> amounts = InputParser.Amounts("cores=2, memoryGb = 4.5");
            Check(amounts["cores"] == 2 && amounts["memoryGb"] == 4.5, "Amounts: name=number, comma separated");
            CheckThrows<FormatException>(() => InputParser.Amounts("cores=lots"), "...a word is not an amount");
            CheckThrows<FormatException>(() => InputParser.Amounts("cores=-1"), "...nor a negative number");
            CheckEqual(TimeSpan.FromMinutes(30), InputParser.Duration("30m"), "Duration 30m");
            CheckEqual(TimeSpan.FromDays(14), InputParser.Duration("2w"), "Duration 2w");
            CheckEqual(TimeSpan.FromSeconds(90), InputParser.Duration("90"), "Duration 90 (seconds)");
            CheckEqual(null, InputParser.Duration(" "), "Empty duration: none");
            CheckThrows<FormatException>(() => InputParser.Duration("soon"), "...a word is refused");
            Check(InputParser.List("a, b;c\n").SequenceEqual(new[] { "a", "b", "c" }), "Lists split on , ; and new lines");
            CheckEqual("linux", InputParser.Pairs("os=linux\nrack = r7")["os"], "Pairs name=value per line");
            CheckThrows<FormatException>(() => InputParser.Pairs("novalue"), "...without = is refused");

            CheckEqual(10, WalletActions.All.Count, "Ten wallet actions");
            CheckThrows<KeyNotFoundException>(() => WalletActions.Find("mint"), "An unknown action is reported");
            WalletAction grantAction = WalletActions.Find("GRANT");
            Dictionary<String, String> defaults = grantAction.Defaults(new Dictionary<String, String> { ["resourceId"] = "server:z", ["unknown"] = "x" });
            Check(defaults["resourceId"] == "server:z" && defaults["permissions"] == "use" && !defaults.ContainsKey("unknown"), "Defaults: the field defaults, with the open item's id filled in");

            using CogTestNode node = CogTestNode.Start();
            String folder = Path.Combine(Path.GetTempPath(), "cog-actions-tests-" + Guid.NewGuid().ToString("N"));
            try
            {
                using CogExplorerSession session = new CogExplorerSession(new CogExplorerOptions { CogApiUrl = node.Url, WalletFolder = folder, ConfirmationTimeoutSeconds = 15 });
                CheckThrows<InvalidOperationException>(() => Run(session, "register", ("name", "me")), "Without an open key, actions are refused");

                WalletEntry mine = session.Wallet.Create("me");
                session.OpenWalletAsync(mine, null).GetAwaiter().GetResult();
                CheckEqual(null, session.Account, "A new key has no account yet");
                CheckThrows<InvalidOperationException>(() => Run(session, "register"), "A required field must be filled in");
                WalletActionResult registered = Run(session, "register", ("name", "me"), ("kind", "person"));
                Check(registered.Block != null && registered.OpenKind == "account" && session.Account?.Name == "me", "register: the key's account, confirmed in a block");
                CheckEqual("This key is already registered.", Run(session, "register", ("name", "me")).Message, "register again: already registered");

                using (CogSdk.Crypto.CogKeyPair colleague = CogSdk.Crypto.CogKeyPair.Create())
                {
                    CogApiException? notAllowed = null;
                    try
                    {
                        Run(session, "account", ("publicKey", colleague.PublicKey), ("name", "colleague"));
                    }
                    catch (CogApiException exception)
                    {
                        notAllowed = exception;
                    }
                    Check(notAllowed?.Message.Contains("Only validators and admins") == true, "account: a plain account may not register other keys");
                    WalletEntry validator = session.Wallet.ImportPrivateKey("validator", node.Validator.ExportPrivateKey());
                    session.OpenWalletAsync(validator, null).GetAwaiter().GetResult();
                    WalletActionResult other = Run(session, "account", ("publicKey", colleague.PublicKey.Insert(10, "\n")), ("name", "colleague"), ("kind", "person"));
                    Check(other.OpenKind == "account" && other.OpenId == colleague.Address && session.Client.GetAccountAsync(colleague.Address).GetAwaiter().GetResult()?.Kind == "person", "account: a validator registers another key (line breaks in the pasted key are ignored)");
                    session.OpenWalletAsync(mine, null).GetAwaiter().GetResult();
                }

                WalletActionResult recorded = Run(session, "resource", ("resourceId", "server:mine"), ("capacity", "cores=4"), ("tags", "lab, test"), ("attributes", "os=linux\nrack=r1"), ("endpoint", "http://mine:8080/"));
                Check(recorded.OpenKind == "resource" && recorded.OpenId == "server:mine", "resource: recorded, and the resource is opened next");
                CogResource? resource = session.Client.GetResourceAsync("server:mine").GetAwaiter().GetResult();
                Check(resource != null && resource.Capacity["cores"] == 4 && resource.Tags.SequenceEqual(new[] { "lab", "test" }) && resource.Attributes["rack"] == "r1", "...with capacity, tags and attributes as typed");

                WalletActionResult granted = Run(session, "grant", ("resourceId", "server:mine"), ("grantee", node.Validator.Address), ("permissions", "use, lease"), ("expires", "30d"), ("quota", "cores=1"));
                Check(granted.OpenKind == "grant" && granted.OpenId.StartsWith("grant-"), "grant: sent, and the grant is opened next");
                CogGrant? grant = session.Client.GetGrantAsync(granted.OpenId).GetAwaiter().GetResult();
                Check(grant != null && grant.Permissions.Count == 2 && grant.Quota["cores"] == 1 && grant.ExpiresUtc > DateTimeOffset.UtcNow.AddDays(29), "...with permissions, quota and expiry as typed");

                WalletActionResult leased = Run(session, "lease", ("resourceId", "server:mine"), ("amounts", "cores=3"), ("duration", "2h"), ("purpose", "tests"));
                CogLease? lease = session.Client.GetLeaseAsync(leased.OpenId).GetAwaiter().GetResult();
                Check(lease != null && lease.Amounts["cores"] == 3 && lease.ExpiresUtc > DateTimeOffset.UtcNow.AddMinutes(110), "lease: 3 cores for 2 hours");
                Run(session, "usage", ("resourceId", "server:mine"), ("usage", "coreHours=1.5"), ("leaseId", leased.OpenId));
                CheckEqual(1, session.Client.GetResourceUsageAsync("server:mine").GetAwaiter().GetResult().Count, "usage: recorded");
                Run(session, "heartbeat", ("resourceId", "server:mine"), ("status", "degraded"), ("usage", "cores=3"));
                CheckEqual("degraded", session.Client.GetResourceAsync("server:mine").GetAwaiter().GetResult()?.Status, "heartbeat: status and usage");
                Run(session, "release", ("leaseId", leased.OpenId));
                CheckEqual("released", session.Client.GetLeaseAsync(leased.OpenId).GetAwaiter().GetResult()?.Status, "release: the lease ends");

                CogApiException? refused = null;
                try
                {
                    Run(session, "lease", ("resourceId", "server:mine"), ("amounts", "cores=40"), ("duration", "1h"));
                }
                catch (CogApiException exception)
                {
                    refused = exception;
                }
                Check(refused != null && refused.Message.Contains("free"), "COG's refusal comes back with the reason (" + refused?.Message + ")");
                CheckThrows<FormatException>(() => Run(session, "lease", ("resourceId", "server:mine"), ("duration", "forever")), "A bad duration is refused before anything is sent");

                Run(session, "revoke", ("grantId", granted.OpenId), ("reason", "done"));
                Check(session.Client.GetGrantAsync(granted.OpenId).GetAwaiter().GetResult()?.Revoked == true, "revoke: the grant is revoked");
                WalletActionResult retired = Run(session, "retire", ("resourceId", "server:mine"));
                Check(retired.Message.StartsWith("Retired server:mine") && retired.TransactionId.Length == 64, "retire: says what it did, with the transaction id");
            }
            finally
            {
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, recursive: true);
                }
            }
        }

        /// <summary>Runs an action with the values (the rest at their defaults).</summary>
        private static WalletActionResult Run(CogExplorerSession session, String key, params (String Name, String Value)[] values)
        {
            WalletAction action = WalletActions.Find(key);
            Dictionary<String, String> form = action.Defaults();
            foreach ((String name, String value) in values)
            {
                form[name] = value;
            }
            return action.ExecuteAsync(session, form).GetAwaiter().GetResult();
        }
    }
}
