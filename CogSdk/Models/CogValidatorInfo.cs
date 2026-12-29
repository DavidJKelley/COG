namespace CogSdk.Models
{
    /// <summary>A validator: a COG node allowed to seal blocks.</summary>
    public sealed class CogValidatorInfo
    {
        /// <summary>Its account address.</summary>
        public String Address { get; set; } = String.Empty;

        /// <summary>Its public key, base64 SubjectPublicKeyInfo.</summary>
        public String PublicKey { get; set; } = String.Empty;

        /// <summary>A name (the server it runs on).</summary>
        public String Name { get; set; } = String.Empty;

        /// <summary>The node's API address, for peers to sync from (optional).</summary>
        public String Url { get; set; } = String.Empty;
    }
}
