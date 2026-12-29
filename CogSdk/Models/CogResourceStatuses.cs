namespace CogSdk.Models
{
    /// <summary>The states a resource can be in.</summary>
    public static class CogResourceStatuses
    {
        /// <summary>Working and available.</summary>
        public const String Online = "online";
        /// <summary>Not reachable or switched off.</summary>
        public const String Offline = "offline";
        /// <summary>Working, but not fully.</summary>
        public const String Degraded = "degraded";
        /// <summary>Taken out of use for a while.</summary>
        public const String Maintenance = "maintenance";
        /// <summary>Taken out of service for good (resource.retire); a retired resource cannot change again.</summary>
        public const String Retired = "retired";

        /// <summary>The statuses a resource may be given by update or heartbeat (everything but retired).</summary>
        public static IReadOnlyList<String> Settable { get; } = new[] { Online, Offline, Degraded, Maintenance };
    }
}
