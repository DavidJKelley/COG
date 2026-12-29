namespace CogSdk.Models
{
    /// <summary>An account as the chain sees it now.</summary>
    public sealed class CogAccount
    {
        /// <summary>Its address.</summary>
        public String Address { get; set; } = String.Empty;
        /// <summary>Its public key.</summary>
        public String PublicKey { get; set; } = String.Empty;
        /// <summary>Display name.</summary>
        public String Name { get; set; } = String.Empty;
        /// <summary>server, software, person or validator.</summary>
        public String Kind { get; set; } = String.Empty;
        /// <summary>What it is for.</summary>
        public String Description { get; set; } = String.Empty;
        /// <summary>Free key/value data.</summary>
        public Dictionary<String, String> Metadata { get; set; } = new Dictionary<String, String>();
        /// <summary>Whether it is an admin.</summary>
        public Boolean Admin { get; set; }
        /// <summary>Whether it is a validator.</summary>
        public Boolean Validator { get; set; }
        /// <summary>Whether it was disabled.</summary>
        public Boolean Disabled { get; set; }
        /// <summary>Nonce of its last confirmed transaction (the next one must use Nonce + 1).</summary>
        public Int64 Nonce { get; set; }
        /// <summary>Block it was registered in.</summary>
        public Int64 RegisteredBlock { get; set; }
        /// <summary>When it was registered.</summary>
        public DateTimeOffset RegisteredUtc { get; set; }
        /// <summary>Who registered it (itself, or a validator or admin).</summary>
        public String RegisteredBy { get; set; } = String.Empty;
    }
}
