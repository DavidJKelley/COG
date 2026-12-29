namespace CogExplorerCore
{
    /// <summary>What a wallet action did.</summary>
    /// <param name="Message">One line for the status strip.</param>
    /// <param name="TransactionId">The transaction sent.</param>
    /// <param name="Block">The block it was confirmed in, when known.</param>
    /// <param name="OpenKind">The kind of item to open afterwards (resource, grant, lease, account), or empty.</param>
    /// <param name="OpenId">Its id.</param>
    public sealed record WalletActionResult(String Message, String TransactionId, Int64? Block, String OpenKind = "", String OpenId = "");
}
