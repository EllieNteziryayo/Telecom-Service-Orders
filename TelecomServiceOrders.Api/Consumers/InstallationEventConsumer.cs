using System.Text.Json;
using Confluent.Kafka;
using TelecomServiceOrders.Api.Events;
using TelecomServiceOrders.Api.Services;

namespace TelecomServiceOrders.Api.Consumers;

public class InstallationEventConsumer : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<InstallationEventConsumer> _logger;

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    public InstallationEventConsumer(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<InstallationEventConsumer> logger)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {

        if (!_configuration.GetValue<bool>("Kafka:Enabled"))
        {
            return;
        }

        var config = new ConsumerConfig
        {
            BootstrapServers =
        _configuration["Kafka:BootstrapServers"]
        ?? "127.0.0.1:9092",

            BrokerAddressFamily = BrokerAddressFamily.V4,

            GroupId = _configuration["Kafka:GroupId"]
        ?? "telecom-installation-consumers",

            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false
        };

        var topic = _configuration["Kafka:Topic"]
            ?? "installation-completed";

        using var consumer =
            new ConsumerBuilder<string, string>(config).Build();

        consumer.Subscribe(topic);

        _logger.LogInformation(
            "Kafka consumer started. Listening to {Topic}.",
            topic);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                ConsumeResult<string, string> result;

                try
                {
                    result = consumer.Consume(stoppingToken);
                }
                catch (ConsumeException ex)
                    when (!ex.Error.IsFatal)
                {
                    _logger.LogWarning(
                        ex, "Kafka consumption error.");

                    await Task.Delay(2000, stoppingToken);
                    continue;
                }

                try
                {
                    await ProcessEventAsync(
                        result.Message.Value);

                    consumer.Commit(result);
                }
                catch (Exception ex)
                    when (!stoppingToken.IsCancellationRequested)
                {
                    _logger.LogError(
                        ex,
                        "Failed to process Kafka event. Retrying offset {Offset}.",
                        result.Offset);

                    consumer.Seek(result.TopicPartitionOffset);

                    await Task.Delay(2000, stoppingToken);
                }
            }
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation(
                "Kafka consumer is stopping.");
        }
        finally
        {
            consumer.Close();
        }
    }

    private async Task ProcessEventAsync(string message)
    {
        InstallationCompletedEvent? installationEvent;

        try
        {
            installationEvent =
                JsonSerializer.Deserialize<InstallationCompletedEvent>(
                    message,
                    JsonOptions);
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(
                ex, "Invalid Kafka event JSON.");

            return;
        }

        if (installationEvent == null ||
            installationEvent.EventId == Guid.Empty ||
            installationEvent.ServiceOrderId <= 0)
        {
            _logger.LogWarning(
                "Invalid installation completion event.");

            return;
        }

        using var scope = _scopeFactory.CreateScope();

        var orderService = scope.ServiceProvider
            .GetRequiredService<ServiceOrderService>();

        var result = await orderService
            .CompleteInstallationAsync(
                installationEvent.ServiceOrderId);

        if (result.Order == null)
        {
            _logger.LogWarning(
                "Order {OrderId} was not found.",
                installationEvent.ServiceOrderId);

            return;
        }

        if (result.Conflict)
        {
            if (result.Order.Status == "InstallationCompleted" ||
                result.Order.Status == "Active")
            {
                _logger.LogInformation(
                    "Duplicate completion event {EventId} ignored for order {OrderId}.",
                    installationEvent.EventId,
                    installationEvent.ServiceOrderId);
            }
            else
            {
                _logger.LogWarning(
                    "Completion event rejected for order {OrderId} in status {Status}.",
                    installationEvent.ServiceOrderId,
                    result.Order.Status);
            }

            return;
        }

        _logger.LogInformation(
            "Processed installation event {EventId}. Order {OrderId} installation completed.",
            installationEvent.EventId,
            installationEvent.ServiceOrderId);
    }
}