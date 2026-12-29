namespace CogSdk.Hosting
{
    /// <summary>
    /// Endpoint metadata: the COG permission a caller needs for this endpoint (instead of CogAccessOptions.Permission).
    /// Use [CogPermission("lease")] on a controller action, or .RequireCogPermission("lease") on a minimal API endpoint.
    /// "none" lets anyone call the endpoint.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
    public sealed class CogPermissionAttribute : Attribute
    {
        /// <summary>Creates the metadata.</summary>
        public CogPermissionAttribute(String permission)
        {
            Permission = permission ?? throw new ArgumentNullException(nameof(permission));
        }

        /// <summary>The permission (read, use, lease, manage, admin, or none).</summary>
        public String Permission { get; }
    }
}
