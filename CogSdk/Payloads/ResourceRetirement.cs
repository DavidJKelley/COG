namespace CogSdk.Payloads
{
    /// <summary>Payload of resource.retire: the resource is out of service for good. Its open leases end and its grants stop working.</summary>
    public sealed class ResourceRetirement
    {
        /// <summary>The resource.</summary>
        public String ResourceId { get; set; } = String.Empty;

        /// <summary>Why.</summary>
        public String Reason { get; set; } = String.Empty;
    }
}
