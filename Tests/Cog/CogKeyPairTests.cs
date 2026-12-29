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
using CogSdk.Crypto;

namespace CogTests
{
    /// <summary>
    /// CogSdk keys: addresses made from public keys, signing and verifying, key files with and without a password, and
    /// hashes and Merkle roots.
    /// </summary>
    public sealed class CogKeyPairTests : TestBase
    {
        /// <summary>Runs the CogKeyPair checks.</summary>
        protected override void Execute()
        {
            using CogKeyPair key = CogKeyPair.Create("alice");
            Check(key.HasPrivateKey && key.Name == "alice", "A new key has a private key and a name");
            CheckEqual(CogAddress.Length, key.Address.Length, "The address has the COG length");
            Check(key.Address.StartsWith(CogAddress.Prefix) && CogAddress.IsValid(key.Address), "The address starts with cog and is valid");
            CheckEqual(key.Address, CogAddress.FromPublicKey(key.PublicKey), "The address is made from the public key");
            Check(CogAddress.Matches(key.Address, key.PublicKey), "Matches: the key belongs to the address");
            Check(!CogAddress.IsValid("cog123") && !CogAddress.IsValid("xyz" + key.Address[3..]) && !CogAddress.IsValid(key.Address.ToUpperInvariant()), "Short, wrong-prefix and upper-case addresses are not valid");

            String signature = key.Sign("hello");
            Check(key.Verify(System.Text.Encoding.UTF8.GetBytes("hello"), signature), "The key verifies its signature");
            Check(CogKeyPair.Verify(key.PublicKey, "hello", signature), "Anyone verifies it with the public key");
            Check(!CogKeyPair.Verify(key.PublicKey, "hello!", signature), "A changed text fails");
            using CogKeyPair other = CogKeyPair.Create();
            Check(!CogKeyPair.Verify(other.PublicKey, "hello", signature), "Another key's public key fails");
            Check(!CogKeyPair.Verify(key.PublicKey, "hello", "not-base64"), "A broken signature fails (no exception)");

            using CogKeyPair copy = CogKeyPair.FromPrivateKey(key.ExportPrivateKey(), "copy");
            CheckEqual(key.Address, copy.Address, "A key made from the exported private key has the same address");
            using CogKeyPair verifyOnly = CogKeyPair.FromPublicKey(key.PublicKey);
            Check(!verifyOnly.HasPrivateKey && verifyOnly.Verify(System.Text.Encoding.UTF8.GetBytes("hello"), signature), "A public-key-only key verifies");
            CheckThrows<InvalidOperationException>(() => verifyOnly.Sign("x"), "...but cannot sign");

            String folder = Path.Combine(Path.GetTempPath(), "cog-key-tests-" + Guid.NewGuid().ToString("N"));
            try
            {
                String plain = Path.Combine(folder, "plain.cogkey");
                key.Save(plain);
                using (CogKeyPair loaded = CogKeyPair.Load(plain))
                {
                    CheckEqual(key.Address, loaded.Address, "Saved and loaded: same address");
                    CheckEqual("alice", loaded.Name, "...and name");
                }
                CheckThrows<IOException>(() => key.Save(plain), "Saving over a key file needs overwrite");

                String locked = Path.Combine(folder, "locked.cogkey");
                key.Save(locked, password: "s3cret");
                CogKeyFile file = CogKeyPair.ReadKeyFile(locked);
                Check(file.EncryptedPrivateKey.Length > 0 && String.IsNullOrEmpty(file.PrivateKey), "With a password the private key is stored encrypted only");
                Check(!File.ReadAllText(locked).Contains(key.ExportPrivateKey()), "The plain private key is not in the file");
                CheckThrows<CryptographicException>(() => CogKeyPair.Load(locked), "A protected file needs its password");
                CheckThrows<CryptographicException>(() => CogKeyPair.Load(locked, "wrong"), "A wrong password is refused");
                using (CogKeyPair unlocked = CogKeyPair.Load(locked, "s3cret"))
                {
                    CheckEqual(key.Address, unlocked.Address, "The right password opens it");
                    Check(unlocked.HasPrivateKey, "...with its private key");
                }

                String created = Path.Combine(folder, "auto.cogkey");
                using CogKeyPair first = CogKeyPair.LoadOrCreate(created, "node");
                using CogKeyPair second = CogKeyPair.LoadOrCreate(created, "node");
                CheckEqual(first.Address, second.Address, "LoadOrCreate creates once, then loads the same key");
                CheckThrows<FileNotFoundException>(() => CogKeyPair.Load(Path.Combine(folder, "missing.cogkey")), "A missing key file is reported");
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }

            CheckEqual("2cf24dba5fb0a30e26e83b2ac5b9e29e1b161e5c1fa7425e73043362938b9824", CogHash.Sha256Hex("hello"), "SHA-256 hex");
            String a = CogHash.Sha256Hex("a"), b = CogHash.Sha256Hex("b"), c = CogHash.Sha256Hex("c");
            CheckEqual(CogHash.Combine(a, b), CogHash.MerkleRoot(new[] { a, b }), "Merkle root of two is their combination");
            CheckEqual(CogHash.Combine(CogHash.Combine(a, b), CogHash.Combine(c, c)), CogHash.MerkleRoot(new[] { a, b, c }), "An odd last hash is paired with itself");
            Check(CogHash.MerkleRoot(new[] { a, b }) != CogHash.MerkleRoot(new[] { b, a }), "Order matters");
        }
    }
}
