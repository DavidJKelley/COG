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

namespace CogTests
{
    /// <summary>
    /// The cog command line (CogCli) against an in-process node: keygen, register, recording a resource, grant, access,
    /// lease, usage, status, blocks and verify, JSON output, and usage errors (exit code 2) and failures (exit code 1).
    /// </summary>
    public sealed class CogCliTests : TestBase
    {
        /// <summary>Runs the CLI checks.</summary>
        protected override void Execute()
        {
            using CogTestNode node = CogTestNode.Start();
            String folder = Path.Combine(Path.GetTempPath(), "cog-cli-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                String owner = Path.Combine(folder, "owner.cogkey");
                String user = Path.Combine(folder, "user.cogkey");
                (Int32 code, String output, String error) = Run("help");
                Check(code == 0 && output.Contains("cog: the COG command line"), "help prints the commands");

                (code, output, _) = Run("keygen", owner, "--name", "owner");
                Check(code == 0 && File.Exists(owner) && output.Contains("cog"), "keygen writes a key file and prints its address");
                Run("keygen", user, "--name", "user");
                (code, _, error) = Run("keygen", owner);
                Check(code != 0 && error.Contains("exists"), "keygen will not overwrite a key without --force");
                String userAddress = Run("whoami", "--key", user, "--url", node.Url).Output.Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries).First(word => word.StartsWith("cog") && word.Length == 43);

                Check(Run("register", "--name", "owner", "--kind", "server", "--key", owner, "--url", node.Url).Code == 0, "register the owner");
                Check(Run("register", "--name", "user", "--key", user, "--url", node.Url).Code == 0, "register the user");
                String validatorFile = Path.Combine(folder, "validator.cogkey");
                node.Validator.Save(validatorFile);
                using (CogSdk.Crypto.CogKeyPair third = CogSdk.Crypto.CogKeyPair.Create())
                {
                    (code, _, error) = Run("register", "--publickey", third.PublicKey, "--name", "third", "--key", user, "--url", node.Url);
                    Check(code == 1 && error.Contains("Only validators and admins"), "register --publickey: a plain account may not register other keys");
                    (code, output, _) = Run("register", "--publickey", third.PublicKey, "--name", "third", "--kind", "server", "--key", validatorFile, "--url", node.Url);
                    Check(code == 0 && output.Contains("confirmed"), "...a validator may");
                }
                (code, output, _) = Run("resource", "register", "--id", "server:cli-01", "--capacity", "cores=4,memoryGb=16", "--tag", "cli", "--key", owner, "--url", node.Url);
                Check(code == 0 && output.Contains("confirmed"), "resource register records a server (confirmed)");
                (code, output, _) = Run("resources", "--tag", "cli", "--url", node.Url);
                Check(code == 0 && output.Contains("server:cli-01"), "resources lists it");

                (code, output, _) = Run("access", "--resource", "server:cli-01", "--key", user, "--url", node.Url);
                Check(code == 0 && output.Contains("DENIED"), "access: denied without a grant");
                (code, output, _) = Run("grant", "--resource", "server:cli-01", "--to", userAddress, "--permissions", "lease", "--quota", "cores=2", "--expires", "7d", "--key", owner, "--url", node.Url);
                Check(code == 0 && output.Contains("grant-"), "grant prints the grant id");
                (code, output, _) = Run("access", "--resource", "server:cli-01", "--permission", "lease", "--key", user, "--url", node.Url);
                Check(code == 0 && output.Contains("ALLOWED"), "access: allowed through the grant");
                (code, output, _) = Run("lease", "--resource", "server:cli-01", "--amount", "cores=2", "--seconds", "600", "--key", user, "--url", node.Url);
                Check(code == 0 && output.Contains("lease-"), "lease prints the lease id");
                (code, _, error) = Run("lease", "--resource", "server:cli-01", "--amount", "cores=1", "--key", user, "--url", node.Url);
                Check(code == 1 && error.Contains("quota"), "A lease over the quota fails with exit code 1 and the reason");
                (code, output, _) = Run("leases", "--address", userAddress, "--key", user, "--url", node.Url, "--json");
                Check(code == 0 && output.TrimStart().StartsWith("[") && output.Contains("\"resourceId\": \"server:cli-01\""), "--json prints JSON");

                (code, output, _) = Run("status", "--url", node.Url);
                Check(code == 0 && output.Contains("cog-test"), "status shows the chain");
                (code, output, _) = Run("verify", "--url", node.Url);
                Check(code == 0 && output.Contains("VALID"), "verify downloads and checks the chain");
                (code, output, _) = Run("blocks", "--url", node.Url);
                Check(code == 0 && output.Contains("#1"), "blocks lists blocks");

                (code, _, error) = Run("grant", "--resource", "server:cli-01", "--url", node.Url);
                Check(code == 2 && error.Contains("cog help"), "A missing option is a usage error (exit code 2)");
                (code, _, error) = Run("register", "--name", "x", "--url", node.Url);
                Check(code == 2 && error.Contains("--key"), "Signing without --key is a usage error");
                (code, _, error) = Run("nosuchcommand");
                Check(code == 2, "An unknown command is a usage error");
                (code, _, error) = Run("status", "--url", $"http://127.0.0.1:{CogTestNode.FreePort()}/");
                Check(code == 1 && error.Contains("failed"), "A node that cannot be reached: exit code 1");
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
