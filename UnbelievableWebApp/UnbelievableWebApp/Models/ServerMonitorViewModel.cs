namespace UnbelievableWebApp.Models
{
    public class ServerMonitorViewModel
    {
        public DateTime Timestamp { get; set; }
        public double CpuUsagePercent { get; set; }
        public double MemoryUsagePercent { get; set; }
        public ulong MemoryTotalBytes { get; set; }
        public ulong MemoryUsedBytes { get; set; }
        public int ProcessorCount { get; set; }
        public string OsDescription { get; set; } = "";
        public string Architecture { get; set; } = "";
        public string DotNetVersion { get; set; } = "";
        public ulong UptimeSeconds { get; set; }
        public List<ServerDiskInfo> Disks { get; set; } = new();
    }

    public class ServerDiskInfo
    {
        public string Name { get; set; } = "";
        public string Format { get; set; } = "";
        public ulong TotalBytes { get; set; }
        public ulong FreeBytes { get; set; }
        public ulong UsedBytes { get; set; }
        public double UsagePercent { get; set; }
    }
}