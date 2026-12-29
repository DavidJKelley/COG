namespace CogSdk.Models
{
    /// <summary>
    /// What a grant allows on a resource. A resource's owner has every permission. "manage" includes every permission but
    /// "admin" (changing the resource and granting others access); "use" includes "read"; "lease" includes "use" and "read".
    /// </summary>
    public static class CogPermissions
    {
        /// <summary>See the resource and its private details.</summary>
        public const String Read = "read";

        /// <summary>Call or use the resource (its API, its service).</summary>
        public const String Use = "use";

        /// <summary>Reserve part of the resource's capacity with a lease.</summary>
        public const String Lease = "lease";

        /// <summary>Change the resource, send its heartbeats and usage, and grant or revoke read, use and lease.</summary>
        public const String Manage = "manage";

        /// <summary>Everything the owner can do, including granting manage and admin and retiring the resource.</summary>
        public const String Admin = "admin";

        /// <summary>Every permission, weakest first.</summary>
        public static IReadOnlyList<String> All { get; } = new[] { Read, Use, Lease, Manage, Admin };

        /// <summary>True when the permission is one of the known ones.</summary>
        public static Boolean IsKnown(String? permission)
        {
            return permission != null && All.Contains(permission.Trim().ToLowerInvariant());
        }

        /// <summary>True when holding "held" also allows "wanted".</summary>
        public static Boolean Implies(String held, String wanted)
        {
            String have = (held ?? String.Empty).Trim().ToLowerInvariant();
            String want = (wanted ?? String.Empty).Trim().ToLowerInvariant();
            if (have == want)
            {
                return true;
            }
            return have switch
            {
                Admin => true,
                Manage => want != Admin,
                Lease => want == Use || want == Read,
                Use => want == Read,
                _ => false
            };
        }
    }
}
