using System.Security.Cryptography;
using System.Text;

namespace CogSdk.Crypto
{
    /// <summary>SHA-256 helpers used for transaction ids, block hashes, Merkle roots and request body digests.</summary>
    public static class CogHash
    {
        /// <summary>SHA-256 of the bytes as lower-case hex.</summary>
        public static String Sha256Hex(ReadOnlySpan<Byte> data)
        {
            return Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
        }

        /// <summary>SHA-256 of the UTF-8 text as lower-case hex.</summary>
        public static String Sha256Hex(String text)
        {
            return Sha256Hex(Encoding.UTF8.GetBytes(text ?? String.Empty));
        }

        /// <summary>SHA-256 of two hex hashes joined, as hex (one step of a Merkle tree).</summary>
        public static String Combine(String left, String right)
        {
            return Sha256Hex(left + right);
        }

        /// <summary>The Merkle root of a list of hex hashes (transaction ids); the hash of nothing for an empty list.</summary>
        public static String MerkleRoot(IReadOnlyList<String> hashes)
        {
            ArgumentNullException.ThrowIfNull(hashes);
            if (hashes.Count == 0)
            {
                return Sha256Hex(String.Empty);
            }

            List<String> level = new List<String>(hashes);
            while (level.Count > 1)
            {
                List<String> next = new List<String>((level.Count + 1) / 2);
                for (Int32 index = 0; index < level.Count; index += 2)
                {
                    // An odd node at the end is paired with itself, as in Bitcoin.
                    String right = index + 1 < level.Count ? level[index + 1] : level[index];
                    next.Add(Combine(level[index], right));
                }
                level = next;
            }
            return level[0];
        }
    }
}
