// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using CogCli;
using CogSdk.Client;
using CogSdk.Crypto;
using CogSdk.Models;
using CogSdk.Payloads;

namespace CogTests
{
    /// <summary>
    /// Licensed instances on COG: the license key's text form, the rules (validators and admins only, one key per instance,
    /// suspend, resume, renew, re-key, revoke, expiry, product), the node's API (a check signed with the license key) and the
    /// cog license and instance commands. The key itself must never reach the chain or the output.
    /// </summary>
    public sealed class CogLicenseTests : TestBase
    {
        /// <summary>Runs the license checks.</summary>
        protected override void Execute()
        {
            KeyText();
            Rules();
            Api();
            CommandLine();
        }

        /// <summary>The text form of a license key.</summary>
        private void KeyText()
        {
            using CogLicenseKey license = CogLicenseKey.Create("icom-01.test");
            String text = license.Export();
            Check(text.StartsWith("cogl1.icom-01.test."), "A license key names its instance (dots allowed)");
            using CogLicenseKey read = CogLicenseKey.Parse("  " + text + "\r\n");
            Check(read.InstanceId == "icom-01.test" && read.PublicKey == license.PublicKey && read.Key.HasPrivateKey, "It reads back, with stray white space around it");
            Check(!license.ToString().Contains(text.Substring(text.LastIndexOf('.') + 1)), "ToString leaves the secret out");
            foreach (String bad in new[] { "", "abc", "cogl1.icom-01", "cogl2.icom-01.AAAA", "cogl1.Bad Id.AAAA", text.Substring(0, text.Length - 20), text + "!" })
            {
                CheckThrows<FormatException>(() => CogLicenseKey.Parse(bad), "Refused: a license key of " + bad.Length + " characters that is not one");
            }
            CheckThrows<ArgumentException>(() => CogLicenseKey.Create("ICOM 01"), "An instance id is lower case without spaces");
        }

