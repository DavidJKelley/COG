namespace CogSdk.Client
{
    /// <summary>The HTTP headers of a COG-signed request.</summary>
    public static class CogRequestHeaders
    {
        /// <summary>The caller's address.</summary>
        public const String Address = "X-Cog-Address";
        /// <summary>The caller's public key (base64 SubjectPublicKeyInfo).</summary>
        public const String PublicKey = "X-Cog-PublicKey";
        /// <summary>When the request was signed, Unix milliseconds.</summary>
        public const String Timestamp = "X-Cog-Timestamp";
        /// <summary>A random value used once, so a captured request cannot be replayed.</summary>
        public const String Nonce = "X-Cog-Nonce";
        /// <summary>SHA-256 hex of the body.</summary>
        public const String ContentHash = "X-Cog-Content-SHA256";
        /// <summary>The signature of the request's signing text.</summary>
        public const String Signature = "X-Cog-Signature";
    }
}
