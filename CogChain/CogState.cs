// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using System.Text.RegularExpressions;
using CogSdk.Crypto;
using CogSdk.Models;
using CogSdk.Payloads;

namespace CogChain
{
    /// <summary>
    /// The state of the chain after some blocks: accounts, resources, grants, leases, usage, instances and validators. Apply runs one
    /// transaction against the rules and changes the state, or throws CogValidationException and changes nothing.
    /// CogLedger keeps one for the confirmed chain and a copy (Clone) for the pending transactions. Not thread-safe:
    /// CogLedger locks around it.
    /// </summary>
    public sealed class CogState
    {
        #region Fields and construction

        /// <summary>Resource ids: lower-case letters and digits, then also '.', ':', '_', '-' and '/'.</summary>
        private static readonly Regex ResourceIdPattern = new Regex("^[a-z0-9][a-z0-9.:_/\\-]{0,127}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        /// <summary>Grant and lease ids.</summary>
        private static readonly Regex ItemIdPattern = new Regex("^[A-Za-z0-9][A-Za-z0-9.:_\\-]{0,127}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        /// <summary>Kinds and products: one lower-case word.</summary>
        private static readonly Regex KindPattern = new Regex("^[a-z][a-z0-9\\-]{0,31}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private readonly CogChainOptions _options;

        /// <summary>Creates an empty state; ApplyGenesis fills in the chain definition.</summary>
        public CogState(CogChainOptions options)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
        }

        /// <summary>The chain's id.</summary>
        public String ChainId { get; private set; } = String.Empty;

        /// <summary>Whether anyone may register an account.</summary>
        public Boolean OpenRegistration { get; private set; } = true;

        /// <summary>Accounts by address.</summary>
        public Dictionary<String, CogAccount> Accounts { get; private set; } = new Dictionary<String, CogAccount>(StringComparer.Ordinal);

        /// <summary>Resources by id.</summary>
        public Dictionary<String, CogResource> Resources { get; private set; } = new Dictionary<String, CogResource>(StringComparer.Ordinal);

        /// <summary>Grants by id.</summary>
        public Dictionary<String, CogGrant> Grants { get; private set; } = new Dictionary<String, CogGrant>(StringComparer.Ordinal);

        /// <summary>Leases by id.</summary>
        public Dictionary<String, CogLease> Leases { get; private set; } = new Dictionary<String, CogLease>(StringComparer.Ordinal);

        /// <summary>Usage reports, oldest first.</summary>
        public List<CogUsageRecord> Usage { get; private set; } = new List<CogUsageRecord>();

        /// <summary>Licensed instances by id.</summary>
        public Dictionary<String, CogInstance> Instances { get; private set; } = new Dictionary<String, CogInstance>(StringComparer.Ordinal);

        /// <summary>Validators by address, in the order they were added.</summary>
        public List<CogValidatorInfo> Validators { get; private set; } = new List<CogValidatorInfo>();

        /// <summary>Ids of every applied transaction.</summary>
        public HashSet<String> TransactionIds { get; private set; } = new HashSet<String>(StringComparer.Ordinal);

        #endregion

        #region Copying

        /// <summary>A deep copy (through JSON, so nothing is shared).</summary>
        public CogState Clone()
        {
            return new CogState(_options)
            {
                ChainId = ChainId,
                OpenRegistration = OpenRegistration,
                Accounts = Accounts.ToDictionary(entry => entry.Key, entry => Copy(entry.Value), StringComparer.Ordinal),
                Resources = Resources.ToDictionary(entry => entry.Key, entry => Copy(entry.Value), StringComparer.Ordinal),
                Grants = Grants.ToDictionary(entry => entry.Key, entry => Copy(entry.Value), StringComparer.Ordinal),
                Leases = Leases.ToDictionary(entry => entry.Key, entry => Copy(entry.Value), StringComparer.Ordinal),
                Usage = new List<CogUsageRecord>(Usage),
                Instances = Instances.ToDictionary(entry => entry.Key, entry => Copy(entry.Value), StringComparer.Ordinal),
                Validators = Validators.Select(Copy).ToList(),
                TransactionIds = new HashSet<String>(TransactionIds, StringComparer.Ordinal)
            };
        }

        /// <summary>Takes over every collection of another state (CogLedger, after checking a block on a copy).</summary>
        public void ApplySnapshot(CogState source)
        {
            ArgumentNullException.ThrowIfNull(source);
            ChainId = source.ChainId;
            OpenRegistration = source.OpenRegistration;
            Accounts = source.Accounts;
            Resources = source.Resources;
            Grants = source.Grants;
            Leases = source.Leases;
            Usage = source.Usage;
            Instances = source.Instances;
            Validators = source.Validators;
            TransactionIds = source.TransactionIds;
        }

        /// <summary>A deep copy of one object.</summary>
        public static T Copy<T>(T value)
        {
            return CogJson.Deserialize<T>(CogJson.Serialize(value));
        }

        #endregion

        #region Genesis and time

        /// <summary>Sets up the chain from its genesis block: id, registration rule, validators (as admin accounts).</summary>
        public void ApplyGenesis(CogBlock genesis)
        {
            ArgumentNullException.ThrowIfNull(genesis);
            CogGenesisData data = CogJson.Deserialize<CogGenesisData>(genesis.GenesisData ?? String.Empty);
            if (String.IsNullOrWhiteSpace(data.ChainId) || data.Validators.Count == 0)
            {
                throw new CogValidationException("The genesis block must name the chain and at least one validator.");
            }
            ChainId = data.ChainId;
            OpenRegistration = data.OpenRegistration;
            foreach (CogValidatorInfo validator in data.Validators)
            {
                if (!CogAddress.Matches(validator.Address, validator.PublicKey))
                {
                    throw new CogValidationException("Genesis validator " + validator.Address + " does not match its public key.");
                }
                AddValidator(validator, 0, genesis.Timestamp, "genesis");
            }
        }

        /// <summary>Ends the leases that ran out by the time (called before each block's transactions).</summary>
        public void ExpireLeases(DateTimeOffset now)
        {
            foreach (CogLease lease in Leases.Values.Where(lease => lease.Status == CogLeaseStatuses.Active && lease.ExpiresUtc <= now).ToList())
            {
                EndLease(lease, CogLeaseStatuses.Expired, lease.ExpiresUtc);
            }
        }

        #endregion

        #region Applying transactions

        /// <summary>
        /// Checks the transaction against every rule and applies it as part of a block at the time. Throws
        /// CogValidationException (and changes nothing) when it breaks a rule.
        /// </summary>
        public void Apply(CogTransaction transaction, Int64 blockIndex, DateTimeOffset blockTime)
        {
            ArgumentNullException.ThrowIfNull(transaction);
            if (!transaction.VerifySignature(out String? signatureError))
            {
                throw new CogValidationException(signatureError!);
            }
            if (TransactionIds.Contains(transaction.Id))
            {
                throw new CogValidationException("The transaction is already on the chain.");
            }
            if (transaction.Payload.Length > _options.MaxPayloadLength)
            {
                throw new CogValidationException("The payload is larger than " + _options.MaxPayloadLength + " characters.");
            }
            Int64 blockMs = blockTime.ToUnixTimeMilliseconds();
            if (transaction.TimestampMs > blockMs + _options.MaxClockSkewSeconds * 1000L)
            {
                throw new CogValidationException("The transaction is stamped in the future.");
            }
            if (transaction.TimestampMs < blockMs - _options.TransactionMaxAgeHours * 3_600_000L)
            {
                throw new CogValidationException("The transaction is too old.");
            }

            // The sender: registered and enabled, with the next nonce. Only a self-registration may come from an unknown address.
            Accounts.TryGetValue(transaction.Sender, out CogAccount? sender);
            Boolean selfRegistration = transaction.Type == CogTransactionTypes.AccountRegister && sender == null;
            if (sender == null && !selfRegistration)
            {
                throw new CogValidationException("The sender " + transaction.Sender + " is not a registered account.");
            }
            if (sender != null && sender.Disabled)
            {
                throw new CogValidationException("The sender's account is disabled.");
            }
            Int64 expectedNonce = (sender?.Nonce ?? 0) + 1;
            if (transaction.Nonce != expectedNonce)
            {
                throw new CogValidationException($"Wrong nonce {transaction.Nonce}: the sender's next nonce is {expectedNonce}.");
            }

            ApplyContext context = new ApplyContext(transaction, sender, blockIndex, blockTime);
            switch (transaction.Type)
            {
                case CogTransactionTypes.AccountRegister: ApplyAccountRegister(context); break;
                case CogTransactionTypes.AccountUpdate: ApplyAccountUpdate(context); break;
                case CogTransactionTypes.ResourceRegister: ApplyResourceRegister(context); break;
                case CogTransactionTypes.ResourceUpdate: ApplyResourceUpdate(context); break;
                case CogTransactionTypes.ResourceHeartbeat: ApplyHeartbeat(context); break;
                case CogTransactionTypes.ResourceRetire: ApplyRetire(context); break;
                case CogTransactionTypes.AccessGrant: ApplyGrant(context); break;
                case CogTransactionTypes.AccessRevoke: ApplyRevoke(context); break;
                case CogTransactionTypes.LeaseOpen: ApplyLeaseOpen(context); break;
                case CogTransactionTypes.LeaseRelease: ApplyLeaseRelease(context); break;
                case CogTransactionTypes.UsageReport: ApplyUsageReport(context); break;
                case CogTransactionTypes.ValidatorAdd: ApplyValidatorAdd(context); break;
                case CogTransactionTypes.ValidatorRemove: ApplyValidatorRemove(context); break;
                case CogTransactionTypes.InstanceRegister: ApplyInstanceRegister(context); break;
                case CogTransactionTypes.InstanceUpdate: ApplyInstanceUpdate(context); break;
                case CogTransactionTypes.InstanceRevoke: ApplyInstanceRevoke(context); break;
                default: throw new CogValidationException("Unknown transaction type: " + transaction.Type);
            }

            // The sender (now registered in every case) used its nonce.
            Accounts[transaction.Sender].Nonce = transaction.Nonce;
            TransactionIds.Add(transaction.Id);
        }

        /// <summary>What every rule needs to know about the transaction being applied.</summary>
        private sealed record ApplyContext(CogTransaction Transaction, CogAccount? Sender, Int64 Block, DateTimeOffset Time)
        {
            /// <summary>The sender's address.</summary>
            public String Address => Transaction.Sender;

            /// <summary>Whether the sender is a validator.</summary>
            public Boolean IsValidator => Sender?.Validator == true;

            /// <summary>Whether the sender is an admin (validators are admins).</summary>
            public Boolean IsAdmin => Sender?.Admin == true || Sender?.Validator == true;

            /// <summary>The payload as T, with a clear error when it does not parse.</summary>
            public T Payload<T>()
            {
                try
                {
                    return Transaction.PayloadAs<T>();
                }
                catch (InvalidDataException exception)
                {
                    throw new CogValidationException("The payload is not a valid " + typeof(T).Name + ": " + exception.Message);
                }
            }
        }

        #endregion

        #region Accounts

        /// <summary>account.register.</summary>
        private void ApplyAccountRegister(ApplyContext context)
        {
            AccountRegistration registration = context.Payload<AccountRegistration>();
            String address;
            try
            {
                address = CogAddress.FromPublicKey(registration.PublicKey);
            }
            catch (FormatException)
            {
                throw new CogValidationException("The registration's public key is not base64.");
            }
            if (Accounts.ContainsKey(address))
            {
                throw new CogValidationException("The account " + address + " is already registered.");
            }
            Boolean self = address == context.Address;
            if (context.Sender == null)
            {
                if (!self)
                {
                    throw new CogValidationException("An unregistered sender may only register its own key.");
                }
                if (!OpenRegistration)
                {
                    throw new CogValidationException("Registration is closed on this chain: a validator or an admin must register the account.");
                }
            }
            else if (!context.IsAdmin)
            {
                throw new CogValidationException("Only validators and admins may register other accounts.");
            }
            if (registration.Admin && !context.IsValidator)
            {
                throw new CogValidationException("Only a validator may register an admin.");
            }
            String kind = Normalize(registration.Kind, CogAccountKinds.Software);
            if (!CogAccountKinds.All.Contains(kind))
            {
                throw new CogValidationException("Unknown account kind: " + kind);
            }
            if (kind == CogAccountKinds.Validator)
            {
                throw new CogValidationException("Validators are added with validator.add.");
            }
            Accounts[address] = new CogAccount
            {
                Address = address,
                PublicKey = registration.PublicKey.Trim(),
                Name = Limit(registration.Name, 200),
                Kind = kind,
                Description = Limit(registration.Description, 2000),
                Metadata = new Dictionary<String, String>(registration.Metadata ?? new Dictionary<String, String>()),
                Admin = registration.Admin,
                RegisteredBlock = context.Block,
                RegisteredUtc = context.Time,
                RegisteredBy = context.Address
            };
        }

        /// <summary>account.update.</summary>
        private void ApplyAccountUpdate(ApplyContext context)
        {
            AccountUpdate update = context.Payload<AccountUpdate>();
            String target = String.IsNullOrWhiteSpace(update.Address) ? context.Address : update.Address.Trim();
            if (!Accounts.TryGetValue(target, out CogAccount? account))
            {
                throw new CogValidationException("Unknown account: " + target);
            }
            if (target != context.Address && !context.IsAdmin)
            {
                throw new CogValidationException("Only the account itself, an admin or a validator may change an account.");
            }
            if (update.Admin != null && !context.IsValidator)
            {
                throw new CogValidationException("Only a validator may make an account an admin or take that away.");
            }
            if (update.Disabled != null)
            {
                if (!context.IsAdmin)
                {
                    throw new CogValidationException("Only an admin or a validator may disable an account.");
                }
                if (account.Validator && update.Disabled == true)
                {
                    throw new CogValidationException("A validator cannot be disabled; remove it with validator.remove first.");
                }
            }
            if (update.Name != null) account.Name = Limit(update.Name, 200);
            if (update.Description != null) account.Description = Limit(update.Description, 2000);
            if (update.Metadata != null)
            {
                foreach (KeyValuePair<String, String> entry in update.Metadata)
                {
                    if (String.IsNullOrEmpty(entry.Value)) account.Metadata.Remove(entry.Key);
                    else account.Metadata[entry.Key] = entry.Value;
                }
            }
            if (update.Admin != null) account.Admin = update.Admin.Value;
            if (update.Disabled != null) account.Disabled = update.Disabled.Value;
        }

        #endregion

        #region Resources

        /// <summary>resource.register.</summary>
        private void ApplyResourceRegister(ApplyContext context)
        {
            ResourceRegistration registration = context.Payload<ResourceRegistration>();
            String id = (registration.ResourceId ?? String.Empty).Trim();
            if (!ResourceIdPattern.IsMatch(id))
            {
                throw new CogValidationException("Invalid resource id \"" + id + "\": use lower-case letters, digits and . : _ - / (up to 128).");
            }
            if (Resources.ContainsKey(id))
            {
                throw new CogValidationException("The resource " + id + " is already registered.");
            }
            String kind = Normalize(registration.Kind, CogResourceKinds.Server);
            if (!KindPattern.IsMatch(kind))
            {
                throw new CogValidationException("Invalid resource kind: " + kind);
            }
            String parent = (registration.ParentResourceId ?? String.Empty).Trim();
            if (parent.Length > 0)
            {
                if (!Resources.TryGetValue(parent, out CogResource? parentResource) || parentResource.Status == CogResourceStatuses.Retired)
                {
                    throw new CogValidationException("Unknown or retired parent resource: " + parent);
                }
                RequirePermission(context, parentResource, CogPermissions.Manage, "add resources to");
            }
            Resources[id] = new CogResource
            {
                ResourceId = id,
                Owner = context.Address,
                Name = Limit(String.IsNullOrWhiteSpace(registration.Name) ? id : registration.Name, 200),
                Kind = kind,
                Description = Limit(registration.Description, 4000),
                Endpoint = Limit(registration.Endpoint, 2000).Trim(),
                Capacity = CheckAmounts(registration.Capacity, "capacity", allowZero: true),
                Attributes = new Dictionary<String, String>(registration.Attributes ?? new Dictionary<String, String>()),
                Tags = CleanTags(registration.Tags),
                Visibility = CheckVisibility(registration.Visibility),
                Status = CheckStatus(registration.Status),
                ParentResourceId = parent,
                RegisteredBlock = context.Block,
                UpdatedBlock = context.Block,
                RegisteredUtc = context.Time
            };
        }

        /// <summary>resource.update.</summary>
        private void ApplyResourceUpdate(ApplyContext context)
        {
            ResourceUpdate update = context.Payload<ResourceUpdate>();
            CogResource resource = LiveResource(update.ResourceId);
            RequirePermission(context, resource, update.Owner != null ? CogPermissions.Admin : CogPermissions.Manage, "change");
            if (update.Owner != null)
            {
                if (!Accounts.ContainsKey(update.Owner))
                {
                    throw new CogValidationException("The new owner is not a registered account: " + update.Owner);
                }
                resource.Owner = update.Owner;
            }
            if (update.Name != null) resource.Name = Limit(update.Name, 200);
            if (update.Description != null) resource.Description = Limit(update.Description, 4000);
            if (update.Endpoint != null) resource.Endpoint = Limit(update.Endpoint, 2000).Trim();
            if (update.Capacity != null) resource.Capacity = CheckAmounts(update.Capacity, "capacity", allowZero: true);
            if (update.Attributes != null) resource.Attributes = new Dictionary<String, String>(update.Attributes);
            if (update.Tags != null) resource.Tags = CleanTags(update.Tags);
            if (update.Visibility != null) resource.Visibility = CheckVisibility(update.Visibility);
            if (update.Status != null) resource.Status = CheckStatus(update.Status);
            resource.UpdatedBlock = context.Block;
        }

        /// <summary>resource.heartbeat.</summary>
        private void ApplyHeartbeat(ApplyContext context)
        {
            ResourceHeartbeat heartbeat = context.Payload<ResourceHeartbeat>();
            CogResource resource = LiveResource(heartbeat.ResourceId);
            RequirePermission(context, resource, CogPermissions.Manage, "send heartbeats for");
            resource.Status = CheckStatus(heartbeat.Status);
            resource.Usage = CheckAmounts(heartbeat.Usage, "usage", allowZero: true);
            resource.LastHeartbeatUtc = context.Time;
            resource.UpdatedBlock = context.Block;
        }

        /// <summary>resource.retire.</summary>
        private void ApplyRetire(ApplyContext context)
        {
            ResourceRetirement retirement = context.Payload<ResourceRetirement>();
            CogResource resource = LiveResource(retirement.ResourceId);
            RequirePermission(context, resource, CogPermissions.Admin, "retire");
            if (Resources.Values.Any(child => child.ParentResourceId == resource.ResourceId && child.Status != CogResourceStatuses.Retired))
            {
                throw new CogValidationException("Retire the resources that are part of " + resource.ResourceId + " first.");
            }
            resource.Status = CogResourceStatuses.Retired;
            resource.Attributes["retiredReason"] = Limit(retirement.Reason, 500);
            resource.UpdatedBlock = context.Block;
            foreach (CogLease lease in Leases.Values.Where(lease => lease.ResourceId == resource.ResourceId && lease.Status == CogLeaseStatuses.Active).ToList())
            {
                EndLease(lease, CogLeaseStatuses.Ended, context.Time);
            }
        }

        #endregion

        #region Access

        /// <summary>access.grant.</summary>
        private void ApplyGrant(ApplyContext context)
        {
            AccessGrant grant = context.Payload<AccessGrant>();
            String grantId = (grant.GrantId ?? String.Empty).Trim();
            if (!ItemIdPattern.IsMatch(grantId))
            {
                throw new CogValidationException("Invalid grant id: " + grantId);
            }
            if (Grants.ContainsKey(grantId))
            {
                throw new CogValidationException("The grant " + grantId + " already exists.");
            }
            if (!Accounts.TryGetValue(grant.Grantee ?? String.Empty, out CogAccount? grantee))
            {
                throw new CogValidationException("The grantee is not a registered account: " + grant.Grantee);
            }
            List<String> permissions = (grant.Permissions ?? new List<String>()).Select(permission => Normalize(permission, String.Empty)).Distinct().ToList();
            if (permissions.Count == 0 || permissions.Any(permission => !CogPermissions.IsKnown(permission)))
            {
                throw new CogValidationException("A grant needs one or more of: " + String.Join(", ", CogPermissions.All) + ".");
            }
            if (grant.ExpiresUtc != null && grant.ExpiresUtc <= context.Time)
            {
                throw new CogValidationException("The grant would already have expired.");
            }
            Boolean strong = permissions.Contains(CogPermissions.Manage) || permissions.Contains(CogPermissions.Admin);
            String resourceId = (grant.ResourceId ?? String.Empty).Trim();
            if (resourceId == "*")
            {
                // Every resource of the grantor; owners grant on their own, admins on everything.
                Boolean ownsSomething = Resources.Values.Any(resource => resource.Owner == context.Address);
                if (!ownsSomething && !context.IsAdmin)
                {
                    throw new CogValidationException("A \"*\" grant covers the sender's own resources, and the sender owns none.");
                }
            }
            else
            {
                CogResource resource = LiveResource(resourceId);
                RequirePermission(context, resource, strong ? CogPermissions.Admin : CogPermissions.Manage, "grant access to");
            }
            Grants[grantId] = new CogGrant
            {
                GrantId = grantId,
                ResourceId = resourceId,
                Grantor = context.Address,
                Grantee = grantee.Address,
                Permissions = permissions,
                ExpiresUtc = grant.ExpiresUtc,
                Quota = CheckAmounts(grant.Quota, "quota", allowZero: true),
                Note = Limit(grant.Note, 1000),
                GrantedBlock = context.Block,
                GrantedUtc = context.Time
            };
        }

        /// <summary>access.revoke.</summary>
        private void ApplyRevoke(ApplyContext context)
        {
            AccessRevocation revocation = context.Payload<AccessRevocation>();
            if (!Grants.TryGetValue(revocation.GrantId ?? String.Empty, out CogGrant? grant))
            {
                throw new CogValidationException("Unknown grant: " + revocation.GrantId);
            }
            if (grant.Revoked)
            {
                throw new CogValidationException("The grant is already revoked.");
            }
            Boolean allowed = grant.Grantor == context.Address || context.IsAdmin
                || (grant.ResourceId != "*" && Resources.TryGetValue(grant.ResourceId, out CogResource? resource) && Decide(resource, context.Address, CogPermissions.Admin, context.Time).Allowed);
            if (!allowed)
            {
                throw new CogValidationException("Only the grantor, the resource's owner or an admin may revoke the grant.");
            }
            grant.Revoked = true;
            grant.RevokedReason = Limit(revocation.Reason, 500);
        }

        #endregion

        #region Leases and usage

        /// <summary>lease.open.</summary>
        private void ApplyLeaseOpen(ApplyContext context)
        {
            LeaseRequest request = context.Payload<LeaseRequest>();
            String leaseId = (request.LeaseId ?? String.Empty).Trim();
            if (!ItemIdPattern.IsMatch(leaseId))
            {
                throw new CogValidationException("Invalid lease id: " + leaseId);
            }
            if (Leases.ContainsKey(leaseId))
            {
                throw new CogValidationException("The lease " + leaseId + " already exists.");
            }
            CogResource resource = LiveResource(request.ResourceId);
            if (resource.Status != CogResourceStatuses.Online && resource.Status != CogResourceStatuses.Degraded)
            {
                throw new CogValidationException("The resource is " + resource.Status + " and cannot be leased.");
            }
            CogAccessDecision decision = Decide(resource, context.Address, CogPermissions.Lease, context.Time);
            if (!decision.Allowed)
            {
                throw new CogValidationException("The sender may not lease " + resource.ResourceId + " (" + decision.Reason + ").");
            }
            if (request.DurationSeconds < 1 || request.DurationSeconds > 31L * 24 * 3600)
            {
                throw new CogValidationException("A lease lasts from 1 second to 31 days.");
            }
            Dictionary<String, Double> amounts = CheckAmounts(request.Amounts, "amounts", allowZero: false);
            List<CogLease> active = Leases.Values.Where(lease => lease.ResourceId == resource.ResourceId && lease.Status == CogLeaseStatuses.Active).ToList();
            if (resource.ExclusivelyLeased)
            {
                throw new CogValidationException("The whole resource is leased by someone else.");
            }
            if (amounts.Count == 0)
            {
                if (active.Count > 0)
                {
                    throw new CogValidationException("The whole resource cannot be leased while other leases are open.");
                }
            }
            else
            {
                foreach (KeyValuePair<String, Double> amount in amounts)
                {
                    Double? free = resource.Free(amount.Key);
                    if (free == null)
                    {
                        throw new CogValidationException($"The resource has no \"{amount.Key}\" capacity.");
                    }
                    if (amount.Value > free.Value + 1e-9)
                    {
                        throw new CogValidationException($"Only {free.Value:0.###} {amount.Key} is free on {resource.ResourceId}.");
                    }
                }
            }

            // The grant's quota limits what one grantee holds at once through it.
            if (decision.GrantId.Length > 0 && Grants.TryGetValue(decision.GrantId, out CogGrant? grant) && grant.Quota.Count > 0)
            {
                if (amounts.Count == 0)
                {
                    throw new CogValidationException("A grant with a quota does not allow leasing the whole resource.");
                }
                foreach (KeyValuePair<String, Double> quota in grant.Quota)
                {
                    Double held = active.Where(lease => lease.GrantId == grant.GrantId && lease.Holder == context.Address)
                        .Sum(lease => lease.Amounts.TryGetValue(quota.Key, out Double value) ? value : 0);
                    Double wanted = amounts.TryGetValue(quota.Key, out Double requested) ? requested : 0;
                    if (held + wanted > quota.Value + 1e-9)
                    {
                        throw new CogValidationException($"The grant's quota allows {quota.Value:0.###} {quota.Key} at once; {held:0.###} is already leased.");
                    }
                }
            }

            CogLease created = new CogLease
            {
                LeaseId = leaseId,
                ResourceId = resource.ResourceId,
                Holder = context.Address,
                Amounts = amounts,
                Purpose = Limit(request.Purpose, 500),
                Status = CogLeaseStatuses.Active,
                StartUtc = context.Time,
                ExpiresUtc = context.Time.AddSeconds(request.DurationSeconds),
                OpenedBlock = context.Block,
                GrantId = decision.GrantId
            };
            Leases[leaseId] = created;
            if (amounts.Count == 0)
            {
                resource.ExclusivelyLeased = true;
            }
            foreach (KeyValuePair<String, Double> amount in amounts)
            {
                resource.Leased[amount.Key] = (resource.Leased.TryGetValue(amount.Key, out Double leased) ? leased : 0) + amount.Value;
            }
        }

        /// <summary>lease.release.</summary>
        private void ApplyLeaseRelease(ApplyContext context)
        {
            LeaseRelease release = context.Payload<LeaseRelease>();
            if (!Leases.TryGetValue(release.LeaseId ?? String.Empty, out CogLease? lease))
            {
                throw new CogValidationException("Unknown lease: " + release.LeaseId);
            }
            if (lease.Status != CogLeaseStatuses.Active)
            {
                throw new CogValidationException("The lease is " + lease.Status + ".");
            }
            if (lease.Holder != context.Address)
            {
                CogResource resource = Resources[lease.ResourceId];
                RequirePermission(context, resource, CogPermissions.Manage, "release other people's leases on");
            }
            EndLease(lease, CogLeaseStatuses.Released, context.Time);
        }

        /// <summary>usage.report.</summary>
        private void ApplyUsageReport(ApplyContext context)
        {
            UsageReport report = context.Payload<UsageReport>();
            if (!Resources.TryGetValue(report.ResourceId ?? String.Empty, out CogResource? resource))
            {
                throw new CogValidationException("Unknown resource: " + report.ResourceId);
            }
            String consumer = String.IsNullOrWhiteSpace(report.Consumer) ? context.Address : report.Consumer.Trim();
            String leaseId = (report.LeaseId ?? String.Empty).Trim();
            Boolean manager = Decide(resource, context.Address, CogPermissions.Manage, context.Time).Allowed;
            if (leaseId.Length > 0)
            {
                if (!Leases.TryGetValue(leaseId, out CogLease? lease) || lease.ResourceId != resource.ResourceId)
                {
                    throw new CogValidationException("Unknown lease on this resource: " + leaseId);
                }
                if (lease.Holder != context.Address && !manager)
                {
                    throw new CogValidationException("Only the lease's holder or a manager of the resource may report its usage.");
                }
            }
            else if (!manager && !(consumer == context.Address && Decide(resource, context.Address, CogPermissions.Use, context.Time).Allowed))
            {
                throw new CogValidationException("Only a manager of the resource, or someone who may use it reporting their own use, may report usage.");
            }
            if (report.PeriodEndUtc < report.PeriodStartUtc)
            {
                throw new CogValidationException("The usage period ends before it starts.");
            }
            Usage.Add(new CogUsageRecord
            {
                TransactionId = context.Transaction.Id,
                ResourceId = resource.ResourceId,
                LeaseId = leaseId,
                Consumer = consumer,
                ReportedBy = context.Address,
                Usage = CheckAmounts(report.Usage, "usage", allowZero: true),
                PeriodStartUtc = report.PeriodStartUtc,
                PeriodEndUtc = report.PeriodEndUtc,
                Block = context.Block
            });
        }

        /// <summary>Ends a lease and frees what it held.</summary>
        private void EndLease(CogLease lease, String status, DateTimeOffset when)
        {
            lease.Status = status;
            lease.EndedUtc = when;
            if (!Resources.TryGetValue(lease.ResourceId, out CogResource? resource))
            {
                return;
            }
            if (lease.Amounts.Count == 0)
            {
                resource.ExclusivelyLeased = false;
            }
            foreach (KeyValuePair<String, Double> amount in lease.Amounts)
            {
                Double left = (resource.Leased.TryGetValue(amount.Key, out Double leased) ? leased : 0) - amount.Value;
                if (left <= 1e-9) resource.Leased.Remove(amount.Key);
                else resource.Leased[amount.Key] = left;
            }
        }

        #endregion

        #region Instances and licenses

        /// <summary>instance.register.</summary>
        private void ApplyInstanceRegister(ApplyContext context)
        {
            RequireAdmin(context, "register instances");
            InstanceRegistration registration = context.Payload<InstanceRegistration>();
            String id = (registration.InstanceId ?? String.Empty).Trim();
            if (!CogLicenseKey.IsValidInstanceId(id))
            {
                throw new CogValidationException("Invalid instance id \"" + id + "\": use lower-case letters, digits, . and - (up to 64).");
            }
            if (Instances.ContainsKey(id))
            {
                throw new CogValidationException("The instance " + id + " is already registered.");
            }
            String product = Normalize(registration.Product, CogInstance.IcomProduct);
            if (!KindPattern.IsMatch(product))
            {
                throw new CogValidationException("Invalid product: " + product);
            }
            if (registration.ExpiresUtc != null && registration.ExpiresUtc <= context.Time)
            {
                throw new CogValidationException("The license would already have expired.");
            }
            Instances[id] = new CogInstance
            {
                InstanceId = id,
                Product = product,
                Name = Limit(String.IsNullOrWhiteSpace(registration.Name) ? id : registration.Name, 200),
                Licensee = Limit(registration.Licensee, 200),
                LicensePublicKey = (registration.LicensePublicKey ?? String.Empty).Trim(),
                LicenseAddress = CheckLicenseKey(registration.LicensePublicKey),
                ExpiresUtc = registration.ExpiresUtc,
                RegisteredBy = context.Address,
                RegisteredBlock = context.Block,
                UpdatedBlock = context.Block,
                RegisteredUtc = context.Time
            };
        }

        /// <summary>instance.update.</summary>
        private void ApplyInstanceUpdate(ApplyContext context)
        {
            RequireAdmin(context, "change instances");
            InstanceUpdate update = context.Payload<InstanceUpdate>();
            CogInstance instance = LiveInstance(update.InstanceId);

            // Everything is checked before anything changes.
            if (update.ExpiresUtc != null && update.NeverExpires == true)
            {
                throw new CogValidationException("Give a new end of the license or say that it never expires, not both.");
            }
            if (update.ExpiresUtc != null && update.ExpiresUtc <= context.Time)
            {
                throw new CogValidationException("The license would already have expired; suspend or revoke it instead.");
            }
            String? status = update.Status == null ? null : Normalize(update.Status, String.Empty);
            if (status != null && !CogInstanceStatuses.Settable.Contains(status))
            {
                throw new CogValidationException("An instance's status must be one of: " + String.Join(", ", CogInstanceStatuses.Settable) + " (revoke with instance.revoke).");
            }
            String? address = update.LicensePublicKey == null ? null : CheckLicenseKey(update.LicensePublicKey);

            if (update.Name != null) instance.Name = Limit(update.Name, 200);
            if (update.Licensee != null) instance.Licensee = Limit(update.Licensee, 200);
            if (update.ExpiresUtc != null) instance.ExpiresUtc = update.ExpiresUtc;
            if (update.NeverExpires == true) instance.ExpiresUtc = null;
            if (address != null)
            {
                instance.LicensePublicKey = update.LicensePublicKey!.Trim();
                instance.LicenseAddress = address;
            }
            if (status != null)
            {
                instance.Status = status;
                instance.StatusReason = Limit(update.Reason, 500);
            }
            instance.UpdatedBlock = context.Block;
        }

        /// <summary>instance.revoke.</summary>
        private void ApplyInstanceRevoke(ApplyContext context)
        {
            RequireAdmin(context, "revoke instances");
            InstanceRevocation revocation = context.Payload<InstanceRevocation>();
            CogInstance instance = LiveInstance(revocation.InstanceId);
            instance.Status = CogInstanceStatuses.Revoked;
            instance.StatusReason = Limit(revocation.Reason, 500);
            instance.UpdatedBlock = context.Block;
        }

        /// <summary>Whether the license key with this address is good for the product at a time, and why.</summary>
        public CogLicenseDecision DecideLicense(String address, String product, DateTimeOffset now)
        {
            CogLicenseDecision decision = new CogLicenseDecision { Product = Normalize(product, CogInstance.IcomProduct), ChainId = ChainId };
            CogInstance? instance = Instances.Values.FirstOrDefault(item => item.LicenseAddress == address);
            if (instance == null)
            {
                decision.Reason = "unknown-license";
                return decision;
            }
            decision.InstanceId = instance.InstanceId;
            decision.ExpiresUtc = instance.ExpiresUtc;
            if (instance.Product != decision.Product) decision.Reason = "wrong-product";
            else if (instance.Status != CogInstanceStatuses.Active) decision.Reason = instance.Status;
            else if (instance.ExpiresUtc != null && instance.ExpiresUtc <= now) decision.Reason = "expired";
            else
            {
                decision.Valid = true;
                decision.Reason = "valid";
            }
            return decision;
        }

        /// <summary>An instance that exists and is not revoked.</summary>
        private CogInstance LiveInstance(String? instanceId)
        {
            if (!Instances.TryGetValue((instanceId ?? String.Empty).Trim(), out CogInstance? instance))
            {
                throw new CogValidationException("Unknown instance: " + instanceId);
            }
            if (instance.Status == CogInstanceStatuses.Revoked)
            {
                throw new CogValidationException("The instance " + instance.InstanceId + " is revoked.");
            }
            return instance;
        }

        /// <summary>The address of a license's public key; a rule error when it is no usable key, or already in use for something else.</summary>
        private String CheckLicenseKey(String? publicKey)
        {
            String address;
            try
            {
                using CogKeyPair key = CogKeyPair.FromPublicKey(publicKey ?? String.Empty);
                address = CogAddress.FromPublicKey(publicKey!);
            }
            catch (Exception exception) when (exception is FormatException || exception is ArgumentException || exception is System.Security.Cryptography.CryptographicException)
            {
                throw new CogValidationException("The license's public key is not a COG public key.");
            }
            if (Instances.Values.Any(instance => instance.LicenseAddress == address))
            {
                throw new CogValidationException("That license key already belongs to an instance.");
            }
            if (Accounts.ContainsKey(address))
            {
                throw new CogValidationException("That key is an account's key; a license needs a key of its own.");
            }
            return address;
        }

        /// <summary>Throws unless the sender is an admin or a validator.</summary>
        private static void RequireAdmin(ApplyContext context, String action)
        {
            if (!context.IsAdmin)
            {
                throw new CogValidationException("Only validators and admins may " + action + ".");
            }
        }

        #endregion

        #region Validators

        /// <summary>validator.add.</summary>
        private void ApplyValidatorAdd(ApplyContext context)
        {
            if (!context.IsValidator)
            {
                throw new CogValidationException("Only a validator may add validators.");
            }
            ValidatorChange change = context.Payload<ValidatorChange>();
            if (!CogAddress.Matches(change.Address ?? String.Empty, change.PublicKey ?? String.Empty))
            {
                throw new CogValidationException("The validator's address does not match its public key.");
            }
            if (Validators.Any(validator => validator.Address == change.Address))
            {
                throw new CogValidationException("Already a validator: " + change.Address);
            }
            AddValidator(new CogValidatorInfo { Address = change.Address!, PublicKey = change.PublicKey!, Name = Limit(change.Name, 200), Url = Limit(change.Url, 500) }, context.Block, context.Time, context.Address);
        }

        /// <summary>validator.remove.</summary>
        private void ApplyValidatorRemove(ApplyContext context)
        {
            if (!context.IsValidator)
            {
                throw new CogValidationException("Only a validator may remove validators.");
            }
            ValidatorChange change = context.Payload<ValidatorChange>();
            CogValidatorInfo? validator = Validators.FirstOrDefault(item => item.Address == change.Address);
            if (validator == null)
            {
                throw new CogValidationException("Not a validator: " + change.Address);
            }
            if (Validators.Count == 1)
            {
                throw new CogValidationException("The last validator cannot be removed.");
            }
            Validators.Remove(validator);
            if (Accounts.TryGetValue(validator.Address, out CogAccount? account))
            {
                account.Validator = false;
            }
        }

        /// <summary>Adds a validator and its (admin) account.</summary>
        private void AddValidator(CogValidatorInfo validator, Int64 block, DateTimeOffset when, String by)
        {
            Validators.Add(Copy(validator));
            if (!Accounts.TryGetValue(validator.Address, out CogAccount? account))
            {
                account = new CogAccount
                {
                    Address = validator.Address,
                    PublicKey = validator.PublicKey,
                    Name = String.IsNullOrWhiteSpace(validator.Name) ? "validator" : validator.Name,
                    Kind = CogAccountKinds.Validator,
                    RegisteredBlock = block,
                    RegisteredUtc = when,
                    RegisteredBy = by
                };
                Accounts[validator.Address] = account;
            }
            account.Validator = true;
            account.Admin = true;
            account.Disabled = false;
        }

        #endregion

        #region Access decisions

        /// <summary>Whether an account may do something with a resource at a time, and why.</summary>
        public CogAccessDecision Decide(String resourceId, String address, String permission, DateTimeOffset now)
        {
            if (!Resources.TryGetValue(resourceId ?? String.Empty, out CogResource? resource))
            {
                return new CogAccessDecision { Allowed = false, Reason = "unknown-resource", ResourceId = resourceId ?? String.Empty, Address = address, Permission = permission };
            }
            return Decide(resource, address, permission, now);
        }

        /// <summary>Whether an account may do something with a resource at a time, and why.</summary>
        public CogAccessDecision Decide(CogResource resource, String address, String permission, DateTimeOffset now)
        {
            String wanted = Normalize(permission, CogPermissions.Use);
            CogAccessDecision decision = new CogAccessDecision { ResourceId = resource.ResourceId, Address = address ?? String.Empty, Permission = wanted };
            if (!CogPermissions.IsKnown(wanted))
            {
                decision.Reason = "unknown-permission";
                return decision;
            }
            if (resource.Status == CogResourceStatuses.Retired)
            {
                decision.Reason = "retired";
                return decision;
            }
            if (!Accounts.TryGetValue(address ?? String.Empty, out CogAccount? account))
            {
                // Anyone may read a public resource.
                if (wanted == CogPermissions.Read && resource.Visibility == "public")
                {
                    return Allow(decision, resource, "public", String.Empty);
                }
                decision.Reason = "unknown-account";
                return decision;
            }
            if (account.Disabled)
            {
                decision.Reason = "disabled";
                return decision;
            }
            if (resource.Owner == account.Address)
            {
                return Allow(decision, resource, "owner", String.Empty);
            }
            if (account.Admin || account.Validator)
            {
                return Allow(decision, resource, "admin", String.Empty);
            }

            // A grant on the resource, on a resource it is part of, or a "*" grant from its owner or an admin.
            String reason = "no-grant";
            foreach (CogGrant grant in Grants.Values.Where(grant => grant.Grantee == account.Address && Covers(grant, resource)))
            {
                if (!grant.Permissions.Any(held => CogPermissions.Implies(held, wanted)))
                {
                    continue;
                }
                if (grant.Revoked)
                {
                    reason = "revoked";
                    continue;
                }
                if (!grant.IsActive(now))
                {
                    reason = "expired";
                    continue;
                }
                return Allow(decision, resource, "grant", grant.GrantId);
            }
            if (wanted == CogPermissions.Read && resource.Visibility == "public")
            {
                return Allow(decision, resource, "public", String.Empty);
            }
            decision.Reason = reason;
            return decision;
        }

        /// <summary>Whether a grant applies to the resource.</summary>
        private Boolean Covers(CogGrant grant, CogResource resource)
        {
            if (grant.ResourceId == resource.ResourceId)
            {
                return true;
            }
            if (grant.ResourceId == "*")
            {
                return resource.Owner == grant.Grantor
                    || (Accounts.TryGetValue(grant.Grantor, out CogAccount? grantor) && (grantor.Admin || grantor.Validator));
            }
            // A grant on a server covers what runs on it (up to a few levels).
            String parent = resource.ParentResourceId;
            for (Int32 depth = 0; depth < 8 && parent.Length > 0; depth++)
            {
                if (grant.ResourceId == parent)
                {
                    return true;
                }
                parent = Resources.TryGetValue(parent, out CogResource? parentResource) ? parentResource.ParentResourceId : String.Empty;
            }
            return false;
        }

        /// <summary>Fills in an allowed decision.</summary>
        private static CogAccessDecision Allow(CogAccessDecision decision, CogResource resource, String reason, String grantId)
        {
            decision.Allowed = true;
            decision.Reason = reason;
            decision.GrantId = grantId;
            decision.Endpoint = resource.Endpoint;
            return decision;
        }

        /// <summary>Throws unless the sender holds the permission on the resource.</summary>
        private void RequirePermission(ApplyContext context, CogResource resource, String permission, String action)
        {
            CogAccessDecision decision = Decide(resource, context.Address, permission, context.Time);
            if (!decision.Allowed)
            {
                throw new CogValidationException($"The sender may not {action} {resource.ResourceId}: it needs {permission} ({decision.Reason}).");
            }
        }

        #endregion

        #region Checks

        /// <summary>A resource that exists and is not retired.</summary>
        private CogResource LiveResource(String? resourceId)
        {
            if (!Resources.TryGetValue(resourceId ?? String.Empty, out CogResource? resource))
            {
                throw new CogValidationException("Unknown resource: " + resourceId);
            }
            if (resource.Status == CogResourceStatuses.Retired)
            {
                throw new CogValidationException("The resource " + resource.ResourceId + " is retired.");
            }
            return resource;
        }

        /// <summary>Amounts with non-empty unit names and finite, non-negative values (positive unless allowZero).</summary>
        private static Dictionary<String, Double> CheckAmounts(Dictionary<String, Double>? amounts, String what, Boolean allowZero)
        {
            Dictionary<String, Double> result = new Dictionary<String, Double>(StringComparer.Ordinal);
            foreach (KeyValuePair<String, Double> entry in amounts ?? new Dictionary<String, Double>())
            {
                String unit = (entry.Key ?? String.Empty).Trim();
                if (unit.Length == 0 || unit.Length > 64)
                {
                    throw new CogValidationException($"A {what} unit name is empty or too long.");
                }
                if (Double.IsNaN(entry.Value) || Double.IsInfinity(entry.Value) || entry.Value < 0 || (!allowZero && entry.Value == 0))
                {
                    throw new CogValidationException($"The {what} of \"{unit}\" must be a {(allowZero ? "non-negative" : "positive")} number.");
                }
                result[unit] = entry.Value;
            }
            return result;
        }

        /// <summary>public or private.</summary>
        private static String CheckVisibility(String? visibility)
        {
            String value = Normalize(visibility, "public");
            if (value != "public" && value != "private")
            {
                throw new CogValidationException("Visibility must be public or private.");
            }
            return value;
        }

        /// <summary>A status a resource may be given.</summary>
        private static String CheckStatus(String? status)
        {
            String value = Normalize(status, CogResourceStatuses.Online);
            if (!CogResourceStatuses.Settable.Contains(value))
            {
                throw new CogValidationException("Status must be one of: " + String.Join(", ", CogResourceStatuses.Settable) + " (retire with resource.retire).");
            }
            return value;
        }

        /// <summary>Distinct, trimmed, lower-case tags (at most 32).</summary>
        private static List<String> CleanTags(IEnumerable<String>? tags)
        {
            return (tags ?? Enumerable.Empty<String>()).Select(tag => (tag ?? String.Empty).Trim().ToLowerInvariant())
                .Where(tag => tag.Length > 0 && tag.Length <= 64).Distinct().Take(32).ToList();
        }

        /// <summary>Trimmed lower-case text, or the fallback when empty.</summary>
        private static String Normalize(String? value, String fallback)
        {
            return String.IsNullOrWhiteSpace(value) ? fallback : value.Trim().ToLowerInvariant();
        }

        /// <summary>Text cut to a length.</summary>
        private static String Limit(String? value, Int32 length)
        {
            String text = value ?? String.Empty;
            return text.Length <= length ? text : text.Substring(0, length);
        }

        #endregion
    }
}
