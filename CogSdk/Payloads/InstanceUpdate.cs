// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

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
