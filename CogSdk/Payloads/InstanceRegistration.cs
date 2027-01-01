// Copyright (c) 2026 iEmbodied.ai
//
// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using CogSdk.Models;

namespace CogSdk.Payloads
{
    /// <summary>Payload of instance.register: a licensed instance of a program. Validators and admins only.</summary>
    public sealed class InstanceRegistration
    {
        /// <summary>The instance's id: lower-case letters, digits, '.' and '-' (for example "icom-01"). Unique on the chain.</summary>
        public String InstanceId { get; set; } = String.Empty;

        /// <summary>What it is an instance of. Default icom.</summary>
        public String Product { get; set; } = CogInstance.IcomProduct;

        /// <summary>A display name.</summary>
        public String Name { get; set; } = String.Empty;

        /// <summary>Who the license is for. Anyone who can read the chain can read it.</summary>
        public String Licensee { get; set; } = String.Empty;

        /// <summary>The public half of the instance's license key (CogLicenseKey.PublicKey). Never the license key itself.</summary>
        public String LicensePublicKey { get; set; } = String.Empty;

        /// <summary>When the license ends (none: it does not).</summary>
        public DateTimeOffset? ExpiresUtc { get; set; }
    }
}
