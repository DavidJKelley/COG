namespace CogSdk.Models
{
    /// <summary>A usage report as recorded on the chain.</summary>
    public sealed class CogUsageRecord
    {
        /// <summary>The transaction that recorded it.</summary>
        public String TransactionId { get; set; } = String.Empty;
        /// <summary>The resource.</summary>
        public String ResourceId { get; set; } = String.Empty;
        /// <summary>The lease, if any.</summary>
        public String LeaseId { get; set; } = String.Empty;
        /// <summary>Who used it.</summary>
        public String Consumer { get; set; } = String.Empty;
        /// <summary>Who reported it.</summary>
        public String ReportedBy { get; set; } = String.Empty;
        /// <summary>What was used, by unit.</summary>
        public Dictionary<String, Double> Usage { get; set; } = new Dictionary<String, Double>();
        /// <summary>Start of the period.</summary>
        public DateTimeOffset PeriodStartUtc { get; set; }
        /// <summary>End of the period.</summary>
        public DateTimeOffset PeriodEndUtc { get; set; }
        /// <summary>Block it is in.</summary>
        public Int64 Block { get; set; }
    }
}
