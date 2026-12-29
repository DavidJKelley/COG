// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using CogSdk.Crypto;

namespace CogSdk.Models
{
    /// <summary>
    /// A signed COG transaction. The signature covers SigningText: the type, sender, sender's public key, nonce, timestamp
    /// and the payload JSON exactly as sent, so nothing can be changed on the way. Id is the SHA-256 of SigningText.
    /// Build them with CogTransactionBuilder.
    /// </summary>
    public sealed class CogTransaction
    {
        /// <summary>SHA-256 hex of SigningText.</summary>
        public String Id { get; set; } = String.Empty;

        /// <summary>The transaction type (CogTransactionTypes).</summary>
        public String Type { get; set; } = String.Empty;

        /// <summary>Address of the account that signed it.</summary>
        public String Sender { get; set; } = String.Empty;

        /// <summary>The sender's public key, base64 SubjectPublicKeyInfo (must match Sender).</summary>
        public String SenderPublicKey { get; set; } = String.Empty;

        /// <summary>The sender's transaction counter: 1 for its first transaction, then one more each time. Stops replays.</summary>
        public Int64 Nonce { get; set; }

        /// <summary>When it was signed, Unix milliseconds.</summary>
        public Int64 TimestampMs { get; set; }

        /// <summary>The type's payload as JSON text.</summary>
        public String Payload { get; set; } = String.Empty;

        /// <summary>Base64 ECDSA signature of SigningText by the sender's key.</summary>
        public String Signature { get; set; } = String.Empty;

        /// <summary>The text that is hashed and signed.</summary>
        public String SigningText()
        {
            return "COG-TX/1\n" + Type + "\n" + Sender + "\n" + SenderPublicKey + "\n" + Nonce + "\n" + TimestampMs + "\n" + Payload;
        }

        /// <summary>The id SigningText gives.</summary>
        public String ComputeId()
        {
            return CogHash.Sha256Hex(SigningText());
        }

        /// <summary>True when the id, the address and the signature all check out (not whether the chain accepts it).</summary>
        public Boolean VerifySignature(out String? error)
        {
            error = null;
            if (!CogAddress.IsValid(Sender))
            {
                error = "The sender is not a COG address.";
            }
            else if (!CogAddress.Matches(Sender, SenderPublicKey))
            {
                error = "The sender's public key does not match the sender address.";
            }
            else if (!String.Equals(Id, ComputeId(), StringComparison.Ordinal))
            {
                error = "The transaction id does not match its contents.";
            }
            else if (!CogKeyPair.Verify(SenderPublicKey, SigningText(), Signature))
            {
                error = "The signature is not valid.";
            }
            return error == null;
        }

        /// <summary>Reads the payload as T.</summary>
        public T PayloadAs<T>()
        {
            return CogJson.Deserialize<T>(Payload);
        }
    }
}
