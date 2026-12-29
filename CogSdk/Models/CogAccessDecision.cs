namespace CogSdk.Models
{
    /// <summary>The answer to "may this account do this with this resource now?".</summary>
    public sealed class CogAccessDecision
    {
        /// <summary>Whether it may.</summary>
        public Boolean Allowed { get; set; }
        /// <summary>Why (owner, admin, grant, no-grant, expired, revoked, retired, unknown-resource, unknown-account, disabled).</summary>
        public String Reason { get; set; } = String.Empty;
        /// <summary>The resource asked about.</summary>
        public String ResourceId { get; set; } = String.Empty;
        /// <summary>The account asked about.</summary>
        public String Address { get; set; } = String.Empty;
        /// <summary>The permission asked about.</summary>
        public String Permission { get; set; } = String.Empty;
        /// <summary>The grant that allows it, when one does.</summary>
        public String GrantId { get; set; } = String.Empty;
        /// <summary>The resource's endpoint, when allowed.</summary>
        public String Endpoint { get; set; } = String.Empty;
        /// <summary>The chain height the answer is from.</summary>
        public Int64 Height { get; set; }
    }
}
