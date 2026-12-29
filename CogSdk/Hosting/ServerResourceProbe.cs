// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using System.Globalization;
using System.Runtime.InteropServices;

namespace CogSdk.Hosting
{
    /// <summary>
    /// Measures the machine it runs on (processors, memory, disks, processor use) on Windows and Linux, for recording a
    /// server on COG. Processor use is measured between two calls of Measure, so keep one probe and call it each heartbeat.
    /// </summary>
    public sealed class ServerResourceProbe
    {
        private (UInt64 Idle, UInt64 Total)? _lastCpu;

        /// <summary>Measures the machine now.</summary>
        public ServerSnapshot Measure()
        {
            ServerSnapshot snapshot = new ServerSnapshot
            {
                HostName = Environment.MachineName,
                OperatingSystem = RuntimeInformation.OSDescription,
                Architecture = RuntimeInformation.OSArchitecture.ToString(),
                Cores = Environment.ProcessorCount,
                Uptime = TimeSpan.FromMilliseconds(Environment.TickCount64),
                Runtime = RuntimeInformation.FrameworkDescription
            };

            (Double totalGb, Double usedGb) = ReadMemory();
            snapshot.MemoryGb = totalGb;
            snapshot.MemoryUsedGb = usedGb;
            snapshot.CpuPercent = ReadCpuPercent();

            foreach (DriveInfo drive in DriveInfo.GetDrives())
            {
                try
                {
                    if (drive.DriveType != DriveType.Fixed || !drive.IsReady || drive.TotalSize <= 0)
                    {
                        continue;
                    }
                    Double total = drive.TotalSize / 1073741824.0;
                    Double free = drive.AvailableFreeSpace / 1073741824.0;
                    // Skip the pseudo file systems Linux reports as fixed (tiny overlays and the like).
                    if (total < 1)
                    {
                        continue;
                    }
                    snapshot.Disks.Add((drive.Name, Math.Round(total, 1), Math.Round(free, 1)));
                    snapshot.StorageGb += total;
                    snapshot.StorageUsedGb += total - free;
                }
                catch (IOException)
                {
                    // A drive that went away while we looked.
                }
                catch (UnauthorizedAccessException)
                {
                    // A drive we may not look at.
                }
            }
            return snapshot;
        }

        #region Memory

        /// <summary>Total and used memory in GB.</summary>
        private static (Double TotalGb, Double UsedGb) ReadMemory()
        {
            if (OperatingSystem.IsWindows())
            {
                MemoryStatusEx status = new MemoryStatusEx { Length = (UInt32)Marshal.SizeOf<MemoryStatusEx>() };
                if (GlobalMemoryStatusEx(ref status))
                {
                    return (status.TotalPhys / 1073741824.0, (status.TotalPhys - status.AvailPhys) / 1073741824.0);
                }
            }
            else if (File.Exists("/proc/meminfo"))
            {
                Dictionary<String, Double> values = new Dictionary<String, Double>(StringComparer.Ordinal);
                foreach (String line in File.ReadLines("/proc/meminfo"))
                {
                    String[] parts = line.Split(new[] { ':', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 2 && Double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out Double kb))
                    {
                        values[parts[0]] = kb;
                    }
                }
                if (values.TryGetValue("MemTotal", out Double totalKb))
                {
                    Double availableKb = values.TryGetValue("MemAvailable", out Double available) ? available : (values.TryGetValue("MemFree", out Double free) ? free : 0);
                    return (totalKb / 1048576.0, (totalKb - availableKb) / 1048576.0);
                }
            }
            Double fallback = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1073741824.0;
            return (fallback, 0);
        }

        /// <summary>GlobalMemoryStatusEx's structure.</summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct MemoryStatusEx
        {
            /// <summary>Size of the structure.</summary>
            public UInt32 Length;
            /// <summary>Memory load percentage.</summary>
            public UInt32 MemoryLoad;
            /// <summary>Total physical memory in bytes.</summary>
            public UInt64 TotalPhys;
            /// <summary>Available physical memory in bytes.</summary>
            public UInt64 AvailPhys;
            /// <summary>Total page file.</summary>
            public UInt64 TotalPageFile;
            /// <summary>Available page file.</summary>
            public UInt64 AvailPageFile;
            /// <summary>Total virtual memory.</summary>
            public UInt64 TotalVirtual;
            /// <summary>Available virtual memory.</summary>
            public UInt64 AvailVirtual;
            /// <summary>Reserved.</summary>
            public UInt64 AvailExtendedVirtual;
        }

        /// <summary>Win32: physical memory figures.</summary>
        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern Boolean GlobalMemoryStatusEx(ref MemoryStatusEx buffer);

        #endregion

        #region Processor

        /// <summary>Processor use since the last call, 0 to 100.</summary>
        private Double ReadCpuPercent()
        {
            (UInt64 Idle, UInt64 Total)? now = ReadCpuTimes();
            if (now == null)
            {
                return 0;
            }
            (UInt64 Idle, UInt64 Total)? last = _lastCpu;
            _lastCpu = now;
            if (last == null || now.Value.Total <= last.Value.Total)
            {
                return 0;
            }
            Double total = now.Value.Total - last.Value.Total;
            Double idle = now.Value.Idle - last.Value.Idle;
            return Math.Clamp(100.0 * (1.0 - idle / total), 0, 100);
        }

        /// <summary>Cumulative idle and total processor time, or null when it cannot be read.</summary>
        private static (UInt64 Idle, UInt64 Total)? ReadCpuTimes()
        {
            if (OperatingSystem.IsWindows())
            {
                if (GetSystemTimes(out Int64 idle, out Int64 kernel, out Int64 user))
                {
                    // Kernel time includes idle time.
                    return ((UInt64)idle, (UInt64)(kernel + user));
                }
                return null;
            }
            if (File.Exists("/proc/stat"))
            {
                String? line = File.ReadLines("/proc/stat").FirstOrDefault(text => text.StartsWith("cpu ", StringComparison.Ordinal));
                if (line == null)
                {
                    return null;
                }
                UInt64[] values = line.Split(' ', StringSplitOptions.RemoveEmptyEntries).Skip(1)
                    .Select(part => UInt64.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out UInt64 value) ? value : 0UL).ToArray();
                if (values.Length < 4)
                {
                    return null;
                }
                UInt64 idleTime = values[3] + (values.Length > 4 ? values[4] : 0);
                UInt64 totalTime = 0;
                foreach (UInt64 value in values.Take(8))
                {
                    totalTime += value;
                }
                return (idleTime, totalTime);
            }
            return null;
        }

        /// <summary>Win32: cumulative idle, kernel and user time.</summary>
        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern Boolean GetSystemTimes(out Int64 idleTime, out Int64 kernelTime, out Int64 userTime);

        #endregion
    }
}
