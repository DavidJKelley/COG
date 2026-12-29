// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

namespace CogSdk.Models
{
    /// <summary>The kinds of COG transaction. Each has its own payload type in CogSdk.Payloads.</summary>
    public static class CogTransactionTypes
    {
        /// <summary>Registers an account (AccountRegistration). Sent by the new account itself, or by a validator or admin.</summary>
        public const String AccountRegister = "account.register";

        /// <summary>Changes an account's name, description, metadata or admin flag (AccountUpdate).</summary>
        public const String AccountUpdate = "account.update";

        /// <summary>Records a resource on the chain (ResourceRegistration): a server, its CPU, memory, storage, an API, a service...</summary>
        public const String ResourceRegister = "resource.register";

        /// <summary>Changes a resource's description, endpoint, capacity, tags or status (ResourceUpdate).</summary>
        public const String ResourceUpdate = "resource.update";

        /// <summary>A resource's periodic sign of life with its current status and usage (ResourceHeartbeat).</summary>
        public const String ResourceHeartbeat = "resource.heartbeat";

        /// <summary>Takes a resource out of service for good (ResourceRetirement).</summary>
        public const String ResourceRetire = "resource.retire";

        /// <summary>Gives an account permissions on a resource (AccessGrant).</summary>
        public const String AccessGrant = "access.grant";

        /// <summary>Withdraws a grant (AccessRevocation).</summary>
        public const String AccessRevoke = "access.revoke";

        /// <summary>Reserves an amount of a resource's capacity for a time (LeaseRequest).</summary>
        public const String LeaseOpen = "lease.open";

        /// <summary>Gives a lease back before it expires (LeaseRelease).</summary>
        public const String LeaseRelease = "lease.release";

        /// <summary>Records what was used of a resource (UsageReport).</summary>
        public const String UsageReport = "usage.report";

        /// <summary>Adds a validator, a node allowed to seal blocks (ValidatorChange). Validators only.</summary>
        public const String ValidatorAdd = "validator.add";

        /// <summary>Removes a validator (ValidatorChange). Validators only; the last validator cannot be removed.</summary>
        public const String ValidatorRemove = "validator.remove";

        /// <summary>Registers a licensed instance of a program, such as an ICOM installation (InstanceRegistration). Validators and admins only.</summary>
        public const String InstanceRegister = "instance.register";

        /// <summary>Renews, suspends, resumes, renames or re-keys an instance (InstanceUpdate). Validators and admins only.</summary>
        public const String InstanceUpdate = "instance.update";

        /// <summary>Withdraws an instance's license for good (InstanceRevocation). Validators and admins only.</summary>
        public const String InstanceRevoke = "instance.revoke";

        /// <summary>Every transaction type.</summary>
        public static IReadOnlyList<String> All { get; } = new[]
        {
            AccountRegister, AccountUpdate, ResourceRegister, ResourceUpdate, ResourceHeartbeat, ResourceRetire,
            AccessGrant, AccessRevoke, LeaseOpen, LeaseRelease, UsageReport, ValidatorAdd, ValidatorRemove,
            InstanceRegister, InstanceUpdate, InstanceRevoke
        };
    }
}
