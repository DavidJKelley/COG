namespace CogSdk.Models
{
    /// <summary>The states of a registered instance's license.</summary>
    public static class CogInstanceStatuses
    {
        /// <summary>The license is good (until it expires).</summary>
        public const String Active = "active";
        /// <summary>Switched off for now; it can be made active again.</summary>
        public const String Suspended = "suspended";
        /// <summary>Withdrawn for good.</summary>
        public const String Revoked = "revoked";

        /// <summary>The states instance.update may set (instance.revoke sets revoked).</summary>
        public static IReadOnlyList<String> Settable { get; } = new[] { Active, Suspended };
    }
}
