namespace CogExplorerCore
{
    /// <summary>A key file in the wallet folder: its name, address, path and whether it needs a password.</summary>
    public sealed record WalletEntry(String Name, String Address, String Path, Boolean Protected)
    {
        /// <summary>How the entry shows in lists.</summary>
        public override String ToString() => $"{Name}  ({Address}){(Protected ? "  🔒" : "")}";
    }
}
