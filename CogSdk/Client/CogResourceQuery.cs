namespace CogSdk.Client
{
    /// <summary>Filters for listing resources. Empty fields do not filter.</summary>
    public sealed class CogResourceQuery
    {
        /// <summary>Kind (server, api...).</summary>
        public String? Kind { get; set; }
        /// <summary>Owner's address.</summary>
        public String? Owner { get; set; }
        /// <summary>A tag the resource must have.</summary>
        public String? Tag { get; set; }
        /// <summary>Status (online...).</summary>
        public String? Status { get; set; }
        /// <summary>Text to find in the id, name or description.</summary>
        public String? Text { get; set; }
        /// <summary>Include retired resources.</summary>
        public Boolean IncludeRetired { get; set; }
        /// <summary>Most to return (default 200).</summary>
        public Int32 Limit { get; set; } = 200;
    }
}
