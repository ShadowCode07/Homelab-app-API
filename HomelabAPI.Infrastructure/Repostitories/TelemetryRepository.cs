using HomelabAPI.Application.Interfaces.Repository;
using HomelabAPI.Core.Domain;
using HomelabAPI.Infrastructure.Data;
using HomelabAPI.Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HomelabAPI.Infrastructure.Repostitories;

public class TelemetryRepository : ITelemetryRepository
{
    private readonly ApplicationDbContext _context;

    public TelemetryRepository(ApplicationDbContext context)
    {
        _context = context;
    }
    
    public async Task AddAsync(TelemetrySample sample)
        => await _context.TelemetrySamples.AddAsync(TelemetrySampleEntity.FromDomain(sample));

    public async Task<TelemetrySample?> GetLatestAsync(Guid deviceId)
    {
        var sample = await _context.TelemetrySamples
            .AsNoTracking()
            .Where(x => x.DeviceId == deviceId)
            .OrderByDescending(x => x.Timestamp)
            .FirstOrDefaultAsync();

        return sample?.ToDomain();
    }

    public async Task<IReadOnlyList<TelemetrySample>> GetHistoryAsync(Guid deviceId, int count)
    {
        var entities = await _context.TelemetrySamples
            .AsNoTracking()
            .Where(x => x.DeviceId == deviceId)
            .OrderByDescending(x => x.Timestamp)  
            .Take(count)
            .OrderBy(x => x.Timestamp)
            .ToListAsync();

        return entities.Select(e => e.ToDomain()).ToList();
    }

    public async Task DeleteOlderThanNewestAsync(Guid deviceId, int keep)
    {
        var toDelete = await _context.TelemetrySamples
            .Where(x => x.DeviceId == deviceId)
            .OrderByDescending(x => x.Timestamp)
            .Skip(keep)
            .ToListAsync();

        _context.TelemetrySamples.RemoveRange(toDelete);
    }

    public Task SaveChangesAsync()
        => _context.SaveChangesAsync();
}