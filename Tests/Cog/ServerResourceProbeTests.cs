// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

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
