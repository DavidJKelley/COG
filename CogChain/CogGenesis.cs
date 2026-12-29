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
    /// <summary>Builds the genesis block, the first block of a chain, from the chain's id and first validators.</summary>
    public static class CogGenesis
    {
        /// <summary>The previous hash of genesis: 64 zeros.</summary>
        public static readonly String ZeroHash = new String('0', 64);

        /// <summary>Creates the genesis block.</summary>
        public static CogBlock Create(String chainId, IEnumerable<CogValidatorInfo> validators, Boolean openRegistration, DateTimeOffset when, String note = "")
        {
            List<CogValidatorInfo> list = (validators ?? throw new ArgumentNullException(nameof(validators))).ToList();
            if (String.IsNullOrWhiteSpace(chainId))
            {
                throw new ArgumentException("A chain id is required.", nameof(chainId));
            }
            if (list.Count == 0)
            {
                throw new ArgumentException("A chain needs at least one validator.", nameof(validators));
            }
            CogGenesisData data = new CogGenesisData { ChainId = chainId.Trim(), Validators = list, OpenRegistration = openRegistration, Note = note ?? String.Empty };
            CogBlock block = new CogBlock
            {
                Index = 0,
                PreviousHash = ZeroHash,
                TimestampMs = when.ToUnixTimeMilliseconds(),
                GenesisData = CogJson.Serialize(data),
                Validator = String.Empty
            };
            block.MerkleRoot = block.ComputeMerkleRoot();
            block.Hash = block.ComputeHash();
            return block;
        }
    }
}
