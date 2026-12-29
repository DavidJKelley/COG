namespace CogSdk.Payloads
{
    /// <summary>Payload of instance.update: renews, suspends, resumes, renames or re-keys an instance. Null fields are left as they are. Validators and admins only.</summary>
    public sealed class InstanceUpdate
    {
        /// <summary>The instance to change.</summary>
        public String InstanceId { get; set; } = String.Empty;

        /// <summary>New display name.</summary>
        public String? Name { get; set; }

        /// <summary>New licensee.</summary>
        public String? Licensee { get; set; }

        /// <summary>The public half of a new license key; the old key stops working.</summary>
        public String? LicensePublicKey { get; set; }

        /// <summary>New end of the license.</summary>
        public DateTimeOffset? ExpiresUtc { get; set; }

        /// <summary>True: the license no longer ends.</summary>
        public Boolean? NeverExpires { get; set; }

        /// <summary>active or suspended.</summary>
        public String? Status { get; set; }

        /// <summary>Why the status changes.</summary>
        public String? Reason { get; set; }
    }
}
