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

namespace CogSdk.Payloads
{
    /// <summary>Payload of account.update. Null fields are left as they are.</summary>
    public sealed class AccountUpdate
    {
        /// <summary>The account to change (the sender's own, unless a validator or admin sends it).</summary>
        public String Address { get; set; } = String.Empty;

        /// <summary>New display name.</summary>
        public String? Name { get; set; }

        /// <summary>New description.</summary>
        public String? Description { get; set; }

        /// <summary>Metadata to set (an empty value removes the key).</summary>
        public Dictionary<String, String>? Metadata { get; set; }

        /// <summary>Make the account an admin or not. Validators only.</summary>
        public Boolean? Admin { get; set; }

        /// <summary>Disable (true) or re-enable (false) the account. A disabled account's transactions are refused. Validators and admins only.</summary>
        public Boolean? Disabled { get; set; }
    }
}
