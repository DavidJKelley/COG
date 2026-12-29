namespace CogSdk.Client
{
    /// <summary>The result of checking a COG-signed request.</summary>
    public sealed class CogRequestVerification
    {
        /// <summary>Whether the request carried COG headers at all.</summary>
        public Boolean Signed { get; init; }
        /// <summary>Whether the signature checked out.</summary>
        public Boolean Valid { get; init; }
        /// <summary>The caller's address, when valid.</summary>
        public String Address { get; init; } = String.Empty;
        /// <summary>The caller's public key, when valid.</summary>
        public String PublicKey { get; init; } = String.Empty;
        /// <summary>Why it is not valid.</summary>
        public String Error { get; init; } = String.Empty;

        /// <summary>A request with no COG headers.</summary>
        public static CogRequestVerification Unsigned { get; } = new CogRequestVerification { Signed = false, Valid = false, Error = "The request is not signed." };

        /// <summary>A failed check.</summary>
        public static CogRequestVerification Fail(String error)
        {
            return new CogRequestVerification { Signed = true, Valid = false, Error = error };
        }
    }
}
