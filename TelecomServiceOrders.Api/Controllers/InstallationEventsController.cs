using Confluent.Kafka;
using Microsoft.AspNetCore.Mvc;
using TelecomServiceOrders.Api.Events;
using TelecomServiceOrders.Api.Producers;
using TelecomServiceOrders.Api.Services;

namespace TelecomServiceOrders.Api.Controllers;

[ApiController]
[Route("api/orders")]
public class InstallationEventsController : ControllerBase
{
    private readonly InstallationEventProducer _producer;
    private readonly ServiceOrderService _orderService;
    private readonly IConfiguration _configuration;

    public InstallationEventsController(
        InstallationEventProducer producer,
        ServiceOrderService orderService,
        IConfiguration configuration)
    {
        _producer = producer;
        _orderService = orderService;
        _configuration = configuration;
    }

    [HttpPost("{id:int}/complete-async")]
    public async Task<IActionResult> CompleteInstallationAsync(
        int id,
        CancellationToken cancellationToken)
    {
        if (!_configuration.GetValue<bool>("Kafka:Enabled"))
        {
            return StatusCode(503, new
            {
                message = "Kafka integration is disabled."
            });
        }

        var order = await _orderService.GetOrderAsync(id);

        if (order == null)
        {
            return NotFound(new
            {
                message = "Service order not found."
            });
        }

        if (order.Status != "Scheduled")
        {
            return Conflict(new
            {
                message =
                    "Only scheduled orders can be completed."
            });
        }

        var installationEvent =
            new InstallationCompletedEvent
            {
                ServiceOrderId = id
            };

        try
        {
            await _producer.PublishAsync(
                installationEvent,
                cancellationToken);

            return Accepted(new
            {
                eventId = installationEvent.EventId,
                serviceOrderId = id,
                message =
                    "Installation completion event accepted for processing."
            });
        }
        catch (KafkaException)
        {
            return StatusCode(503, new
            {
                message = "Kafka broker is unavailable."
            });
        }
    }
}