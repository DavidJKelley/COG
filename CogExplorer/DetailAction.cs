namespace CogExplorer;

/// <summary>A button under the open item that starts a wallet action with the item's id filled in.</summary>
/// <param name="Label">The button's text.</param>
/// <param name="ActionKey">The wallet action (WalletActions key).</param>
public sealed record DetailAction(String Label, String ActionKey);
