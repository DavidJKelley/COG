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

namespace CogSdk.Crypto
{
    /// <summary>The JSON shape of a COG key file (written by CogKeyPair.Save and "cog keygen").</summary>
    public sealed class CogKeyFile
    {
        /// <summary>The account address of the key.</summary>
        public String Address { get; set; } = String.Empty;

        /// <summary>A name for the key (who or what it belongs to).</summary>
        public String Name { get; set; } = String.Empty;

        /// <summary>The public key, base64 SubjectPublicKeyInfo.</summary>
        public String PublicKey { get; set; } = String.Empty;

        /// <summary>The private key, base64 PKCS#8, when the file is not password-protected. Keep the file private.</summary>
        public String PrivateKey { get; set; } = String.Empty;

        /// <summary>The private key, base64 encrypted PKCS#8 (AES-256, PBKDF2-SHA256), when the file is password-protected.</summary>
        public String EncryptedPrivateKey { get; set; } = String.Empty;

        /// <summary>When the key was created.</summary>
        public DateTimeOffset CreatedUtc { get; set; }
    }
}
