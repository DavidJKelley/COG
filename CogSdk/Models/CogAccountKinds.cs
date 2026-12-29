namespace CogSdk.Models
{
    /// <summary>What an account stands for.</summary>
    public static class CogAccountKinds
    {
        /// <summary>A server (it records its own resources, usually through CogAgent).</summary>
        public const String Server = "server";
        /// <summary>A software system or service (a service, an application, a script).</summary>
        public const String Software = "software";
        /// <summary>A person.</summary>
        public const String Person = "person";
        /// <summary>A COG node that seals blocks.</summary>
        public const String Validator = "validator";

        /// <summary>The kinds.</summary>
        public static IReadOnlyList<String> All { get; } = new[] { Server, Software, Person, Validator };
    }
}
