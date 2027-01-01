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
    /// <summary>Payload of account.register: the account's key and what it is.</summary>
    public sealed class AccountRegistration
    {
        /// <summary>The new account's public key (its address is derived from it). The sender's own key when it registers itself.</summary>
        public String PublicKey { get; set; } = String.Empty;

        /// <summary>A display name.</summary>
        public String Name { get; set; } = String.Empty;

        /// <summary>server, software, person or validator (CogAccountKinds).</summary>
        public String Kind { get; set; } = "software";

        /// <summary>What the account is for.</summary>
        public String Description { get; set; } = String.Empty;

        /// <summary>Free key/value data (owner, team, contact...).</summary>
        public Dictionary<String, String> Metadata { get; set; } = new Dictionary<String, String>();

        /// <summary>Make the account an admin (may grant on every resource, register accounts). Only a validator may set it.</summary>
        public Boolean Admin { get; set; }
    }
}
