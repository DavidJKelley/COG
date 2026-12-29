namespace CogChain
{
    /// <summary>What happened to a block a peer sent.</summary>
    public enum CogBlockAcceptance
    {
        /// <summary>It was the next block and is now on the chain.</summary>
        Accepted,
        /// <summary>The chain already has it.</summary>
        Known,
        /// <summary>It is ahead of this chain: fetch the missing blocks (sync).</summary>
        Ahead,
        /// <summary>It conflicts with a block this chain already has (a fork); the longer chain wins on sync.</summary>
        Fork,
        /// <summary>It breaks a rule.</summary>
        Invalid
    }
}
