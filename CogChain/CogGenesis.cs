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