        /// <summary>The chain's rules.</summary>
        private void Rules()
        {
            using CogTestChain chain = new CogTestChain();
            using CogKeyPair alice = chain.Account("alice");
            using CogLicenseKey first = CogLicenseKey.Create("icom-01");
            using CogLicenseKey second = CogLicenseKey.Create("icom-02");
            CogKeyPair admin = chain.Validator;
            DateTimeOffset end = chain.Now.AddDays(30);

            InstanceRegistration registration = new InstanceRegistration { InstanceId = "icom-01", Name = "Test ICOM", LicensePublicKey = first.PublicKey, ExpiresUtc = end };
            Check(chain.Send(alice, (b, n) => b.RegisterInstance(n, registration)).Contains("Only validators and admins"), "A plain account cannot register an instance");
            CheckEqual("unknown-license", chain.Ledger.CheckLicense(first.Address, "icom").Reason, "An unregistered license key is unknown");
            CheckEqual("", chain.Send(admin, (b, n) => b.RegisterInstance(n, registration)), "A validator registers it");
            CogLicenseDecision good = chain.Ledger.CheckLicense(first.Address, "icom");
            Check(good.Valid && good.Reason == "valid" && good.InstanceId == "icom-01" && good.ExpiresUtc == end && good.ChainId == "cog-test" && good.Height == chain.Ledger.Height, "Its license is valid");
            CheckEqual("wrong-product", chain.Ledger.CheckLicense(first.Address, "other").Reason, "...but not for another product");
            CheckEqual(1, chain.Ledger.GetStatus().ActiveInstances, "The status counts it");

            Check(chain.Send(admin, (b, n) => b.RegisterInstance(n, new InstanceRegistration { InstanceId = "icom-01", LicensePublicKey = second.PublicKey })).Contains("already registered"), "An id is used once");
            Check(chain.Send(admin, (b, n) => b.RegisterInstance(n, new InstanceRegistration { InstanceId = "icom-02", LicensePublicKey = first.PublicKey })).Contains("already belongs"), "A license key is used once");
            Check(chain.Send(admin, (b, n) => b.RegisterInstance(n, new InstanceRegistration { InstanceId = "icom-02", LicensePublicKey = alice.PublicKey })).Contains("account's key"), "An account's key is no license key");
            Check(chain.Send(admin, (b, n) => b.RegisterInstance(n, new InstanceRegistration { InstanceId = "icom-02", LicensePublicKey = "nonsense" })).Contains("not a COG public key"), "Nonsense is no license key");
            Check(chain.Send(admin, (b, n) => b.RegisterInstance(n, new InstanceRegistration { InstanceId = "Icom 2", LicensePublicKey = second.PublicKey })).Contains("Invalid instance id"), "Bad ids are refused");
            Check(chain.Send(admin, (b, n) => b.RegisterInstance(n, new InstanceRegistration { InstanceId = "icom-02", LicensePublicKey = second.PublicKey, ExpiresUtc = chain.Now })).Contains("already have expired"), "So is a license that has ended");

            Check(chain.Send(alice, (b, n) => b.UpdateInstance(n, new InstanceUpdate { InstanceId = "icom-01", Status = "suspended" })).Contains("Only validators and admins"), "A plain account cannot change it");
            CheckEqual("", chain.Send(admin, (b, n) => b.UpdateInstance(n, new InstanceUpdate { InstanceId = "icom-01", Status = "suspended", Reason = "unpaid" })), "Suspend");
            CheckEqual("suspended", chain.Ledger.CheckLicense(first.Address, "icom").Reason, "A suspended license is not valid");
            CheckEqual("unpaid", chain.Ledger.GetInstance("icom-01")?.StatusReason, "...and the chain says why");
            chain.Send(admin, (b, n) => b.UpdateInstance(n, new InstanceUpdate { InstanceId = "icom-01", Status = "active" }));
            Check(chain.Ledger.CheckLicense(first.Address, "icom").Valid, "Resumed, it is valid again");
            Check(chain.Send(admin, (b, n) => b.UpdateInstance(n, new InstanceUpdate { InstanceId = "icom-01", Status = "revoked" })).Contains("instance.revoke"), "Revoking has its own transaction");

            CheckEqual("", chain.Send(admin, (b, n) => b.UpdateInstance(n, new InstanceUpdate { InstanceId = "icom-01", LicensePublicKey = second.PublicKey })), "Re-key");
            Check(!chain.Ledger.CheckLicense(first.Address, "icom").Valid && chain.Ledger.CheckLicense(second.Address, "icom").Valid, "The new license key works and the old one does not");

            chain.Now = end;
            CheckEqual("expired", chain.Ledger.CheckLicense(second.Address, "icom").Reason, "It expires by itself");
            CheckEqual(0, chain.Ledger.GetStatus().ActiveInstances, "...and no longer counts");
            CheckEqual("", chain.Send(admin, (b, n) => b.UpdateInstance(n, new InstanceUpdate { InstanceId = "icom-01", NeverExpires = true })), "Renewed without an end");
            Check(chain.Ledger.CheckLicense(second.Address, "icom") is { Valid: true, ExpiresUtc: null }, "...it is valid again");

            CheckEqual("", chain.Send(admin, (b, n) => b.RevokeInstance(n, "icom-01", "closed")), "Revoke");
            CheckEqual("revoked", chain.Ledger.CheckLicense(second.Address, "icom").Reason, "A revoked license is not valid");
            Check(chain.Send(admin, (b, n) => b.UpdateInstance(n, new InstanceUpdate { InstanceId = "icom-01", Status = "active" })).Contains("is revoked"), "...and stays revoked");

            CogChain.CogLedger reopened = new CogChain.CogLedger(chain.Store, chain.Options, clock: () => chain.Now);
            reopened.InitializeAsync().GetAwaiter().GetResult();
            CheckEqual("revoked", reopened.CheckLicense(second.Address, "icom").Reason, "Replaying the stored chain gives the same answer");
            Check(chain.Ledger.Verify().Valid, "The chain verifies");
        }

        /// <summary>The node's API and CogClient.</summary>
        private void Api()
        {
            using CogTestNode node = CogTestNode.Start();
            using CogLicenseKey license = CogLicenseKey.Create("icom-api");
            using CogClient admin = node.Client(node.Validator);
            admin.RegisterInstanceAsync(new InstanceRegistration { InstanceId = "icom-api", Name = "Api test", LicensePublicKey = license.PublicKey }).GetAwaiter().GetResult();

            using CogClient instance = node.Client(license.Key);
            CogLicenseDecision decision = instance.CheckLicenseAsync().GetAwaiter().GetResult();
            Check(decision.Valid && decision.InstanceId == "icom-api", "GET /api/cog/license: valid for the signer");
            using CogKeyPair other = CogKeyPair.Create();
            using CogClient stranger = node.Client(other);
            CheckEqual("unknown-license", stranger.CheckLicenseAsync().GetAwaiter().GetResult().Reason, "...unknown for another key");

            using HttpClient plain = new HttpClient { BaseAddress = new Uri(node.Url) };
            CheckEqual(System.Net.HttpStatusCode.Unauthorized, plain.GetAsync("api/cog/license?product=icom").GetAwaiter().GetResult().StatusCode, "...401 without a signature");
            String secret = license.Export().Substring(license.Export().LastIndexOf('.') + 1);
            String chain = plain.GetStringAsync("api/cog/blocks").GetAwaiter().GetResult();
            Check(chain.Contains("icom-api") && !chain.Contains(secret) && !chain.Contains(license.Key.ExportPrivateKey()), "The chain holds the instance but not the license key");

            CheckEqual(1, admin.GetInstancesAsync("icom", "active").GetAwaiter().GetResult().Count, "GET /api/cog/instances lists it");
            CheckEqual(0, admin.GetInstancesAsync("icom", "revoked").GetAwaiter().GetResult().Count, "...by status");
            CheckEqual("Api test", admin.GetInstanceAsync("icom-api").GetAwaiter().GetResult()?.Name, "GET /api/cog/instances/{id}");
            Check(admin.GetInstanceAsync("nope").GetAwaiter().GetResult() == null, "...null when unknown");
        }

