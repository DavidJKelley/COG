namespace CogSdk.Models
{
    /// <summary>A lease as the chain sees it now.</summary>
    public sealed class CogLease
    {
        /// <summary>Its id.</summary>
        public String LeaseId { get; set; } = String.Empty;
        /// <summary>The resource.</summary>
        public String ResourceId { get; set; } = String.Empty;
        /// <summary>Who holds it.</summary>
        public String Holder { get; set; } = String.Empty;
        /// <summary>Reserved amounts by unit (empty: the whole resource).</summary>
        public Dictionary<String, Double> Amounts { get; set; } = new Dictionary<String, Double>();
        /// <summary>What it is for.</summary>
        public String Purpose { get; set; } = String.Empty;
        /// <summary>active, released, expired or ended (CogLeaseStatuses).</summary>
        public String Status { get; set; } = CogLeaseStatuses.Active;
        /// <summary>When it started (the block's time).</summary>
        public DateTimeOffset StartUtc { get; set; }
        /// <summary>When it runs out.</summary>
        public DateTimeOffset ExpiresUtc { get; set; }
        /// <summary>When it was released or ended.</summary>
        public DateTimeOffset? EndedUtc { get; set; }
        /// <summary>Block it was opened in.</summary>
        public Int64 OpenedBlock { get; set; }
        /// <summary>The grant that allowed it (empty for the owner).</summary>
        public String GrantId { get; set; } = String.Empty;
    }
}
