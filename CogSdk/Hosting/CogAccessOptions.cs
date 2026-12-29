namespace CogSdk.Hosting
{
    /// <summary>Settings of the COG access middleware (configuration section "CogAccess" for AddCogAccess).</summary>
    public sealed class CogAccessOptions
    {
        /// <summary>The COG node to ask (CogApi). Default http://localhost:5192/.</summary>
        public String CogUrl { get; set; } = "http://localhost:5192/";

        /// <summary>The resource this API is on the chain (its owner's key, or a key with manage on it, must be KeyFile).</summary>
        public String ResourceId { get; set; } = String.Empty;

        /// <summary>The key this API asks COG with: the resource owner's or a manager's key file.</summary>
        public String KeyFile { get; set; } = String.Empty;

        /// <summary>Permission a caller needs when the endpoint does not say (RequireCogPermission). Default use.</summary>
        public String Permission { get; set; } = "use";

        /// <summary>How long an access answer is remembered, in seconds (0: ask every time). Default 30.</summary>
        public Int32 CacheSeconds { get; set; } = 30;

        /// <summary>Most a request's timestamp may differ from this server's clock, in seconds. Default 300.</summary>
        public Int32 MaxClockSkewSeconds { get; set; } = 300;

        /// <summary>Paths that need no COG signature (prefix match, for example /health). Default /health.</summary>
        public List<String> AnonymousPaths { get; set; } = new List<String> { "/health" };

        /// <summary>Largest body that is read to check its hash, in bytes. Default 10 MB.</summary>
        public Int64 MaxBodyBytes { get; set; } = 10 * 1024 * 1024;
    }
}