        /// <summary>cog license and cog instance.</summary>
        private void CommandLine()
        {
            using CogTestNode node = CogTestNode.Start();
            String folder = Path.Combine(Path.GetTempPath(), "cog-license-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                String admin = Path.Combine(folder, "admin.cogkey");
                String user = Path.Combine(folder, "user.cogkey");
                String file = Path.Combine(folder, "icom-01.license");
                String refused = Path.Combine(folder, "refused.license");
                node.Validator.Save(admin);
                using (CogKeyPair key = node.NewAccount("user"))
                {
                    key.Save(user);
                }

                (Int32 code, String output, String error) = Run("instance", "register", "--id", "icom-01", "--license-file", refused, "--key", user, "--url", node.Url);
                Check(code == 1 && error.Contains("Only validators and admins") && !File.Exists(refused), "instance register: refused for a plain account, and no license file is left");
                (code, output, _) = Run("instance", "register", "--id", "icom-01", "--name", "First", "--expires", "365d", "--license-file", file, "--key", admin, "--url", node.Url);
                String secret = File.ReadAllText(file);
                Check(code == 0 && output.Contains("confirmed") && secret.StartsWith("cogl1.icom-01."), "instance register writes the license key to a file");
                Check(!output.Contains(secret), "...and never prints it");
                (code, output, _) = Run("license", "check", "--license-file", file, "--url", node.Url);
                Check(code == 0 && output.StartsWith("VALID") && output.Contains("until"), "license check: valid");
                (code, _, error) = Run("instance", "rekey", "--id", "icom-01", "--license-file", file, "--key", admin, "--url", node.Url);
                Check(code == 1 && File.ReadAllText(file) == secret, "A license file is never overwritten");

                Check(Run("instance", "suspend", "--id", "icom-01", "--reason", "test", "--key", admin, "--url", node.Url).Code == 0, "instance suspend");
                Check(Run("license", "check", "--license-file", file, "--url", node.Url).Output.Contains("NOT VALID"), "license check: not valid");
                Run("instance", "resume", "--id", "icom-01", "--key", admin, "--url", node.Url);

                // The instance's own administrator makes the key; only the public half travels.
                String own = Path.Combine(folder, "icom-02.license");
                (code, output, _) = Run("license", "new", "--id", "icom-02", "--license-file", own);
                String publicKey = output.Split('\n').First(line => line.StartsWith("Public key: ")).Substring(12).Trim();
                Check(code == 0 && Run("instance", "register", "--id", "icom-02", "--publickey", publicKey, "--key", admin, "--url", node.Url).Code == 0, "license new, then instance register --publickey");
                Check(Run("license", "check", "--license-file", own, "--url", node.Url).Output.StartsWith("VALID"), "...valid");
                Check(Run("instance", "renew", "--id", "icom-02", "--expires", "never", "--key", admin, "--url", node.Url).Code == 0, "instance renew --expires never");
                Check(Run("instance", "revoke", "--id", "icom-02", "--key", admin, "--url", node.Url).Code == 0, "instance revoke");
                (code, output, _) = Run("instances", "--url", node.Url);
                Check(code == 0 && output.Contains("icom-01") && output.Contains("revoked") && output.Contains("2 instance(s)"), "instances lists both");
                Check(Run("instance", "show", "icom-01", "--url", node.Url).Output.Contains("\"name\": \"First\""), "instance show");
                CheckEqual(2, Run("instance", "register", "--id", "icom-03", "--key", admin, "--url", node.Url).Code, "Without --license-file or --publickey: a usage error");
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        /// <summary>Runs cog with the arguments; returns the exit code, output and error text.</summary>
        private static (Int32 Code, String Output, String Error) Run(params String[] args)
        {
            StringWriter output = new StringWriter();
            StringWriter error = new StringWriter();
            Int32 code = CogCommandLine.RunAsync(args, output, error).GetAwaiter().GetResult();
            return (code, output.ToString(), error.ToString());
        }
    }
}
