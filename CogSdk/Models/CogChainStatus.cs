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
    /// <summary>A node's view of the chain.</summary>
    public sealed class CogChainStatus
    {
        /// <summary>The chain's id.</summary>
        public String ChainId { get; set; } = String.Empty;
        /// <summary>Index of the newest block.</summary>
        public Int64 Height { get; set; }
        /// <summary>Hash of the newest block.</summary>
        public String LastHash { get; set; } = String.Empty;
        /// <summary>When the newest block was sealed.</summary>
        public DateTimeOffset LastBlockUtc { get; set; }
        /// <summary>Hash of the genesis block (two nodes are on the same chain when these match).</summary>
        public String GenesisHash { get; set; } = String.Empty;
        /// <summary>Transactions waiting for the next block.</summary>
        public Int32 Pending { get; set; }
        /// <summary>Counts.</summary>
        public Int32 Accounts { get; set; }
        /// <summary>Resources that are not retired.</summary>
        public Int32 Resources { get; set; }
        /// <summary>Active grants.</summary>
        public Int32 ActiveGrants { get; set; }
        /// <summary>Active leases.</summary>
        public Int32 ActiveLeases { get; set; }
        /// <summary>Registered instances whose license is good now.</summary>
        public Int32 ActiveInstances { get; set; }
        /// <summary>Confirmed transactions.</summary>
        public Int64 Transactions { get; set; }
        /// <summary>The validators.</summary>
        public List<CogValidatorInfo> Validators { get; set; } = new List<CogValidatorInfo>();
        /// <summary>This node's validator address (empty when it only follows).</summary>
        public String NodeAddress { get; set; } = String.Empty;
        /// <summary>Whether anyone may register an account.</summary>
        public Boolean OpenRegistration { get; set; }
    }
}
