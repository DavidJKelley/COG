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
    /// <summary>The answer to "may this account do this with this resource now?".</summary>
    public sealed class CogAccessDecision
    {
        /// <summary>Whether it may.</summary>
        public Boolean Allowed { get; set; }
        /// <summary>Why (owner, admin, grant, no-grant, expired, revoked, retired, unknown-resource, unknown-account, disabled).</summary>
        public String Reason { get; set; } = String.Empty;
        /// <summary>The resource asked about.</summary>
        public String ResourceId { get; set; } = String.Empty;
        /// <summary>The account asked about.</summary>
        public String Address { get; set; } = String.Empty;
        /// <summary>The permission asked about.</summary>
        public String Permission { get; set; } = String.Empty;
        /// <summary>The grant that allows it, when one does.</summary>
        public String GrantId { get; set; } = String.Empty;
        /// <summary>The resource's endpoint, when allowed.</summary>
        public String Endpoint { get; set; } = String.Empty;
        /// <summary>The chain height the answer is from.</summary>
        public Int64 Height { get; set; }
    }
}
