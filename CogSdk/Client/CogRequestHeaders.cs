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
    /// <summary>The HTTP headers of a COG-signed request.</summary>
    public static class CogRequestHeaders
    {
        /// <summary>The caller's address.</summary>
        public const String Address = "X-Cog-Address";
        /// <summary>The caller's public key (base64 SubjectPublicKeyInfo).</summary>
        public const String PublicKey = "X-Cog-PublicKey";
        /// <summary>When the request was signed, Unix milliseconds.</summary>
        public const String Timestamp = "X-Cog-Timestamp";
        /// <summary>A random value used once, so a captured request cannot be replayed.</summary>
        public const String Nonce = "X-Cog-Nonce";
        /// <summary>SHA-256 hex of the body.</summary>
        public const String ContentHash = "X-Cog-Content-SHA256";
        /// <summary>The signature of the request's signing text.</summary>
        public const String Signature = "X-Cog-Signature";
    }
}
