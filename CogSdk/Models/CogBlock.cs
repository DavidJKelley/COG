using CogSdk.Crypto;

namespace CogSdk.Models
{
    /// <summary>
    /// A block of the COG chain: transactions sealed together by a validator. Hash covers the header (index, previous hash,
    /// time, Merkle root of the transaction ids, validator); the validator signs the hash. Block 0 (genesis) holds the chain's
    /// id and first validators in GenesisData and has no transactions or signature.
    /// </summary>
    public sealed class CogBlock
    {
        /// <summary>Height: 0 for genesis, then one more per block.</summary>
        public Int64 Index { get; set; }

        /// <summary>Hash of the block before (64 zeros for genesis).</summary>
        public String PreviousHash { get; set; } = String.Empty;

        /// <summary>When it was sealed, Unix milliseconds.</summary>
        public Int64 TimestampMs { get; set; }

        /// <summary>Merkle root of the transaction ids, in order.</summary>
        public String MerkleRoot { get; set; } = String.Empty;

        /// <summary>Address of the validator that sealed it (empty for genesis).</summary>
        public String Validator { get; set; } = String.Empty;

        /// <summary>Genesis only: the chain definition (CogGenesisData) as JSON.</summary>
        public String? GenesisData { get; set; }

        /// <summary>SHA-256 hex of HeaderText.</summary>
        public String Hash { get; set; } = String.Empty;

        /// <summary>The validator's signature of Hash (empty for genesis).</summary>
        public String Signature { get; set; } = String.Empty;

        /// <summary>The transactions, in the order they were applied.</summary>
        public List<CogTransaction> Transactions { get; set; } = new List<CogTransaction>();

        /// <summary>The text that is hashed.</summary>
        public String HeaderText()
        {
            return "COG-BLOCK/1\n" + Index + "\n" + PreviousHash + "\n" + TimestampMs + "\n" + MerkleRoot + "\n" + Validator + "\n" + (GenesisData ?? String.Empty);
        }

        /// <summary>The hash HeaderText gives.</summary>
        public String ComputeHash()
        {
            return CogHash.Sha256Hex(HeaderText());
        }

        /// <summary>The Merkle root of the transactions as they are.</summary>
        public String ComputeMerkleRoot()
        {
            return CogHash.MerkleRoot(Transactions.Select(transaction => transaction.Id).ToList());
        }

        /// <summary>When it was sealed.</summary>
        public DateTimeOffset Timestamp => DateTimeOffset.FromUnixTimeMilliseconds(TimestampMs);
    }
}
