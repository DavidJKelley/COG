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
using System.Text;
using System.Text.Json;
using CogSdk.Models;

namespace CogSdk.Crypto
{
    /// <summary>
    /// An ECDSA P-256 key pair: the identity of a COG account (a server, a program, a person or a validator).
    /// Signatures are SHA-256 ECDSA in IEEE P1363 form (r || s), base64. A key pair made from a public key only
    /// can verify but not sign.
    /// </summary>
    public sealed class CogKeyPair : IDisposable
    {
        private readonly ECDsa _key;

        /// <summary>Wraps an ECDsa key.</summary>
        private CogKeyPair(ECDsa key, Boolean hasPrivateKey, String name)
        {
            _key = key;
            HasPrivateKey = hasPrivateKey;
            Name = name;
            PublicKey = Convert.ToBase64String(key.ExportSubjectPublicKeyInfo());
            Address = CogAddress.FromPublicKey(PublicKey);
        }

        /// <summary>The account address of the key.</summary>
        public String Address { get; }

        /// <summary>The public key, base64 SubjectPublicKeyInfo.</summary>
        public String PublicKey { get; }

        /// <summary>True when the key can sign.</summary>
        public Boolean HasPrivateKey { get; }

        /// <summary>A name for the key, from its key file (may be empty).</summary>
        public String Name { get; }

        /// <summary>Creates a new random key pair.</summary>
        public static CogKeyPair Create(String name = "")
        {
            return new CogKeyPair(ECDsa.Create(ECCurve.NamedCurves.nistP256), true, name ?? String.Empty);
        }

        /// <summary>A key pair from a base64 PKCS#8 private key.</summary>
        public static CogKeyPair FromPrivateKey(String privateKeyBase64, String name = "")
        {
            if (String.IsNullOrWhiteSpace(privateKeyBase64))
            {
                throw new ArgumentException("A private key is required.", nameof(privateKeyBase64));
            }
            ECDsa key = ECDsa.Create();
            key.ImportPkcs8PrivateKey(Convert.FromBase64String(privateKeyBase64.Trim()), out _);
            return new CogKeyPair(key, true, name ?? String.Empty);
        }

        /// <summary>A verify-only key from a base64 SubjectPublicKeyInfo public key.</summary>
        public static CogKeyPair FromPublicKey(String publicKeyBase64)
        {
            if (String.IsNullOrWhiteSpace(publicKeyBase64))
            {
                throw new ArgumentException("A public key is required.", nameof(publicKeyBase64));
            }
            ECDsa key = ECDsa.Create();
            key.ImportSubjectPublicKeyInfo(Convert.FromBase64String(publicKeyBase64.Trim()), out _);
            return new CogKeyPair(key, false, String.Empty);
        }

        /// <summary>The private key as base64 PKCS#8.</summary>
        public String ExportPrivateKey()
        {
            if (!HasPrivateKey)
            {
                throw new InvalidOperationException("This key has no private key.");
            }
            return Convert.ToBase64String(_key.ExportPkcs8PrivateKey());
        }

        /// <summary>Signs the bytes; returns the base64 signature.</summary>
        public String Sign(ReadOnlySpan<Byte> data)
        {
            if (!HasPrivateKey)
            {
                throw new InvalidOperationException("This key has no private key and cannot sign.");
            }
            return Convert.ToBase64String(_key.SignData(data, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation));
        }

        /// <summary>Signs the UTF-8 text; returns the base64 signature.</summary>
        public String Sign(String text)
        {
            return Sign(Encoding.UTF8.GetBytes(text ?? String.Empty));
        }

