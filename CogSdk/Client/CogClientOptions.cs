namespace CogSdk.Client
{
    /// <summary>Settings of a CogClient (configuration section "Cog" for AddCogClient).</summary>
    public sealed class CogClientOptions
    {
        /// <summary>The COG node's address (CogApi). Default http://localhost:5192/.</summary>
        public String Url { get; set; } = "http://localhost:5192/";

        /// <summary>The account's key file. Empty: reads, unsigned calls only.</summary>
        public String KeyFile { get; set; } = String.Empty;

        /// <summary>HTTP timeout in seconds. Default 30.</summary>
        public Int32 TimeoutSeconds { get; set; } = 30;

        /// <summary>How long WaitForConfirmationAsync waits for a block, in seconds. Default 60.</summary>
        public Int32 ConfirmationTimeoutSeconds { get; set; } = 60;

        /// <summary>Whether the high-level calls wait until their transaction is in a block. Default true.</summary>
        public Boolean WaitForConfirmation { get; set; } = true;
    }
}
