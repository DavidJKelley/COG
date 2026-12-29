// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

namespace CogSdk.Hosting
{
    /// <summary>What ServerResourceProbe measured on a machine.</summary>
    public sealed class ServerSnapshot
    {
        /// <summary>Machine name.</summary>
        public String HostName { get; set; } = String.Empty;
        /// <summary>Operating system description.</summary>
        public String OperatingSystem { get; set; } = String.Empty;
        /// <summary>Processor architecture (X64, Arm64...).</summary>
        public String Architecture { get; set; } = String.Empty;
        /// <summary>Logical processors.</summary>
        public Int32 Cores { get; set; }
        /// <summary>Total memory in GB.</summary>
        public Double MemoryGb { get; set; }
        /// <summary>Memory in use in GB (0 when it cannot be read).</summary>
        public Double MemoryUsedGb { get; set; }
        /// <summary>Processor use over the last interval, 0 to 100 (0 the first time).</summary>
        public Double CpuPercent { get; set; }
        /// <summary>Total size of the fixed disks in GB.</summary>
        public Double StorageGb { get; set; }
        /// <summary>Used space of the fixed disks in GB.</summary>
        public Double StorageUsedGb { get; set; }
        /// <summary>The fixed disks (name, total GB, free GB).</summary>
        public List<(String Name, Double TotalGb, Double FreeGb)> Disks { get; set; } = new List<(String, Double, Double)>();
        /// <summary>Time since the machine started.</summary>
        public TimeSpan Uptime { get; set; }
        /// <summary>.NET version the probe ran on.</summary>
        public String Runtime { get; set; } = String.Empty;

        /// <summary>The capacity to record on COG: cores, memoryGb, storageGb.</summary>
        public Dictionary<String, Double> Capacity()
        {
            return new Dictionary<String, Double>
            {
                ["cores"] = Cores,
                ["memoryGb"] = Math.Round(MemoryGb, 2),
                ["storageGb"] = Math.Round(StorageGb, 1)
            };
        }

        /// <summary>The usage to send in a heartbeat: cores busy, memoryGb and storageGb in use, cpuPercent.</summary>
        public Dictionary<String, Double> Usage()
        {
            return new Dictionary<String, Double>
            {
                ["cores"] = Math.Round(Cores * CpuPercent / 100.0, 2),
                ["cpuPercent"] = Math.Round(CpuPercent, 1),
                ["memoryGb"] = Math.Round(MemoryUsedGb, 2),
                ["storageGb"] = Math.Round(StorageUsedGb, 1)
            };
        }

        /// <summary>The attributes to record on COG: os, architecture, hostName, runtime, disks.</summary>
        public Dictionary<String, String> Attributes()
        {
            return new Dictionary<String, String>
            {
                ["hostName"] = HostName,
                ["os"] = OperatingSystem,
                ["architecture"] = Architecture,
                ["runtime"] = Runtime,
                ["disks"] = String.Join("; ", Disks.Select(disk => $"{disk.Name} {disk.TotalGb:0.#} GB ({disk.FreeGb:0.#} GB free)"))
            };
        }
    }
}
