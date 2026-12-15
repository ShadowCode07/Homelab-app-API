using HomelabAPI.Application.Interfaces.Repository;
using HomelabAPI.Application.Interfaces.Services;
using HomelabAPI.Core.Domain;

namespace HomelabAPI.Application.Services;


public class TelemetryService : ITelemetryService
{
    private const int MaxSamplesPerDevice = 100;
    
    private readonly ITelemetryRepository _telemetryRepository;
    private readonly IDeviceRepository _deviceRepository;

    public TelemetryService(ITelemetryRepository telemetryRepository, IDeviceRepository deviceRepository)
    {
        _telemetryRepository = telemetryRepository;
        _deviceRepository = deviceRepository;
    }
    
    public async Task<bool> RecordAsync(TelemetrySample sample)
    {
        var device = await _deviceRepository.GetByIdAsync(sample.DeviceId);
        if (device == null)
            return false;
        
        await _telemetryRepository.AddAsync(sample);
        await _telemetryRepository.SaveChangesAsync();
        
        await _telemetryRepository.DeleteOlderThanNewestAsync(sample.DeviceId, MaxSamplesPerDevice);
        await _telemetryRepository.SaveChangesAsync();
        
        return true;
    }

    public Task<TelemetrySample?> GetLatestAsync(Guid deviceId)
        => _telemetryRepository.GetLatestAsync(deviceId);

    public Task<IReadOnlyList<TelemetrySample>> GetHistoryAsync(Guid deviceId)
        => _telemetryRepository.GetHistoryAsync(deviceId, MaxSamplesPerDevice);
}