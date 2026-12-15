using HomelabAPI.Core.Domain;

namespace HomelabAPI.Infrastructure.Data.Entities;

public class TelemetrySampleEntity : BaseClass
{
    public DateTime Timestamp { get; set; }
    public long? UptimeSeconds { get; set; }
    public double? CpuPercent { get; set; }
    public long? MemoryTotalBytes { get; set; }
    public long? MemoryAvailableBytes { get; set; }
    public List<DiskUsageEntity> Disks { get; set; } = new List<DiskUsageEntity>();

    public Guid DeviceId { get; set; }
    public DeviceEntity? Device { get; set; }

    public TelemetrySample ToDomain()
        => new TelemetrySample(
            Id,
            DeviceId,
            Timestamp,
            UptimeSeconds,
            CpuPercent,
            MemoryTotalBytes,
            MemoryAvailableBytes,
            disks: Disks.Select(d => new DiskUsage(
                d.Path, d.TotalBytes, d.AvailableBytes)).ToList()
        );

    public static TelemetrySampleEntity FromDomain(TelemetrySample telemetrySample)
        => new()
        {
            Id = telemetrySample.Id,
            Timestamp = telemetrySample.Timestamp,
            UptimeSeconds = telemetrySample.UptimeSeconds,
            CpuPercent = telemetrySample.CpuPercent,
            MemoryTotalBytes = telemetrySample.MemoryTotalBytes,
            MemoryAvailableBytes = telemetrySample.MemoryAvailableBytes,
            DeviceId = telemetrySample.DeviceId,
            Disks = telemetrySample.Disks.Select(d => new DiskUsageEntity 
                { Path = d.Path, TotalBytes = d.TotalBytes, AvailableBytes = d.AvailableBytes }).ToList()
        };
}
