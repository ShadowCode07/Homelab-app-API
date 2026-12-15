using System.Runtime.InteropServices.ObjectiveC;
using System.Text.Json;
using HomelabAPI.Application.Interfaces.Services;
using HomelabAPI.Core.Domain;
using HomelabAPI.Core.Exceptions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MQTTnet;
using MQTTnet.Protocol;

namespace HomelabAPI.Infrastructure.Mqtt;

public class MqttTelemetryListener : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly MqttOptions _options;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<MqttTelemetryListener> _logger;

    public MqttTelemetryListener(IOptions<MqttOptions> options, IServiceScopeFactory scopeFactory,
        ILogger<MqttTelemetryListener> logger)
    {
        _options = options.Value;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new MqttClientFactory();
        using var client = factory.CreateMqttClient();

        var clientOptions = new MqttClientOptionsBuilder()
            .WithTcpServer(_options.Host, _options.Port)
            .WithClientId(_options.TelemetryClientId)
            .WithCleanSession()
            .Build();

        // QoS 0: the agent publishes telemetry at QoS 0, so asking for more would not help.
        var subscribeOptions = factory.CreateSubscribeOptionsBuilder()
            .WithTopicFilter(_options.TelemetryTopic, MqttQualityOfServiceLevel.AtMostOnce)
            .Build();

        client.ApplicationMessageReceivedAsync += e =>
            HandleMessageAsync(e.ApplicationMessage.Topic, e.ApplicationMessage.ConvertPayloadToString());

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (!await client.TryPingAsync(stoppingToken))
                {
                    await client.ConnectAsync(clientOptions, stoppingToken);
                    await client.SubscribeAsync(subscribeOptions, stoppingToken);
                    _logger.LogInformation("MQTT telemetry listener connected to {Host}:{Port}, subscribed to {Topic}",
                        _options.Host, _options.Port, _options.TelemetryTopic);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "MQTT broker unreachable for telemetry, retrying in 5 s");
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task HandleMessageAsync(string topic, string payload)
    {
        var parts = topic.Split('/');

        if (parts.Length != 3 || !Guid.TryParse(parts[1], out var deviceId))
        {
            _logger.LogWarning("Ignoring MQTT message on {Topic}: no valid device id", topic);
            return;
        }

        TelemetrySample sample;
        try
        {
            var message = JsonSerializer.Deserialize<TelemetryMessage>(payload, JsonOptions);
            if (message is null)
            {
                _logger.LogWarning("Device with {DeviceId} - empty telemetry payload, ignored", deviceId);
                return;
            }

            sample = new TelemetrySample(
                deviceId,
                message.Timestamp,
                message.UptimeSeconds,
                message.CpuPercent,
                message.Memory?.TotalBytes,
                message.Memory?.AvailableBytes,
                disks: message.Disks?.Select(d => new DiskUsage(d.Path, d.TotalBytes, d.AvailableBytes)).ToList() ?? []);
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Device with {DeviceId} - invalid telemetry JSON, ignored", deviceId);
            return;
        }
        catch (DomainException ex)
        {
            _logger.LogWarning(ex, "Device with {DeviceId} - telemetry values rejected by domain rules, ignored", deviceId);
            return;
        }

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<ITelemetryService>();

            var found = await service.RecordAsync(sample);

            if (!found)
            {
                _logger.LogWarning("Device with {DeviceId} - unknown device, telemetry not stored", deviceId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Device with {DeviceId} - error storing telemetry", deviceId);
        }
    }

    private sealed record TelemetryMessage(
        DateTime Timestamp,
        long? UptimeSeconds,
        double? CpuPercent,
        MemoryMessage? Memory,
        List<DiskMessage>? Disks);

    private sealed record MemoryMessage(long TotalBytes, long AvailableBytes);

    private sealed record DiskMessage(string Path, long TotalBytes, long AvailableBytes);
}