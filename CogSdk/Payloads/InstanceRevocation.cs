namespace CogSdk.Payloads
{
    /// <summary>Payload of instance.revoke: the instance's license is withdrawn for good. Validators and admins only.</summary>
    public sealed class InstanceRevocation
    {
        /// <summary>The instance.</summary>
        public String InstanceId { get; set; } = String.Empty;

        /// <summary>Why.</summary>
        public String Reason { get; set; } = String.Empty;
    }
}
