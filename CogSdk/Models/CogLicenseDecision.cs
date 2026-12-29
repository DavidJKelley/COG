namespace CogSdk.Models
{
    /// <summary>The answer to "is the license key that signed this request good for this product now?".</summary>
    public sealed class CogLicenseDecision
    {
        /// <summary>Whether it is.</summary>
        public Boolean Valid { get; set; }
        /// <summary>Why (valid, unknown-license, wrong-product, suspended, revoked, expired).</summary>
        public String Reason { get; set; } = String.Empty;
        /// <summary>The instance the license key belongs to (empty when the chain does not know the key).</summary>
        public String InstanceId { get; set; } = String.Empty;
        /// <summary>The product asked about.</summary>
        public String Product { get; set; } = String.Empty;
        /// <summary>When the license ends (none: it does not).</summary>
        public DateTimeOffset? ExpiresUtc { get; set; }
        /// <summary>The chain the answer is from.</summary>
        public String ChainId { get; set; } = String.Empty;
        /// <summary>The chain height the answer is from.</summary>
        public Int64 Height { get; set; }
    }
}
