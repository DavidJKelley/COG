namespace CogSdk.Models
{
    /// <summary>An access grant as the chain sees it now.</summary>
    public sealed class CogGrant
    {
        /// <summary>Its id.</summary>
        public String GrantId { get; set; } = String.Empty;
        /// <summary>The resource ("*": every resource of the grantor).</summary>
        public String ResourceId { get; set; } = String.Empty;
        /// <summary>Who gave it.</summary>
        public String Grantor { get; set; } = String.Empty;
        /// <summary>Who has it.</summary>
        public String Grantee { get; set; } = String.Empty;
        /// <summary>The permissions.</summary>
        public List<String> Permissions { get; set; } = new List<String>();
        /// <summary>When it stops working.</summary>
        public DateTimeOffset? ExpiresUtc { get; set; }
        /// <summary>Lease quota by unit.</summary>
        public Dictionary<String, Double> Quota { get; set; } = new Dictionary<String, Double>();
        /// <summary>A note.</summary>
        public String Note { get; set; } = String.Empty;
        /// <summary>Whether it was revoked.</summary>
        public Boolean Revoked { get; set; }
        /// <summary>Why it was revoked.</summary>
        public String RevokedReason { get; set; } = String.Empty;
        /// <summary>Block it was granted in.</summary>
        public Int64 GrantedBlock { get; set; }
        /// <summary>When it was granted.</summary>
        public DateTimeOffset GrantedUtc { get; set; }

        /// <summary>True when it is not revoked and not expired at the time.</summary>
        public Boolean IsActive(DateTimeOffset now)
        {
            return !Revoked && (ExpiresUtc == null || ExpiresUtc > now);
        }
    }
}
