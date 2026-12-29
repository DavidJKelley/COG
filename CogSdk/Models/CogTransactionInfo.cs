namespace CogSdk.Models
{
    /// <summary>A transaction with where it is: pending, or confirmed in a block.</summary>
    public sealed class CogTransactionInfo
    {
        /// <summary>pending or confirmed.</summary>
        public String Status { get; set; } = String.Empty;
        /// <summary>The block, when confirmed.</summary>
        public Int64? Block { get; set; }
        /// <summary>The block's hash, when confirmed.</summary>
        public String BlockHash { get; set; } = String.Empty;
        /// <summary>When the block was sealed.</summary>
        public DateTimeOffset? ConfirmedUtc { get; set; }
        /// <summary>The transaction.</summary>
        public CogTransaction Transaction { get; set; } = new CogTransaction();
    }
}
