using HomelabAPI.Core.Exceptions;

namespace HomelabAPI.Core.Domain;

public class TelemetrySample
{
    public Guid Id { get; }
    public Guid DeviceId { get; private set; }
    public DateTime Timestamp { get; private set; }
    public long? UptimeSeconds { get; private set; }
    public double? CpuPercent { get; private set; }
    public long? MemoryTotalBytes { get; private set; }
    public long? MemoryAvailableBytes { get; private set; }
    public IReadOnlyList<DiskUsage> Disks { get; private set; }


    internal TelemetrySample(
        Guid id,
        Guid deviceId,
        DateTime timestamp,
        long? uptimeSeconds,
        double? cpuPercent,
        long? memoryTotalBytes,
        long? memoryAvailableBytes,
        IReadOnlyList<DiskUsage> disks)
    {
        Id = id;
        DeviceId = deviceId;
        Timestamp = timestamp;
        UptimeSeconds = uptimeSeconds;
        CpuPercent = cpuPercent;
        MemoryTotalBytes = memoryTotalBytes;
        MemoryAvailableBytes = memoryAvailableBytes;
        Disks = disks;
    }

    public TelemetrySample(
        Guid deviceId,
        DateTime timestamp,
        long? uptimeSeconds,
        double? cpuPercent,
        long? memoryTotalBytes,
        long? memoryAvailableBytes,
        IReadOnlyList<DiskUsage> disks)
        : this(Guid.NewGuid(), ValidateDeviceId(deviceId), timestamp,
            ValidateBytes(uptimeSeconds, nameof(UptimeSeconds)),
            ValidatePercent(cpuPercent),
            ValidateBytes(memoryTotalBytes, nameof(MemoryTotalBytes)),
            ValidateBytes(memoryAvailableBytes, nameof(MemoryAvailableBytes)),
            ValidateDisks(disks))
    {
        if (MemoryTotalBytes is not null && MemoryAvailableBytes is not null
            && MemoryAvailableBytes > MemoryTotalBytes)
            throw new DomainException(nameof(MemoryAvailableBytes),
                "Available memory cannot be larger than total memory.");
    }

    private static Guid ValidateDeviceId(Guid deviceId)
    {
        if (deviceId == Guid.Empty)
            throw new DomainException(nameof(DeviceId), "Device id is required.");
        return deviceId;
    }

    private static double? ValidatePercent(double? cpuPercent)
    {
        if (cpuPercent is null)
            return null;
        if (double.IsNaN(cpuPercent.Value) || cpuPercent < 0 || cpuPercent > 100)
            throw new DomainException(nameof(CpuPercent), "CPU percent must be between 0 and 100.");
        return cpuPercent;
    }

    private static long? ValidateBytes(long? value, string field)
    {
        if (value is null)
            return null;
        if (value < 0)
            throw new DomainException(field, $"{field} cannot be negative.");
        return value;
    }

    private static IReadOnlyList<DiskUsage> ValidateDisks(IReadOnlyList<DiskUsage>? disks)
    {
        if (disks is null)
            return [];

        foreach (var disk in disks)
        {
            if (string.IsNullOrWhiteSpace(disk.Path))
                throw new DomainException(nameof(Disks), "Disk path is required.");
            if (disk.TotalBytes < 0 || disk.AvailableBytes < 0)
                throw new DomainException(nameof(Disks), $"Disk '{disk.Path}' cannot have negative sizes.");
            if (disk.AvailableBytes > disk.TotalBytes)
                throw new DomainException(nameof(Disks), $"Disk '{disk.Path}' has more available than total space.");
        }

        return disks.ToList();
    }
}

public record DiskUsage(string Path, long TotalBytes, long AvailableBytes);
