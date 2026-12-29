// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using System.Security.Cryptography;
using CogExplorerCore;
using CogSdk.Crypto;

namespace CogTests
{
    /// <summary>
    /// CogExplorer's wallet: keys in a folder (.cogkey files), new keys with and without a password, importing key files
    /// and private keys, opening with the password, exporting, refusing a key twice, and skipping files that are not keys.
    /// </summary>
    public sealed class CogWalletTests : TestBase
    {
        /// <summary>Runs the wallet checks.</summary>
        protected override void Execute()
        {
            String folder = Path.Combine(Path.GetTempPath(), "cog-wallet-tests-" + Guid.NewGuid().ToString("N"));
            try
            {
                CogWallet wallet = new CogWallet(Path.Combine(folder, "wallet"));
                CheckEqual(0, wallet.List().Count, "A wallet folder that does not exist yet is empty");

                WalletEntry plain = wallet.Create("Alice Laptop");
                WalletEntry locked = wallet.Create("Build Server", "pa55word");
                CheckEqual(2, wallet.List().Count, "Two keys created");
                Check(!plain.Protected && locked.Protected, "The key with a password is marked protected");
                Check(File.Exists(plain.Path) && plain.Path.EndsWith(CogWallet.Extension), "Keys are .cogkey files in the folder");
                Check(CogAddress.IsValid(plain.Address), "Each key has its address");
                CheckEqual("Alice Laptop", wallet.List().Single(entry => entry.Address == plain.Address).Name, "Listed by name");

                using (CogKeyPair opened = wallet.Open(plain))
                {
                    CheckEqual(plain.Address, opened.Address, "A plain key opens without a password");
                }
                CheckThrows<CryptographicException>(() => wallet.Open(locked), "A protected key needs its password");
                CheckThrows<CryptographicException>(() => wallet.Open(locked, "nope"), "...the right one");
                using (CogKeyPair opened = wallet.Open(locked, "pa55word"))
                {
                    Check(opened.HasPrivateKey && opened.Address == locked.Address, "The password opens it");
                }

                String outside = Path.Combine(folder, "from-cli.cogkey");
                using (CogKeyPair cliKey = CogKeyPair.Create("cli key"))
                {
                    cliKey.Save(outside);
                    WalletEntry imported = wallet.ImportFile(outside);
                    CheckEqual(cliKey.Address, imported.Address, "A key file made elsewhere is imported");
                    CheckEqual("cli key", imported.Name, "...with its name");
                    CheckThrows<InvalidOperationException>(() => wallet.ImportFile(outside), "The same key is not imported twice");

                    using CogKeyPair raw = CogKeyPair.Create();
                    WalletEntry fromPrivate = wallet.ImportPrivateKey("raw", raw.ExportPrivateKey(), "secret");
                    Check(fromPrivate.Protected && fromPrivate.Address == raw.Address, "A private key is imported (and protected)");
                }

                String exported = Path.Combine(folder, "backup.cogkey");
                wallet.Export(locked, exported);
                using (CogKeyPair restored = CogKeyPair.Load(exported, "pa55word"))
                {
                    CheckEqual(locked.Address, restored.Address, "An exported key is the same key, still protected");
                }

                File.WriteAllText(Path.Combine(wallet.Folder, "notes" + CogWallet.Extension), "not a key");
                CheckEqual(4, wallet.List().Count, "Files that are not keys are skipped");
                WalletEntry sameName = wallet.Create("Alice Laptop");
                Check(sameName.Path != plain.Path, "Another key with the same name gets its own file");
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
