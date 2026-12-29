namespace CogSdk.Models
{
    /// <summary>A resource as the chain sees it now.</summary>
    public sealed class CogResource
    {
        /// <summary>Its id.</summary>
        public String ResourceId { get; set; } = String.Empty;
        /// <summary>Owner's address.</summary>
        public String Owner { get; set; } = String.Empty;
        /// <summary>Display name.</summary>
        public String Name { get; set; } = String.Empty;
        /// <summary>Kind (server, cpu, api...).</summary>
        public String Kind { get; set; } = String.Empty;
        /// <summary>What it is for.</summary>
        public String Description { get; set; } = String.Empty;
        /// <summary>Where to reach it.</summary>
        public String Endpoint { get; set; } = String.Empty;
        /// <summary>Total capacity by unit.</summary>
        public Dictionary<String, Double> Capacity { get; set; } = new Dictionary<String, Double>();
        /// <summary>Capacity reserved by open leases, by unit.</summary>
        public Dictionary<String, Double> Leased { get; set; } = new Dictionary<String, Double>();
        /// <summary>Usage reported by the last heartbeat, by unit.</summary>
        public Dictionary<String, Double> Usage { get; set; } = new Dictionary<String, Double>();
        /// <summary>Other facts.</summary>
        public Dictionary<String, String> Attributes { get; set; } = new Dictionary<String, String>();
        /// <summary>Search tags.</summary>
        public List<String> Tags { get; set; } = new List<String>();
        /// <summary>public or private.</summary>
        public String Visibility { get; set; } = "public";
        /// <summary>online, offline, degraded, maintenance or retired.</summary>
        public String Status { get; set; } = "online";
        /// <summary>The resource it is part of.</summary>
        public String ParentResourceId { get; set; } = String.Empty;
        /// <summary>Whether a lease of nothing in particular (the whole resource) is open.</summary>
        public Boolean ExclusivelyLeased { get; set; }
        /// <summary>Block it was registered in.</summary>
        public Int64 RegisteredBlock { get; set; }
        /// <summary>Block it last changed in.</summary>
        public Int64 UpdatedBlock { get; set; }
        /// <summary>When it was registered.</summary>
        public DateTimeOffset RegisteredUtc { get; set; }
        /// <summary>When its last heartbeat was recorded.</summary>
        public DateTimeOffset? LastHeartbeatUtc { get; set; }

        /// <summary>Free capacity of a unit (capacity minus leased), or null when the resource has no such capacity.</summary>
        public Double? Free(String unit)
        {
            if (!Capacity.TryGetValue(unit, out Double total))
            {
                return null;
            }
            return total - (Leased.TryGetValue(unit, out Double leased) ? leased : 0);
        }
    }
}
