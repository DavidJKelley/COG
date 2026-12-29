namespace CogSdk.Models
{
    /// <summary>What the node said to a submitted transaction.</summary>
    public sealed class CogSubmitResult
    {
        /// <summary>Whether it was accepted into the pending pool.</summary>
        public Boolean Accepted { get; set; }
        /// <summary>The transaction id.</summary>
        public String TransactionId { get; set; } = String.Empty;
        /// <summary>pending (waiting for the next block), confirmed, or rejected.</summary>
        public String Status { get; set; } = String.Empty;
        /// <summary>Why it was rejected.</summary>
        public String Error { get; set; } = String.Empty;
        /// <summary>The block it is in, once confirmed.</summary>
        public Int64? Block { get; set; }
    }
}
