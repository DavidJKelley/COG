namespace CogSdk.Models
{
    /// <summary>What the genesis block says: the chain's id and its first validators.</summary>
    public sealed class CogGenesisData
    {
        /// <summary>The chain's name; nodes only sync with nodes of the same chain id.</summary>
        public String ChainId { get; set; } = String.Empty;

        /// <summary>The first validators (address, public key, name).</summary>
        public List<CogValidatorInfo> Validators { get; set; } = new List<CogValidatorInfo>();

        /// <summary>Whether anyone may register an account by signing its own registration (else a validator or admin must).</summary>
        public Boolean OpenRegistration { get; set; } = true;

        /// <summary>A free text note.</summary>
        public String Note { get; set; } = String.Empty;
    }
}
