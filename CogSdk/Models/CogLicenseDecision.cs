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

namespace CogSdk.Models
{
    /// <summary>The answer to "is the license key that signed this request good for this product now?".</summary>
    public sealed class CogLicenseDecision
    {
        /// <summary>Whether it is.</summary>
        public Boolean Valid { get; set; }
        /// <summary>Why (valid, unknown-license, wrong-product, suspended, revoked, expired).</summary>
        public String Reason { get; set; } = String.Empty;
        /// <summary>The instance the license key belongs to (empty when the chain does not know the key).</summary>
        public String InstanceId { get; set; } = String.Empty;
        /// <summary>The product asked about.</summary>
        public String Product { get; set; } = String.Empty;
        /// <summary>When the license ends (none: it does not).</summary>
        public DateTimeOffset? ExpiresUtc { get; set; }
        /// <summary>The chain the answer is from.</summary>
        public String ChainId { get; set; } = String.Empty;
        /// <summary>The chain height the answer is from.</summary>
        public Int64 Height { get; set; }
    }
}
