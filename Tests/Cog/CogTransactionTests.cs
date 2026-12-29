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
using CogSdk.Models;
using CogSdk.Payloads;
using CogSdk.Transactions;

namespace CogTests
{
    /// <summary>
    /// Signed COG transactions and block headers: ids are the hash of what is signed, any change breaks the signature, a
    /// public key must match its sender address, payloads round-trip, and block hashes and Merkle roots cover the content.
    /// </summary>
    public sealed class CogTransactionTests : TestBase
    {
        /// <summary>Runs the transaction checks.</summary>
        protected override void Execute()
        {
            using CogKeyPair key = CogKeyPair.Create("owner");
            DateTimeOffset when = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
            CogTransactionBuilder builder = new CogTransactionBuilder(key, () => when);
            CogTransaction transaction = builder.RegisterResource(3, new ResourceRegistration
            {
                ResourceId = "server:web-01", Name = "Web 01", Kind = CogResourceKinds.Server,
                Capacity = new Dictionary<String, Double> { ["cores"] = 8, ["memoryGb"] = 32 }, Tags = new List<String> { "web" }
            });

            CheckEqual(CogTransactionTypes.ResourceRegister, transaction.Type, "Type set by the builder");
            CheckEqual(key.Address, transaction.Sender, "Sender is the key's address");
            CheckEqual(3L, transaction.Nonce, "Nonce as given");
            CheckEqual(when.ToUnixTimeMilliseconds(), transaction.TimestampMs, "Timestamp from the clock");
            CheckEqual(transaction.ComputeId(), transaction.Id, "Id = hash of the signed text");
            Check(transaction.SigningText().StartsWith("COG-TX/1\n" + CogTransactionTypes.ResourceRegister + "\n" + key.Address + "\n"), "The signed text starts with the version, type and sender");
            Check(transaction.VerifySignature(out String? error), "The signature verifies" + (error == null ? "" : ": " + error));
            ResourceRegistration payload = transaction.PayloadAs<ResourceRegistration>();
            Check(payload.ResourceId == "server:web-01" && payload.Capacity["cores"] == 8 && payload.Tags.Contains("web"), "The payload round-trips");

            CogTransaction changed = CogJson.Deserialize<CogTransaction>(CogJson.Serialize(transaction));
            changed.Payload = changed.Payload.Replace("\"cores\":8", "\"cores\":80");
            Check(!changed.VerifySignature(out _), "A changed payload breaks the signature");
            changed = CogJson.Deserialize<CogTransaction>(CogJson.Serialize(transaction));
            changed.Nonce = 4;
            Check(!changed.VerifySignature(out _), "A changed nonce breaks it");

            using CogKeyPair thief = CogKeyPair.Create();
            CogTransaction forged = CogJson.Deserialize<CogTransaction>(CogJson.Serialize(transaction));
            forged.SenderPublicKey = thief.PublicKey;
            forged.Signature = thief.Sign(forged.SigningText());
            Check(!forged.VerifySignature(out String? forgedError), "Another key cannot sign for the sender");
            Check(forgedError?.Contains("does not match") == true, "...because its public key does not match the address");

            CogTransaction other = new CogTransactionBuilder(key, () => when).Grant(4, new AccessGrant { GrantId = "grant-1", ResourceId = "server:web-01", Grantee = thief.Address, Permissions = new List<String> { "lease" } });
            Check(other.Id != transaction.Id, "Different transactions have different ids");
            Check(CogTransactionBuilder.NewId("lease").StartsWith("lease-") && CogTransactionBuilder.NewId("lease") != CogTransactionBuilder.NewId("lease"), "NewId: prefix and unique");

            CogBlock block = new CogBlock { Index = 1, PreviousHash = new String('0', 64), TimestampMs = when.ToUnixTimeMilliseconds(), Validator = key.Address, Transactions = new List<CogTransaction> { transaction, other } };
            block.MerkleRoot = block.ComputeMerkleRoot();
            block.Hash = block.ComputeHash();
            CheckEqual(CogHash.MerkleRoot(new[] { transaction.Id, other.Id }), block.MerkleRoot, "The Merkle root is over the transaction ids");
            Check(block.HeaderText().Contains(block.MerkleRoot) && block.HeaderText().StartsWith("COG-BLOCK/1"), "The header covers the Merkle root");
            block.Transactions.Reverse();
            Check(block.ComputeMerkleRoot() != block.MerkleRoot, "Reordering transactions changes the root");
            CheckEqual(when, block.Timestamp, "Block time from TimestampMs");

            Check(CogPermissions.Implies(CogPermissions.Manage, CogPermissions.Lease) && CogPermissions.Implies(CogPermissions.Lease, CogPermissions.Use), "manage implies lease implies use");
            Check(!CogPermissions.Implies(CogPermissions.Use, CogPermissions.Lease) && !CogPermissions.Implies(CogPermissions.Read, CogPermissions.Use), "use does not imply lease; read does not imply use");
            CheckThrows<InvalidDataException>(() => CogJson.Deserialize<CogTransaction>("{not json"), "Bad JSON is reported as InvalidDataException");
        }
    }
}
