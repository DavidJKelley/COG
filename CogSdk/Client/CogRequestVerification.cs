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
    /// <summary>The result of checking a COG-signed request.</summary>
    public sealed class CogRequestVerification
    {
        /// <summary>Whether the request carried COG headers at all.</summary>
        public Boolean Signed { get; init; }
        /// <summary>Whether the signature checked out.</summary>
        public Boolean Valid { get; init; }
        /// <summary>The caller's address, when valid.</summary>
        public String Address { get; init; } = String.Empty;
        /// <summary>The caller's public key, when valid.</summary>
        public String PublicKey { get; init; } = String.Empty;
        /// <summary>Why it is not valid.</summary>
        public String Error { get; init; } = String.Empty;

        /// <summary>A request with no COG headers.</summary>
        public static CogRequestVerification Unsigned { get; } = new CogRequestVerification { Signed = false, Valid = false, Error = "The request is not signed." };

        /// <summary>A failed check.</summary>
        public static CogRequestVerification Fail(String error)
        {
            return new CogRequestVerification { Signed = true, Valid = false, Error = error };
        }
    }
}
