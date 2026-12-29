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

namespace CogSdk.Transactions
{
    /// <summary>
    /// Builds and signs COG transactions with one account's key. Each call needs the account's next nonce: one more than the
    /// nonce of its last confirmed or pending transaction (CogClient.GetNextNonceAsync, or let CogClient's high-level calls
    /// do it). Example:
    /// <code>
    /// CogTransactionBuilder builder = new CogTransactionBuilder(key);
    /// CogTransaction transaction = builder.RegisterResource(nonce, new ResourceRegistration { ResourceId = "server:web-01", Kind = "server" });
    /// </code>
    /// </summary>
    public sealed class CogTransactionBuilder
    {
        private readonly CogKeyPair _key;
        private readonly Func<DateTimeOffset> _clock;

        /// <summary>Creates a builder that signs with the key (which must have its private key).</summary>
        public CogTransactionBuilder(CogKeyPair key, Func<DateTimeOffset>? clock = null)
        {
            _key = key ?? throw new ArgumentNullException(nameof(key));
            if (!key.HasPrivateKey)
            {
                throw new ArgumentException("The key must have its private key to sign transactions.", nameof(key));
            }
            _clock = clock ?? (() => DateTimeOffset.UtcNow);
        }

        /// <summary>The address transactions are sent from.</summary>
        public String Address => _key.Address;

        /// <summary>Builds and signs a transaction of any type from a payload object.</summary>
        public CogTransaction Build(String type, Int64 nonce, Object payload)
        {
            if (String.IsNullOrWhiteSpace(type))
            {
                throw new ArgumentException("A transaction type is required.", nameof(type));
            }
            ArgumentNullException.ThrowIfNull(payload);
            if (nonce < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(nonce), "Nonces start at 1.");
            }
            CogTransaction transaction = new CogTransaction
            {
                Type = type,
                Sender = _key.Address,
                SenderPublicKey = _key.PublicKey,
                Nonce = nonce,
                TimestampMs = _clock().ToUnixTimeMilliseconds(),
                Payload = CogJson.Serialize(payload, payload.GetType())
            };
            transaction.Id = transaction.ComputeId();
            transaction.Signature = _key.Sign(transaction.SigningText());
            return transaction;
        }

        /// <summary>account.register for this key itself.</summary>
        public CogTransaction RegisterSelf(Int64 nonce, String name, String kind = CogAccountKinds.Software, String description = "", Dictionary<String, String>? metadata = null)
        {
            return Build(CogTransactionTypes.AccountRegister, nonce, new AccountRegistration
            {
                PublicKey = _key.PublicKey,
                Name = name ?? String.Empty,
                Kind = kind,
                Description = description ?? String.Empty,
                Metadata = metadata ?? new Dictionary<String, String>()
            });
        }

        /// <summary>account.register for another key (validators and admins, or when registration is closed).</summary>
        public CogTransaction RegisterAccount(Int64 nonce, AccountRegistration registration)
        {
            return Build(CogTransactionTypes.AccountRegister, nonce, registration);
        }

        /// <summary>account.update.</summary>
        public CogTransaction UpdateAccount(Int64 nonce, AccountUpdate update)
        {
            if (String.IsNullOrWhiteSpace(update.Address))
            {
                update.Address = _key.Address;
            }
            return Build(CogTransactionTypes.AccountUpdate, nonce, update);
        }

        /// <summary>resource.register.</summary>
        public CogTransaction RegisterResource(Int64 nonce, ResourceRegistration registration)
        {
            return Build(CogTransactionTypes.ResourceRegister, nonce, registration);
        }

        /// <summary>resource.update.</summary>
        public CogTransaction UpdateResource(Int64 nonce, ResourceUpdate update)
        {
            return Build(CogTransactionTypes.ResourceUpdate, nonce, update);
        }

        /// <summary>resource.heartbeat.</summary>
        public CogTransaction Heartbeat(Int64 nonce, String resourceId, String status = CogResourceStatuses.Online, Dictionary<String, Double>? usage = null)
        {
            return Build(CogTransactionTypes.ResourceHeartbeat, nonce, new ResourceHeartbeat { ResourceId = resourceId, Status = status, Usage = usage ?? new Dictionary<String, Double>() });
        }

        /// <summary>resource.retire.</summary>
        public CogTransaction RetireResource(Int64 nonce, String resourceId, String reason = "")
        {
            return Build(CogTransactionTypes.ResourceRetire, nonce, new ResourceRetirement { ResourceId = resourceId, Reason = reason ?? String.Empty });
        }

        /// <summary>access.grant (makes a grant id when it has none).</summary>
        public CogTransaction Grant(Int64 nonce, AccessGrant grant)
        {
            if (String.IsNullOrWhiteSpace(grant.GrantId))
            {
                grant.GrantId = NewId("grant");
            }
            return Build(CogTransactionTypes.AccessGrant, nonce, grant);
        }

        /// <summary>access.revoke.</summary>
        public CogTransaction Revoke(Int64 nonce, String grantId, String reason = "")
        {
            return Build(CogTransactionTypes.AccessRevoke, nonce, new AccessRevocation { GrantId = grantId, Reason = reason ?? String.Empty });
        }

        /// <summary>lease.open (makes a lease id when it has none).</summary>
        public CogTransaction OpenLease(Int64 nonce, LeaseRequest lease)
        {
            if (String.IsNullOrWhiteSpace(lease.LeaseId))
            {
                lease.LeaseId = NewId("lease");
            }
            return Build(CogTransactionTypes.LeaseOpen, nonce, lease);
        }

        /// <summary>lease.release.</summary>
        public CogTransaction ReleaseLease(Int64 nonce, String leaseId)
        {
            return Build(CogTransactionTypes.LeaseRelease, nonce, new LeaseRelease { LeaseId = leaseId });
        }

        /// <summary>usage.report.</summary>
        public CogTransaction ReportUsage(Int64 nonce, UsageReport report)
        {
            return Build(CogTransactionTypes.UsageReport, nonce, report);
        }

        /// <summary>validator.add.</summary>
        public CogTransaction AddValidator(Int64 nonce, ValidatorChange change)
        {
            return Build(CogTransactionTypes.ValidatorAdd, nonce, change);
        }

        /// <summary>validator.remove.</summary>
        public CogTransaction RemoveValidator(Int64 nonce, String address)
        {
            return Build(CogTransactionTypes.ValidatorRemove, nonce, new ValidatorChange { Address = address });
        }

        /// <summary>instance.register.</summary>
        public CogTransaction RegisterInstance(Int64 nonce, InstanceRegistration registration)
        {
            return Build(CogTransactionTypes.InstanceRegister, nonce, registration);
        }

        /// <summary>instance.update.</summary>
        public CogTransaction UpdateInstance(Int64 nonce, InstanceUpdate update)
        {
            return Build(CogTransactionTypes.InstanceUpdate, nonce, update);
        }

        /// <summary>instance.revoke.</summary>
        public CogTransaction RevokeInstance(Int64 nonce, String instanceId, String reason = "")
        {
            return Build(CogTransactionTypes.InstanceRevoke, nonce, new InstanceRevocation { InstanceId = instanceId, Reason = reason ?? String.Empty });
        }

        /// <summary>A new unique id with a prefix, such as grant-3f2a...</summary>
        public static String NewId(String prefix)
        {
            return prefix + "-" + Guid.NewGuid().ToString("N").Substring(0, 16);
        }
    }
}
