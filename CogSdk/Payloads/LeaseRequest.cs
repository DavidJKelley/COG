namespace CogSdk.Payloads
{
    /// <summary>
    /// Payload of lease.open: reserve amounts of a resource's capacity for a time. Needs the lease permission (or ownership),
    /// enough free capacity, and stays within the grant's quota.
    /// </summary>
    public sealed class LeaseRequest
    {
        /// <summary>The lease's id (unique; CogTransactionBuilder makes one when empty).</summary>
        public String LeaseId { get; set; } = String.Empty;

        /// <summary>The resource.</summary>
        public String ResourceId { get; set; } = String.Empty;

        /// <summary>How much, by capacity unit ("cores": 2, "memoryGb": 8). Empty: the whole resource, exclusively.</summary>
        public Dictionary<String, Double> Amounts { get; set; } = new Dictionary<String, Double>();

        /// <summary>For how long, in seconds (1 to 31 days).</summary>
        public Int64 DurationSeconds { get; set; } = 3600;

        /// <summary>What it is for.</summary>
        public String Purpose { get; set; } = String.Empty;
    }
}
