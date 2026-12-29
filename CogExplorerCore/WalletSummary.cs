using CogSdk.Models;

namespace CogExplorerCore
{
    /// <summary>What a wallet key has on the chain.</summary>
    public sealed class WalletSummary
    {
        /// <summary>The key's address.</summary>
        public String Address { get; set; } = String.Empty;
        /// <summary>The key's public key.</summary>
        public String PublicKey { get; set; } = String.Empty;
        /// <summary>Its account, or null when not registered.</summary>
        public CogAccount? Account { get; set; }
        /// <summary>Resources it owns.</summary>
        public List<CogResource> Owned { get; set; } = new List<CogResource>();
        /// <summary>Grants it holds.</summary>
        public List<CogGrant> Grants { get; set; } = new List<CogGrant>();
        /// <summary>Leases it holds.</summary>
        public List<CogLease> Leases { get; set; } = new List<CogLease>();
    }
}
