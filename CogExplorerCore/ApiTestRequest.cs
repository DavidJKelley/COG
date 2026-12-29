namespace CogExplorerCore
{
    /// <summary>A request typed into CogExplorer's API tester.</summary>
    public sealed class ApiTestRequest
    {
        /// <summary>Where to send it: "resource" (ResourceId's endpoint + Path), "node" (the COG node + Path) or "url" (Path is a full URL).</summary>
        public String Target { get; set; } = "resource";

        /// <summary>The resource whose API is called (Target "resource").</summary>
        public String ResourceId { get; set; } = String.Empty;

        /// <summary>The HTTP method.</summary>
        public String Method { get; set; } = "GET";

        /// <summary>The path (or full URL for Target "url").</summary>
        public String Path { get; set; } = "/";

        /// <summary>The JSON body (ignored for GET and HEAD).</summary>
        public String Body { get; set; } = String.Empty;

        /// <summary>Extra headers, "Name: value" per line.</summary>
        public String Headers { get; set; } = String.Empty;

        /// <summary>Whether to sign the request with the open wallet key (COG resources check the signature for access).</summary>
        public Boolean Sign { get; set; } = true;
    }
}
