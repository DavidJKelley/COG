namespace CogSdk.Hosting
{
    /// <summary>What one pass of the resource agent did.</summary>
    public sealed class CogAgentCycle
    {
        /// <summary>Whether the account was registered in this pass.</summary>
        public Boolean RegisteredAccount { get; set; }
        /// <summary>Resources registered in this pass.</summary>
        public List<String> RegisteredResources { get; set; } = new List<String>();
        /// <summary>Resources whose capacity or endpoint was updated.</summary>
        public List<String> UpdatedResources { get; set; } = new List<String>();
        /// <summary>Heartbeats sent: resource id and status.</summary>
        public List<(String ResourceId, String Status)> Heartbeats { get; set; } = new List<(String, String)>();
        /// <summary>What went wrong, if anything.</summary>
        public String Error { get; set; } = String.Empty;
    }
}
