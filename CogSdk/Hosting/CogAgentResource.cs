namespace CogSdk.Hosting
{
    /// <summary>A resource the agent records besides (or instead of) the machine itself: an API, a service, a GPU...</summary>
    public sealed class CogAgentResource
    {
        /// <summary>Its id on COG.</summary>
        public String ResourceId { get; set; } = String.Empty;
        /// <summary>Display name.</summary>
        public String Name { get; set; } = String.Empty;
        /// <summary>Kind (api, service, gpu...).</summary>
        public String Kind { get; set; } = "service";
        /// <summary>What it is for.</summary>
        public String Description { get; set; } = String.Empty;
        /// <summary>Where to reach it.</summary>
        public String Endpoint { get; set; } = String.Empty;
        /// <summary>Capacity by unit.</summary>
        public Dictionary<String, Double> Capacity { get; set; } = new Dictionary<String, Double>();
        /// <summary>Other facts.</summary>
        public Dictionary<String, String> Attributes { get; set; } = new Dictionary<String, String>();
        /// <summary>Tags.</summary>
        public List<String> Tags { get; set; } = new List<String>();
        /// <summary>public or private.</summary>
        public String Visibility { get; set; } = "public";
        /// <summary>A URL the agent GETs each heartbeat: 2xx means online, anything else degraded, no answer offline. Empty: always online.</summary>
        public String HealthUrl { get; set; } = String.Empty;
    }
}
