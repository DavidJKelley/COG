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

namespace CogSdk.Client
{
    /// <summary>An account's nonces: of its last confirmed transaction, and the one its next transaction must use.</summary>
    public sealed class CogNonceInfo
    {
        /// <summary>The account.</summary>
        public String Address { get; set; } = String.Empty;
        /// <summary>Nonce of the last confirmed transaction (0 for none).</summary>
        public Int64 Confirmed { get; set; }
        /// <summary>Nonce for the next transaction (after any pending ones).</summary>
        public Int64 Next { get; set; }
    }
}
