// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using CogSdk.Models;

namespace CogChain
{
    /// <summary>Settings of a COG ledger (configuration section "Cog" of CogApi).</summary>
    public sealed class CogChainOptions
    {
        /// <summary>The chain's id; written into genesis. Default icom-cog.</summary>
        public String ChainId { get; set; } = "icom-cog";

        /// <summary>The first validators, written into genesis. Empty: the node's own key is the only one.</summary>
        public List<CogValidatorInfo> Validators { get; set; } = new List<CogValidatorInfo>();

        /// <summary>Whether anyone may register an account by signing its own registration. Written into genesis. Default true.</summary>
        public Boolean OpenRegistration { get; set; } = true;

        /// <summary>Seconds between blocks when there is something to seal. Default 2.</summary>
        public Double BlockIntervalSeconds { get; set; } = 2;

        /// <summary>Most transactions in one block. Default 500.</summary>
        public Int32 MaxTransactionsPerBlock { get; set; } = 500;

        /// <summary>Most transactions waiting for a block. Default 10000.</summary>
        public Int32 MaxPendingTransactions { get; set; } = 10000;

        /// <summary>How far in the future a block or transaction may be stamped, in seconds. Default 120.</summary>
        public Int32 MaxClockSkewSeconds { get; set; } = 120;

        /// <summary>How old a transaction may be when it goes into a block, in hours. Default 24.</summary>
        public Int32 TransactionMaxAgeHours { get; set; } = 24;

        /// <summary>Largest payload of one transaction, in characters. Default 64 KB.</summary>
        public Int32 MaxPayloadLength { get; set; } = 64 * 1024;
    }
}
