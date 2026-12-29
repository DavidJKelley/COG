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
    /// <summary>
    /// A licensed instance of a program (an ICOM installation) as the chain sees it now. Only validators and admins register
    /// instances, so being on the chain is what makes an instance valid. Everyone who can read the chain can read this.
    /// </summary>
    public sealed class CogInstance
    {
        /// <summary>The product id used when none is given.</summary>
        public const String IcomProduct = "icom";

        /// <summary>Its id.</summary>
        public String InstanceId { get; set; } = String.Empty;
        /// <summary>What it is an instance of (icom).</summary>
        public String Product { get; set; } = String.Empty;
        /// <summary>Display name.</summary>
        public String Name { get; set; } = String.Empty;
        /// <summary>Who the license is for.</summary>
        public String Licensee { get; set; } = String.Empty;
        /// <summary>The public half of its license key.</summary>
        public String LicensePublicKey { get; set; } = String.Empty;
        /// <summary>The address of the license key.</summary>
        public String LicenseAddress { get; set; } = String.Empty;
        /// <summary>active, suspended or revoked (CogInstanceStatuses).</summary>
        public String Status { get; set; } = CogInstanceStatuses.Active;
        /// <summary>Why it was suspended or revoked.</summary>
        public String StatusReason { get; set; } = String.Empty;
        /// <summary>When the license ends (none: it does not).</summary>
        public DateTimeOffset? ExpiresUtc { get; set; }
        /// <summary>The validator or admin that registered it.</summary>
        public String RegisteredBy { get; set; } = String.Empty;
        /// <summary>Block it was registered in.</summary>
        public Int64 RegisteredBlock { get; set; }
        /// <summary>Block of its last change.</summary>
        public Int64 UpdatedBlock { get; set; }
        /// <summary>When it was registered.</summary>
        public DateTimeOffset RegisteredUtc { get; set; }
    }
}
