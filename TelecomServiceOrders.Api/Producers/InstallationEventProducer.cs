using System.Text.Json;
using Confluent.Kafka;
using TelecomServiceOrders.Api.Events;

namespace TelecomServiceOrders.Api.Producers;

public class InstallationEventProducer : IDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly string _topic;
    private readonly ILogger<InstallationEventProducer> _logger;

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    public InstallationEventProducer(
        IConfiguration configuration,
        ILogger<InstallationEventProducer> logger)
    {
        _logger = logger;

        _topic = configuration["Kafka:Topic"]
            ?? "installation-completed";

        var config = new ProducerConfig
        {
            BootstrapServers =
                configuration["Kafka:BootstrapServers"]
                ?? "127.0.0.1:9092",

            BrokerAddressFamily = BrokerAddressFamily.V4,
            Acks = Acks.All,
            EnableIdempotence = true,
            MessageTimeoutMs = 10000
        };

        _producer = new ProducerBuilder<string, string>(
            config).Build();
    }

    public async Task PublishAsync(
        InstallationCompletedEvent installationEvent,
        CancellationToken cancellationToken = default)
    {
        var message = new Message<string, string>
        {
            Key = installationEvent.ServiceOrderId.ToString(),

            Value = JsonSerializer.Serialize(
                installationEvent,
                JsonOptions)
        };

        var result = await _producer.ProduceAsync(
            _topic,
            message,
            cancellationToken);

        _logger.LogInformation(
            "Published installation event {EventId} for order {OrderId} to {Topic} at offset {Offset}",
            installationEvent.EventId,
            installationEvent.ServiceOrderId,
            result.Topic,
            result.Offset);
    }

    public void Dispose()
    {
        _producer.Dispose();
    }
}