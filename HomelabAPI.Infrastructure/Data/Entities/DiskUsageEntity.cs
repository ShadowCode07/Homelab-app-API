using HomelabAPI.Core.Domain;

namespace HomelabAPI.Infrastructure.Data.Entities;

public class DiskUsageEntity
{
    public string Path { get; set; } = string.Empty;
    public long TotalBytes { get; set; }
    public long AvailableBytes { get; set; }
}