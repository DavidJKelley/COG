namespace CogSdk.Payloads
{
    /// <summary>Payload of lease.release: gives a lease back. Sent by its holder, the resource's owner, or a manager.</summary>
    public sealed class LeaseRelease
    {
        /// <summary>The lease.</summary>
        public String LeaseId { get; set; } = String.Empty;
    }
}
