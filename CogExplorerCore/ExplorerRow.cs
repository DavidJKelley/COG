namespace CogExplorerCore
{
    /// <summary>
    /// A row of the list on the left: what it opens (kind: block, transaction, resource, account, grant, lease; and id)
    /// and what the columns show.
    /// </summary>
    public sealed record ExplorerRow(String Kind, String Id, String Title, String Status, String Info, String ToolTip);
}
