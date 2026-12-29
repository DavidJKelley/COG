namespace CogSdk.Payloads
{
    /// <summary>Payload of access.revoke: the grant stops working now.</summary>
    public sealed class AccessRevocation
    {
        /// <summary>The grant.</summary>
        public String GrantId { get; set; } = String.Empty;

        /// <summary>Why.</summary>
        public String Reason { get; set; } = String.Empty;
    }
}
