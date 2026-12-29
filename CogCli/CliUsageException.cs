namespace CogCli
{
    /// <summary>A command used the wrong way (missing or bad option); the message is shown with the command's usage.</summary>
    public sealed class CliUsageException : Exception
    {
        /// <summary>Creates the exception.</summary>
        public CliUsageException(String message) : base(message)
        {
        }
    }
}
