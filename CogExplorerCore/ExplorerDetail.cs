namespace CogExplorerCore
{
    /// <summary>What the middle pane shows for an open item: a heading, facts, links to related items and the raw JSON.</summary>
    public sealed class ExplorerDetail
    {
        /// <summary>block, transaction, resource, account, grant or lease.</summary>
        public String Kind { get; init; } = String.Empty;
        /// <summary>The item's id (index, hash, address...).</summary>
        public String Id { get; init; } = String.Empty;
        /// <summary>The heading.</summary>
        public String Title { get; init; } = String.Empty;
        /// <summary>The line above the heading (kind and state).</summary>
        public String Caption { get; init; } = String.Empty;
        /// <summary>"Name: value" facts.</summary>
        public List<String> Facts { get; init; } = new List<String>();
        /// <summary>Related items.</summary>
        public List<ExplorerLink> Links { get; init; } = new List<ExplorerLink>();
        /// <summary>The item as JSON.</summary>
        public String Json { get; init; } = String.Empty;
        /// <summary>For a resource with an HTTP endpoint: it can be tried in the API tester.</summary>
        public Boolean CanTestApi { get; init; }
    }
}
