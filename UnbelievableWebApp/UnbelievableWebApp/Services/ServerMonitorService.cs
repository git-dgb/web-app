using System.Diagnostics;
using System.Runtime.InteropServices;
using UnbelievableWebApp.Models;

namespace UnbelievableWebApp.Services
{
    public static class ServerMonitorService
    {
        private static readonly object CpuLock = new();

        private static ulong? PreviousCpuTotal;
        private static ulong? PreviousCpuIdle;

        public static ServerMonitorViewModel GetSnapshot()
        {
            var memory = ReadMemory();
            var cpu = ReadCpuUsage();

            return new ServerMonitorViewModel
            {
                Timestamp = DateTime.UtcNow,

                CpuUsagePercent = Math.Round(cpu, 1),

                MemoryTotalBytes = memory.total,
                MemoryUsedBytes = memory.used,

                MemoryUsagePercent = memory.total > 0
                    ? Math.Round(
                        memory.used * 100.0 / memory.total, 1)
                    : 0,

                ProcessorCount = Environment.ProcessorCount,

                OsDescription = RuntimeInformation.OSDescription,
                Architecture = RuntimeInformation.OSArchitecture.ToString(),
                DotNetVersion = Environment.Version.ToString(),

                UptimeSeconds = (ulong)(Environment.TickCount64 / 1000),

                Disks = ReadDisks()
            };
        }

        private static double ReadCpuUsage()
        {
            lock (CpuLock)
            {
                var counters = ReadCpuCounters();

                if (counters == null)
                    return 0;

                ulong total = counters.Value.total;
                ulong idle = counters.Value.idle;

                if (PreviousCpuTotal == null ||
                    PreviousCpuIdle == null)
                {
                    PreviousCpuTotal = total;
                    PreviousCpuIdle = idle;
                    return 0;
                }

                ulong totalDelta = total - PreviousCpuTotal.Value;
                ulong idleDelta = idle - PreviousCpuIdle.Value;

                PreviousCpuTotal = total;
                PreviousCpuIdle = idle;

                if (totalDelta == 0)
                    return 0;

                double usage =
                    (totalDelta - idleDelta) * 100.0 / totalDelta;

                return Math.Clamp(usage, 0, 100);
            }
        }

        private static (ulong total, ulong idle)? ReadCpuCounters()
        {
            if (OperatingSystem.IsWindows())
                return ReadWindowsCpuCounters();

            if (OperatingSystem.IsLinux())
                return ReadLinuxCpuCounters();

            return null;
        }

        // Windows CPU
        private static (ulong total, ulong idle)? ReadWindowsCpuCounters()
        {
            if (!GetSystemTimes(
                out FILETIME idleTime,
                out FILETIME kernelTime,
                out FILETIME userTime))
            {
                return null;
            }

            ulong idle = ToUInt64(idleTime);
            ulong kernel = ToUInt64(kernelTime);
            ulong user = ToUInt64(userTime);

            return (kernel + user, idle);
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetSystemTimes(
            out FILETIME lpIdleTime,
            out FILETIME lpKernelTime,
            out FILETIME lpUserTime);

        [StructLayout(LayoutKind.Sequential)]
        private struct FILETIME
        {
            public uint Low;
            public uint High;
        }

        private static ulong ToUInt64(FILETIME time)
        {
            return ((ulong)time.High << 32) | time.Low;
        }

        // Linux CPU
        private static (ulong total, ulong idle)? ReadLinuxCpuCounters()
        {
            try
            {
                string? line = File.ReadLines("/proc/stat").FirstOrDefault();

                if (string.IsNullOrWhiteSpace(line))
                    return null;

                string[] values = line.Split(
                    ' ',
                    StringSplitOptions.RemoveEmptyEntries);

                if (values.Length < 5 || values[0] != "cpu")
                    return null;

                ulong[] numbers = values
                    .Skip(1)
                    .Select(x => ulong.TryParse(x, out ulong value)
                        ? value
                        : 0)
                    .ToArray();

                ulong total = numbers.Aggregate(0UL, (sum, value) => sum + value);

                ulong idle = numbers[3];

                if (numbers.Length > 4)
                    idle += numbers[4];

                return (total, idle);
            }
            catch
            {
                return null;
            }
        }

        // RAM
        private static (ulong total, ulong used) ReadMemory()
        {
            if (OperatingSystem.IsWindows())
                return ReadWindowsMemory();

            if (OperatingSystem.IsLinux())
                return ReadLinuxMemory();

            return (0, 0);
        }

        private static (ulong total, ulong used) ReadWindowsMemory()
        {
            var status = new MEMORYSTATUSEX();

            status.dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>();

            if (!GlobalMemoryStatusEx(ref status))
                return (0, 0);

            ulong used = status.ullTotalPhys - status.ullAvailPhys;

            return (status.ullTotalPhys, used);
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GlobalMemoryStatusEx(
            ref MEMORYSTATUSEX lpBuffer);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        private static (ulong total, ulong used) ReadLinuxMemory()
        {
            try
            {
                ulong total = 0;
                ulong available = 0;

                foreach (string line in File.ReadLines("/proc/meminfo"))
                {
                    string[] parts = line.Split(
                        ' ',
                        StringSplitOptions.RemoveEmptyEntries);

                    if (parts.Length < 2)
                        continue;

                    if (parts[0] == "MemTotal:")
                        total = ulong.Parse(parts[1]) * 1024;

                    if (parts[0] == "MemAvailable:")
                        available = ulong.Parse(parts[1]) * 1024;
                }

                if (total == 0)
                    return (0, 0);

                ulong used = total > available
                    ? total - available
                    : 0;

                return (total, used);
            }
            catch
            {
                return (0, 0);
            }
        }

        // Disks
        private static List<ServerDiskInfo> ReadDisks()
        {
            var disks = new List<ServerDiskInfo>();

            foreach (DriveInfo drive in DriveInfo.GetDrives())
            {
                try
                {
                    if (!drive.IsReady)
                        continue;

                    ulong total = (ulong)drive.TotalSize;
                    ulong free = (ulong)drive.AvailableFreeSpace;

                    ulong used = total > free
                        ? total - free
                        : 0;

                    disks.Add(new ServerDiskInfo
                    {
                        Name = drive.Name,
                        Format = drive.DriveFormat,
                        TotalBytes = total,
                        FreeBytes = free,
                        UsedBytes = used,

                        UsagePercent = total > 0
                            ? Math.Round(used * 100.0 / total, 1)
                            : 0
                    });
                }
                catch
                {
                    // Пропускаем недоступные диски.
                }
            }

            return disks;
        }
    }
}