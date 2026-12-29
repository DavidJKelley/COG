namespace CogSdk.Payloads
{
    /// <summary>Payload of validator.add and validator.remove.</summary>
    public sealed class ValidatorChange
    {
        /// <summary>The validator's address.</summary>
        public String Address { get; set; } = String.Empty;

        /// <summary>Its public key (needed to add).</summary>
        public String PublicKey { get; set; } = String.Empty;

        /// <summary>A name.</summary>
        public String Name { get; set; } = String.Empty;

        /// <summary>The node's API address for peers (optional).</summary>
        public String Url { get; set; } = String.Empty;
    }
}
