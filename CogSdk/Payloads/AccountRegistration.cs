namespace CogSdk.Payloads
{
    /// <summary>Payload of account.register: the account's key and what it is.</summary>
    public sealed class AccountRegistration
    {
        /// <summary>The new account's public key (its address is derived from it). The sender's own key when it registers itself.</summary>
        public String PublicKey { get; set; } = String.Empty;

        /// <summary>A display name.</summary>
        public String Name { get; set; } = String.Empty;

        /// <summary>server, software, person or validator (CogAccountKinds).</summary>
        public String Kind { get; set; } = "software";

        /// <summary>What the account is for.</summary>
        public String Description { get; set; } = String.Empty;

        /// <summary>Free key/value data (owner, team, contact...).</summary>
        public Dictionary<String, String> Metadata { get; set; } = new Dictionary<String, String>();

        /// <summary>Make the account an admin (may grant on every resource, register accounts). Only a validator may set it.</summary>
        public Boolean Admin { get; set; }
    }
}
