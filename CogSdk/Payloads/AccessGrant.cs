namespace CogSdk.Payloads
{
    /// <summary>
    /// Payload of access.grant: the grantee may do the listed things with the resource until it expires or is revoked.
    /// Sent by the owner, an admin, or an account with manage on the resource (which may grant read, use and lease only).
    /// </summary>
    public sealed class AccessGrant
    {
        /// <summary>The grant's id (unique; CogTransactionBuilder makes one when empty).</summary>
        public String GrantId { get; set; } = String.Empty;

        /// <summary>The resource. "*" means every resource of the sender (or, from an admin, every resource).</summary>
        public String ResourceId { get; set; } = String.Empty;

        /// <summary>The account given access.</summary>
        public String Grantee { get; set; } = String.Empty;

        /// <summary>read, use, lease, manage, admin (CogPermissions).</summary>
        public List<String> Permissions { get; set; } = new List<String>();

        /// <summary>When the grant stops working (none: never).</summary>
        public DateTimeOffset? ExpiresUtc { get; set; }

        /// <summary>Most the grantee may lease at once, by capacity unit (none: no limit beyond the free capacity).</summary>
        public Dictionary<String, Double> Quota { get; set; } = new Dictionary<String, Double>();

        /// <summary>A note (why, ticket number...).</summary>
        public String Note { get; set; } = String.Empty;
    }
}
