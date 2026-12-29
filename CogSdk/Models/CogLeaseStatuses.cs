namespace CogSdk.Models
{
    /// <summary>The states of a lease.</summary>
    public static class CogLeaseStatuses
    {
        /// <summary>Holding capacity.</summary>
        public const String Active = "active";
        /// <summary>Given back by lease.release.</summary>
        public const String Released = "released";
        /// <summary>Ran out of time.</summary>
        public const String Expired = "expired";
        /// <summary>Ended because the resource was retired.</summary>
        public const String Ended = "ended";
    }
}
