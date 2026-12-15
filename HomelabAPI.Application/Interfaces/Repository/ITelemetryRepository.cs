using HomelabAPI.Core.Domain;

namespace HomelabAPI.Application.Interfaces.Repository;

public interface ITelemetryRepository
{
    Task AddAsync(TelemetrySample sample);
    Task<TelemetrySample?> GetLatestAsync(Guid deviceId);
    Task<IReadOnlyList<TelemetrySample>> GetHistoryAsync(Guid deviceId, int count);
    Task DeleteOlderThanNewestAsync(Guid deviceId, int keep);
    Task SaveChangesAsync();
}