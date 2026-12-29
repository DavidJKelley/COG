namespace CogSdk.Payloads
{
    /// <summary>Payload of usage.report: what was used of a resource over a period (by its holder, owner or a manager).</summary>
    public sealed class UsageReport
    {
        /// <summary>The resource.</summary>
        public String ResourceId { get; set; } = String.Empty;

        /// <summary>The lease the usage belongs to, if any.</summary>
        public String LeaseId { get; set; } = String.Empty;

        /// <summary>The account that used it (default: the sender).</summary>
        public String Consumer { get; set; } = String.Empty;

        /// <summary>What was used, by unit ("coreHours": 3.2, "requests": 1200, "gbTransferred": 4).</summary>
        public Dictionary<String, Double> Usage { get; set; } = new Dictionary<String, Double>();

        /// <summary>Start of the period.</summary>
        public DateTimeOffset PeriodStartUtc { get; set; }

        /// <summary>End of the period.</summary>
        public DateTimeOffset PeriodEndUtc { get; set; }
    }
}
