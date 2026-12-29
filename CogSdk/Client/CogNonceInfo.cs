namespace CogSdk.Client
{
    /// <summary>An account's nonces: of its last confirmed transaction, and the one its next transaction must use.</summary>
    public sealed class CogNonceInfo
    {
        /// <summary>The account.</summary>
        public String Address { get; set; } = String.Empty;
        /// <summary>Nonce of the last confirmed transaction (0 for none).</summary>
        public Int64 Confirmed { get; set; }
        /// <summary>Nonce for the next transaction (after any pending ones).</summary>
        public Int64 Next { get; set; }
    }
}
