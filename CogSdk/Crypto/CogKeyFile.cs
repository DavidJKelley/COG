namespace CogSdk.Crypto
{
    /// <summary>The JSON shape of a COG key file (written by CogKeyPair.Save and "cog keygen").</summary>
    public sealed class CogKeyFile
    {
        /// <summary>The account address of the key.</summary>
        public String Address { get; set; } = String.Empty;

        /// <summary>A name for the key (who or what it belongs to).</summary>
        public String Name { get; set; } = String.Empty;

        /// <summary>The public key, base64 SubjectPublicKeyInfo.</summary>
        public String PublicKey { get; set; } = String.Empty;

        /// <summary>The private key, base64 PKCS#8, when the file is not password-protected. Keep the file private.</summary>
        public String PrivateKey { get; set; } = String.Empty;

        /// <summary>The private key, base64 encrypted PKCS#8 (AES-256, PBKDF2-SHA256), when the file is password-protected.</summary>
        public String EncryptedPrivateKey { get; set; } = String.Empty;

        /// <summary>When the key was created.</summary>
        public DateTimeOffset CreatedUtc { get; set; }
    }
}
