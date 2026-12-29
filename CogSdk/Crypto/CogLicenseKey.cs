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

namespace CogSdk.Crypto
{
    /// <summary>
    /// The license key of one registered program instance, as text that fits in one Key Vault secret:
    /// cogl1.{instance id}.{private key, base64url PKCS#8}. The chain only holds the public half, so the chain can be read by
    /// anyone without giving a license away, and a license check sends a signature, never the key. Whoever has the text can
    /// use the license: keep it in a vault, not in code, configuration files or logs (ToString leaves the secret out).
    /// </summary>
    public sealed class CogLicenseKey : IDisposable
    {
        /// <summary>How every license key starts (the 1 is the version of the form).</summary>
        public const String Prefix = "cogl1";

        /// <summary>Wraps the instance id and its key.</summary>
        private CogLicenseKey(String instanceId, CogKeyPair key)
        {
            InstanceId = instanceId;
            Key = key;
        }

        /// <summary>The instance the license is for.</summary>
        public String InstanceId { get; }

        /// <summary>The key that signs license checks.</summary>
        public CogKeyPair Key { get; }

        /// <summary>The public half, which goes on the chain.</summary>
        public String PublicKey => Key.PublicKey;

        /// <summary>The address of the public half.</summary>
        public String Address => Key.Address;

        /// <summary>Makes a new random license key for an instance.</summary>
        public static CogLicenseKey Create(String instanceId)
        {
            return new CogLicenseKey(CheckInstanceId(instanceId), CogKeyPair.Create(instanceId));
        }

        /// <summary>Reads a license key. Throws FormatException (which never repeats the key) when the text is not one.</summary>
        public static CogLicenseKey Parse(String? text)
        {
            String value = (text ?? String.Empty).Trim();
            Int32 first = value.IndexOf('.');
            Int32 last = value.LastIndexOf('.');
            if (first < 0 || last <= first || value.Substring(0, first) != Prefix)
            {
                throw new FormatException("This is not a COG license key (it should start with " + Prefix + ".).");
            }
            String instanceId = value.Substring(first + 1, last - first - 1);
            if (!IsValidInstanceId(instanceId))
            {
                throw new FormatException("The license key names no valid instance.");
            }
            try
            {
                String base64 = value.Substring(last + 1).Replace('-', '+').Replace('_', '/');
                base64 = base64.PadRight(base64.Length + (4 - base64.Length % 4) % 4, '=');
                return new CogLicenseKey(instanceId, CogKeyPair.FromPrivateKey(base64, instanceId));
            }
            catch (Exception exception) when (exception is FormatException || exception is CryptographicException || exception is ArgumentException)
            {
                throw new FormatException("The license key is damaged or incomplete.");
            }
        }

        /// <summary>The license key as text: the secret to put in the vault.</summary>
        public String Export()
        {
            return Prefix + "." + InstanceId + "." + Key.ExportPrivateKey().TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        /// <summary>Writes the text to a new file (readable by the owner only on Linux and macOS). Refuses to replace a file unless overwrite is true.</summary>
        public void Save(String path, Boolean overwrite = false)
        {
            if (String.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("A path is required.", nameof(path));
            }
            String? folder = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!String.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
            }
            FileStreamOptions options = new FileStreamOptions { Mode = overwrite ? FileMode.Create : FileMode.CreateNew, Access = FileAccess.Write };
            if (!OperatingSystem.IsWindows())
            {
                options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
            }
            using StreamWriter writer = new StreamWriter(path, options);
            writer.Write(Export());
        }

        /// <summary>Reads a file written by Save.</summary>
        public static CogLicenseKey Load(String path)
        {
            return Parse(File.ReadAllText(path));
        }

        /// <summary>Whether the text can be an instance id: lower-case letters, digits, '.' and '-', at most 64.</summary>
        public static Boolean IsValidInstanceId(String? instanceId)
        {
            return !String.IsNullOrEmpty(instanceId) && instanceId.Length <= 64 && Char.IsAsciiLetterOrDigit(instanceId[0])
                && instanceId.All(character => (character >= 'a' && character <= 'z') || Char.IsAsciiDigit(character) || character == '.' || character == '-');
        }

        /// <summary>The id, or an ArgumentException when it is not one.</summary>
        private static String CheckInstanceId(String instanceId)
        {
            return IsValidInstanceId(instanceId) ? instanceId
                : throw new ArgumentException("Invalid instance id: use lower-case letters, digits, . and - (up to 64).", nameof(instanceId));
        }

        /// <summary>Names the instance, without the secret.</summary>
        public override String ToString()
        {
            return "COG license key of " + InstanceId;
        }

        /// <summary>Releases the key.</summary>
        public void Dispose()
        {
            Key.Dispose();
        }
    }
}
