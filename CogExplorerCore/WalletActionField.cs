namespace CogExplorerCore
{
    /// <summary>One field of a wallet action's form.</summary>
    /// <param name="Name">The key the action reads.</param>
    /// <param name="Label">The label shown.</param>
    /// <param name="Hint">What to type, shown under the field.</param>
    /// <param name="Default">The value filled in.</param>
    /// <param name="Required">Whether the action needs a value.</param>
    /// <param name="Choices">When set, the field is a pick list of these values.</param>
    /// <param name="Multiline">Whether the field takes several lines.</param>
    public sealed record WalletActionField(String Name, String Label, String Hint = "", String Default = "", Boolean Required = false,
        IReadOnlyList<String>? Choices = null, Boolean Multiline = false);
}
