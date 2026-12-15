using HomelabAPI.Core.Domain;

namespace HomelabAPI.Application.Interfaces.Services;

public interface ITelemetryService
{
    Task<bool> RecordAsync(TelemetrySample sample);
    Task<TelemetrySample?> GetLatestAsync(Guid deviceId);
    Task<IReadOnlyList<TelemetrySample>> GetHistoryAsync(Guid deviceId);
}