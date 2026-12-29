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

namespace CogExplorerCore
{
    /// <summary>
    /// The wallet: COG key files (*.cogkey) in a folder. Create new keys (optionally password-protected), import a key
    /// file or a private key, export a copy, and open a key to sign with. Keys never leave the folder except by Export.
    /// </summary>
    public sealed class CogWallet
    {
        /// <summary>The key file extension.</summary>
        public const String Extension = ".cogkey";

        /// <summary>Creates the wallet on a folder (created when missing).</summary>
        public CogWallet(String folder)
        {
            if (String.IsNullOrWhiteSpace(folder))
            {
                throw new ArgumentException("A wallet folder is required.", nameof(folder));
            }
            Folder = Path.GetFullPath(folder);
        }

        /// <summary>The folder.</summary>
        public String Folder { get; }

        /// <summary>The keys in the folder, by name. Files that are not key files are skipped.</summary>
        public List<WalletEntry> List()
        {
            List<WalletEntry> entries = new List<WalletEntry>();
            if (!Directory.Exists(Folder))
            {
                return entries;
            }
            foreach (String path in Directory.EnumerateFiles(Folder, "*" + Extension).OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    CogKeyFile file = CogKeyPair.ReadKeyFile(path);
                    String address = String.IsNullOrWhiteSpace(file.Address) ? CogAddress.FromPublicKey(file.PublicKey) : file.Address;
                    String name = String.IsNullOrWhiteSpace(file.Name) ? System.IO.Path.GetFileNameWithoutExtension(path) : file.Name;
                    entries.Add(new WalletEntry(name, address, path, !String.IsNullOrWhiteSpace(file.EncryptedPrivateKey)));
                }
                catch (Exception exception) when (exception is InvalidDataException || exception is System.Text.Json.JsonException || exception is FormatException || exception is IOException)
                {
                    // Not a key file.
                }
            }
            return entries;
        }

        /// <summary>Creates a new key named name (the file name is made from it), password-protected when a password is given.</summary>
        public WalletEntry Create(String name, String? password = null)
        {
            using CogKeyPair key = CogKeyPair.Create(Clean(name));
            return Save(key, password);
        }

        /// <summary>Imports a key file (copied into the wallet; protected with the password when given and the file is not already).</summary>
        public WalletEntry ImportFile(String path, String? filePassword = null, String? newPassword = null)
        {
            using CogKeyPair key = CogKeyPair.Load(path, filePassword);
            if (!key.HasPrivateKey)
            {
                throw new InvalidDataException("The file has no private key, so it cannot be a wallet key.");
            }
            CogKeyFile original = CogKeyPair.ReadKeyFile(path);
            using CogKeyPair named = CogKeyPair.FromPrivateKey(key.ExportPrivateKey(), String.IsNullOrWhiteSpace(original.Name) ? System.IO.Path.GetFileNameWithoutExtension(path) : original.Name);
            return Save(named, newPassword ?? filePassword);
        }

        /// <summary>Imports a base64 PKCS#8 private key under a name.</summary>
        public WalletEntry ImportPrivateKey(String name, String privateKeyBase64, String? password = null)
        {
            using CogKeyPair key = CogKeyPair.FromPrivateKey(privateKeyBase64, Clean(name));
            return Save(key, password);
        }

        /// <summary>Opens a key to sign with (the password for a protected one).</summary>
        public CogKeyPair Open(WalletEntry entry, String? password = null)
        {
            ArgumentNullException.ThrowIfNull(entry);
            return CogKeyPair.Load(entry.Path, password);
        }

        /// <summary>Copies a key file out of the wallet (as it is: still protected when it was).</summary>
        public void Export(WalletEntry entry, String destination, Boolean overwrite = false)
        {
            ArgumentNullException.ThrowIfNull(entry);
            File.Copy(entry.Path, destination, overwrite);
        }

        /// <summary>Writes a key into the folder under a free file name.</summary>
        private WalletEntry Save(CogKeyPair key, String? password)
        {
            if (List().Any(entry => entry.Address == key.Address))
            {
                throw new InvalidOperationException("The wallet already holds the key for " + key.Address + ".");
            }
            Directory.CreateDirectory(Folder);
            String baseName = FileName(key.Name.Length > 0 ? key.Name : key.Address);
            String path = System.IO.Path.Combine(Folder, baseName + Extension);
            for (Int32 number = 2; File.Exists(path); number++)
            {
                path = System.IO.Path.Combine(Folder, baseName + "-" + number + Extension);
            }
            key.Save(path, overwrite: false, password: String.IsNullOrEmpty(password) ? null : password);
            return new WalletEntry(key.Name.Length > 0 ? key.Name : baseName, key.Address, path, !String.IsNullOrEmpty(password));
        }

        /// <summary>A name with surrounding spaces removed (a default when empty).</summary>
        private static String Clean(String? name)
        {
            return String.IsNullOrWhiteSpace(name) ? "wallet" : name.Trim();
        }

        /// <summary>A safe file name from a key name.</summary>
        private static String FileName(String name)
        {
            Char[] invalid = System.IO.Path.GetInvalidFileNameChars();
            String safe = new String(name.Select(character => invalid.Contains(character) || Char.IsWhiteSpace(character) ? '-' : character).ToArray()).Trim('-', '.');
            return safe.Length == 0 ? "wallet" : (safe.Length > 60 ? safe.Substring(0, 60) : safe);
        }
    }
}
