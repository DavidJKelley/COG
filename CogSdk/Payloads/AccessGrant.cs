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
    /// <summary>
    /// Payload of access.grant: the grantee may do the listed things with the resource until it expires or is revoked.
    /// Sent by the owner, an admin, or an account with manage on the resource (which may grant read, use and lease only).
    /// </summary>
    public sealed class AccessGrant
    {
        /// <summary>The grant's id (unique; CogTransactionBuilder makes one when empty).</summary>
        public String GrantId { get; set; } = String.Empty;

        /// <summary>The resource. "*" means every resource of the sender (or, from an admin, every resource).</summary>
        public String ResourceId { get; set; } = String.Empty;

        /// <summary>The account given access.</summary>
        public String Grantee { get; set; } = String.Empty;

        /// <summary>read, use, lease, manage, admin (CogPermissions).</summary>
        public List<String> Permissions { get; set; } = new List<String>();

        /// <summary>When the grant stops working (none: never).</summary>
        public DateTimeOffset? ExpiresUtc { get; set; }

        /// <summary>Most the grantee may lease at once, by capacity unit (none: no limit beyond the free capacity).</summary>
        public Dictionary<String, Double> Quota { get; set; } = new Dictionary<String, Double>();

        /// <summary>A note (why, ticket number...).</summary>
        public String Note { get; set; } = String.Empty;
    }
}
