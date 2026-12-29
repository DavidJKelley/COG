namespace CogSdk.Payloads
{
    /// <summary>Payload of resource.heartbeat: the resource is alive, with its status and what is in use now.</summary>
    public sealed class ResourceHeartbeat
    {
        /// <summary>The resource.</summary>
        public String ResourceId { get; set; } = String.Empty;

        /// <summary>online, offline, degraded or maintenance.</summary>
        public String Status { get; set; } = "online";

        /// <summary>What is in use now, by capacity unit ("cores": 3.5, "memoryGb": 21).</summary>
        public Dictionary<String, Double> Usage { get; set; } = new Dictionary<String, Double>();
    }
}
