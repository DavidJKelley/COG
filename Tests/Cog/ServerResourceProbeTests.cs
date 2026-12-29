using CogSdk.Hosting;

namespace CogTests
{
    /// <summary>
    /// ServerResourceProbe measures this machine (Windows and Linux): cores, memory, disks, CPU, and turns the snapshot
    /// into COG capacity, usage and attributes.
    /// </summary>
    public sealed class ServerResourceProbeTests : TestBase
    {
        /// <summary>Runs the probe checks.</summary>
        protected override void Execute()
        {
            ServerSnapshot snapshot = new ServerResourceProbe().Measure();
            CheckEqual(Environment.ProcessorCount, snapshot.Cores, "Cores = the processor count");
            Check(snapshot.HostName.Length > 0 && snapshot.OperatingSystem.Length > 0, "Host name and operating system");
            Info($"{snapshot.HostName}: {snapshot.Cores} cores, {snapshot.MemoryGb:0.0} GB memory ({snapshot.MemoryUsedGb:0.0} used), {snapshot.StorageGb:0} GB disk, CPU {snapshot.CpuPercent:0}%");
            Check(snapshot.MemoryGb > 0 && snapshot.MemoryUsedGb >= 0 && snapshot.MemoryUsedGb <= snapshot.MemoryGb, "Memory is measured");
            Check(snapshot.CpuPercent >= 0 && snapshot.CpuPercent <= 100, "CPU use is a percentage");

            Dictionary<String, Double> capacity = snapshot.Capacity();
            Check(capacity["cores"] == snapshot.Cores && capacity.ContainsKey("memoryGb"), "Capacity has cores and memoryGb");
            Dictionary<String, Double> usage = snapshot.Usage();
            Check(usage.ContainsKey("cpuPercent") && usage.Keys.Where(unit => unit != "cpuPercent").All(capacity.ContainsKey), "Usage uses the capacity's units, plus cpuPercent");
            Check(usage["cores"] <= capacity["cores"], "Busy cores are at most the cores");
            Dictionary<String, String> attributes = snapshot.Attributes();
            Check(attributes["os"].Length > 0 && attributes["architecture"].Length > 0 && attributes["hostName"] == snapshot.HostName, "Attributes name the os, architecture and host");
        }
    }
}