        /// <summary>True when the signature over the bytes was made by this key.</summary>
        public Boolean Verify(ReadOnlySpan<Byte> data, String signatureBase64)
        {
            if (String.IsNullOrWhiteSpace(signatureBase64))
            {
                return false;
            }
            try
            {
                return _key.VerifyData(data, Convert.FromBase64String(signatureBase64), HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
            }
            catch (FormatException)
            {
                return false;
            }
            catch (CryptographicException)
            {
                return false;
            }
        }

        /// <summary>True when the signature over the text was made by the key with this public key.</summary>
        public static Boolean Verify(String publicKeyBase64, String text, String signatureBase64)
        {
            try
            {
                using CogKeyPair key = FromPublicKey(publicKeyBase64);
                return key.Verify(Encoding.UTF8.GetBytes(text ?? String.Empty), signatureBase64);
            }
            catch (Exception exception) when (exception is FormatException || exception is CryptographicException || exception is ArgumentException)
            {
                return false;
            }
        }

        /// <summary>The key as a key file; with a password the private key is stored encrypted (AES-256, PBKDF2-SHA256, 200000 rounds).</summary>
        public CogKeyFile ToKeyFile(String? password = null)
        {
            CogKeyFile file = new CogKeyFile { Address = Address, Name = Name, PublicKey = PublicKey, CreatedUtc = DateTimeOffset.UtcNow };
            if (!HasPrivateKey)
            {
                return file;
            }
            if (String.IsNullOrEmpty(password))
            {
                file.PrivateKey = ExportPrivateKey();
            }
            else
            {
                PbeParameters parameters = new PbeParameters(PbeEncryptionAlgorithm.Aes256Cbc, HashAlgorithmName.SHA256, 200_000);
                file.EncryptedPrivateKey = Convert.ToBase64String(_key.ExportEncryptedPkcs8PrivateKey(password, parameters));
            }
            return file;
        }

        /// <summary>
        /// Writes the key to a JSON key file (the private key included, encrypted when a password is given). Refuses to
        /// replace a file unless overwrite is true.
        /// </summary>
        public void Save(String path, Boolean overwrite = false, String? password = null)
        {
            if (String.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("A path is required.", nameof(path));
            }
            if (File.Exists(path) && !overwrite)
            {
                throw new IOException("The key file already exists: " + path);
            }
            String? folder = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!String.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
            }
            File.WriteAllText(path, JsonSerializer.Serialize(ToKeyFile(password), CogJson.Indented));
            if (!OperatingSystem.IsWindows())
            {
                // Owner read/write only, like an SSH key.
                File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            }
        }

        /// <summary>Reads a key file without opening it (to show its address and whether it needs a password).</summary>
        public static CogKeyFile ReadKeyFile(String path)
        {
            if (String.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                throw new FileNotFoundException("COG key file not found: " + path, path);
            }
            return JsonSerializer.Deserialize<CogKeyFile>(File.ReadAllText(path), CogJson.Options)
                ?? throw new InvalidDataException("The COG key file is empty: " + path);
        }

        /// <summary>
        /// Reads a JSON key file. A file with only a public key gives a verify-only key; a password-protected file needs its
        /// password (CryptographicException when it is wrong).
        /// </summary>
        public static CogKeyPair Load(String path, String? password = null)
        {
            CogKeyFile file = ReadKeyFile(path);
            CogKeyPair key;
            if (!String.IsNullOrWhiteSpace(file.EncryptedPrivateKey))
            {
                if (String.IsNullOrEmpty(password))
                {
                    throw new CryptographicException("The COG key file is password-protected: " + path);
                }
                ECDsa ecdsa = ECDsa.Create();
                try
                {
                    ecdsa.ImportEncryptedPkcs8PrivateKey(password, Convert.FromBase64String(file.EncryptedPrivateKey), out _);
                }
                catch (CryptographicException)
                {
                    ecdsa.Dispose();
                    throw new CryptographicException("Wrong password for the COG key file " + path + ".");
                }
                key = new CogKeyPair(ecdsa, true, file.Name);
            }
            else
            {
                key = String.IsNullOrWhiteSpace(file.PrivateKey) ? FromPublicKey(file.PublicKey) : FromPrivateKey(file.PrivateKey, file.Name);
            }
            if (!String.IsNullOrWhiteSpace(file.Address) && !String.Equals(file.Address, key.Address, StringComparison.Ordinal))
            {
                key.Dispose();
                throw new InvalidDataException("The address in the key file does not match its key: " + path);
            }
            return key;
        }

        /// <summary>Loads the key file, or creates and saves a new key there when there is none.</summary>
        public static CogKeyPair LoadOrCreate(String path, String name = "")
        {
            if (File.Exists(path))
            {
                return Load(path);
            }
            CogKeyPair key = Create(name);
            key.Save(path);
            return key;
        }

        /// <summary>Releases the key.</summary>
        public void Dispose()
        {
            _key.Dispose();
        }
    }
}
