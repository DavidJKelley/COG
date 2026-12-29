namespace CogExplorerCore
{
    /// <summary>A link from an open item to another (a block's transactions, a resource's owner...).</summary>
    public sealed record ExplorerLink(String Label, String Kind, String Id)
    {
        /// <summary>How the link shows.</summary>
        public override String ToString() => Label;
    }
}
