using System.Security.Cryptography;

namespace CogSdk.Crypto
{
    /// <summary>
    /// COG account addresses: "cog" followed by the first 20 bytes of SHA-256 of the account's public key (SubjectPublicKeyInfo),
    /// as 40 lower-case hex characters. An address therefore names exactly one key, and anyone can check that a public key
    /// belongs to an address.
    /// </summary>
    public static class CogAddress
    {
        /// <summary>Prefix of every address.</summary>
        public const String Prefix = "cog";

        /// <summary>Length of an address: the prefix and 40 hex characters.</summary>
        public const Int32 Length = 43;

        /// <summary>The address of a base64 SubjectPublicKeyInfo public key.</summary>
        public static String FromPublicKey(String publicKeyBase64)
        {
            if (String.IsNullOrWhiteSpace(publicKeyBase64))
            {
                throw new ArgumentException("A public key is required.", nameof(publicKeyBase64));
            }
            Byte[] key = Convert.FromBase64String(publicKeyBase64.Trim());
            Byte[] hash = SHA256.HashData(key);
            return Prefix + Convert.ToHexString(hash, 0, 20).ToLowerInvariant();
        }

        /// <summary>True when the text has the shape of an address.</summary>
        public static Boolean IsValid(String? address)
        {
            if (address == null || address.Length != Length || !address.StartsWith(Prefix, StringComparison.Ordinal))
            {
                return false;
            }
            for (Int32 index = Prefix.Length; index < address.Length; index++)
            {
                Char character = address[index];
                if (!((character >= '0' && character <= '9') || (character >= 'a' && character <= 'f')))
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>True when the public key belongs to the address.</summary>
        public static Boolean Matches(String address, String publicKeyBase64)
        {
            try
            {
                return String.Equals(FromPublicKey(publicKeyBase64), address, StringComparison.Ordinal);
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }
}
