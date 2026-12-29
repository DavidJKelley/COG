namespace CogSdk.Models
{
    /// <summary>The result of checking a whole chain block by block.</summary>
    public sealed class CogChainVerification
    {
        /// <summary>Whether every block and transaction checked out.</summary>
        public Boolean Valid { get; set; }
        /// <summary>Blocks checked.</summary>
        public Int64 Blocks { get; set; }
        /// <summary>Transactions checked.</summary>
        public Int64 Transactions { get; set; }
        /// <summary>The first block that failed, when one did.</summary>
        public Int64? FailedBlock { get; set; }
        /// <summary>What was wrong.</summary>
        public String Error { get; set; } = String.Empty;
        /// <summary>Hash of the last good block.</summary>
        public String LastHash { get; set; } = String.Empty;
    }
}
