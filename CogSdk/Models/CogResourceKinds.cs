namespace CogSdk.Models
{
    /// <summary>The usual kinds of resource. Any other lower-case word is allowed too.</summary>
    public static class CogResourceKinds
    {
        /// <summary>A whole machine (physical or virtual).</summary>
        public const String Server = "server";
        /// <summary>Processor capacity (capacity key "cores").</summary>
        public const String Cpu = "cpu";
        /// <summary>Memory (capacity key "memoryGb").</summary>
        public const String Memory = "memory";
        /// <summary>Disk or object storage (capacity key "storageGb").</summary>
        public const String Storage = "storage";
        /// <summary>A GPU or accelerator (capacity keys "gpus", "gpuMemoryGb").</summary>
        public const String Gpu = "gpu";
        /// <summary>Network bandwidth or an address range.</summary>
        public const String Network = "network";
        /// <summary>An HTTP API.</summary>
        public const String Api = "api";
        /// <summary>A running service (a queue, a database, a web app...).</summary>
        public const String Service = "service";
        /// <summary>A data set.</summary>
        public const String Dataset = "dataset";
        /// <summary>A machine-learning model.</summary>
        public const String Model = "model";

        /// <summary>The listed kinds.</summary>
        public static IReadOnlyList<String> All { get; } = new[] { Server, Cpu, Memory, Storage, Gpu, Network, Api, Service, Dataset, Model };
    }
}
