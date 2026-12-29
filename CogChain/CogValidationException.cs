namespace CogChain
{
    /// <summary>A transaction or block that breaks a rule of the chain.</summary>
    public sealed class CogValidationException : Exception
    {
        /// <summary>Creates the exception.</summary>
        public CogValidationException(String message) : base(message)
        {
        }
    }
}
