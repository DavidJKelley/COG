namespace CogSdk.Models
{
    /// <summary>
    /// A licensed instance of a program (an ICOM installation) as the chain sees it now. Only validators and admins register
    /// instances, so being on the chain is what makes an instance valid. Everyone who can read the chain can read this.
    /// </summary>
    public sealed class CogInstance
    {
        /// <summary>The product id used when none is given.</summary>
        public const String IcomProduct = "icom";

        /// <summary>Its id.</summary>
        public String InstanceId { get; set; } = String.Empty;
        /// <summary>What it is an instance of (icom).</summary>
        public String Product { get; set; } = String.Empty;
        /// <summary>Display name.</summary>
        public String Name { get; set; } = String.Empty;
        /// <summary>Who the license is for.</summary>
        public String Licensee { get; set; } = String.Empty;
        /// <summary>The public half of its license key.</summary>
        public String LicensePublicKey { get; set; } = String.Empty;
        /// <summary>The address of the license key.</summary>
        public String LicenseAddress { get; set; } = String.Empty;
        /// <summary>active, suspended or revoked (CogInstanceStatuses).</summary>
        public String Status { get; set; } = CogInstanceStatuses.Active;
        /// <summary>Why it was suspended or revoked.</summary>
        public String StatusReason { get; set; } = String.Empty;
        /// <summary>When the license ends (none: it does not).</summary>
        public DateTimeOffset? ExpiresUtc { get; set; }
        /// <summary>The validator or admin that registered it.</summary>
        public String RegisteredBy { get; set; } = String.Empty;
        /// <summary>Block it was registered in.</summary>
        public Int64 RegisteredBlock { get; set; }
        /// <summary>Block of its last change.</summary>
        public Int64 UpdatedBlock { get; set; }
        /// <summary>When it was registered.</summary>
        public DateTimeOffset RegisteredUtc { get; set; }
    }
}
