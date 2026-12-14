using Microsoft.AspNetCore.Mvc;
using TelecomServiceOrders.Api.DTOs;
using TelecomServiceOrders.Api.Enums;
using TelecomServiceOrders.Api.Services;

namespace TelecomServiceOrders.Api.Controllers;

[ApiController]
[Route("api/orders")]
public class ServiceOrdersController : ControllerBase
{
    private readonly ServiceOrderService _orderService;

    public ServiceOrdersController(
        ServiceOrderService orderService)
    {
        _orderService = orderService;
    }

    [HttpPost]
    public async Task<ActionResult<ServiceOrderDto>> CreateOrder(
        CreateServiceOrderDto request)
    {
        var order = await _orderService.CreateOrderAsync(request);

        if (order == null)
        {
            return BadRequest(new
            {
                message =
                    "The customer or associated service address is invalid."
            });
        }

        return CreatedAtAction(
            nameof(GetOrder),
            new { id = order.Id },
            order);
    }

    [HttpGet]
    public async Task<ActionResult<List<ServiceOrderDto>>> GetOrders(
        [FromQuery] string? status = null)
    {
        OrderStatus? orderStatus = null;

        if (status != null)
        {
            var validName = Enum.GetNames<OrderStatus>()
                .Any(name => name.Equals(
                    status,
                    StringComparison.OrdinalIgnoreCase));

            if (!validName ||
                !Enum.TryParse<OrderStatus>(
                    status, true, out var parsedStatus))
            {
                return BadRequest(new
                {
                    message = "Invalid order status."
                });
            }

            orderStatus = parsedStatus;
        }

        var orders = await _orderService
            .GetOrdersAsync(orderStatus);

        return Ok(orders);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ServiceOrderDto>> GetOrder(int id)
    {
        var order = await _orderService.GetOrderAsync(id);

        if (order == null)
        {
            return NotFound(new
            {
                message = "Service order not found."
            });
        }

        return Ok(order);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ServiceOrderDto>> UpdateOrder(
        int id,
        UpdateServiceOrderDto request)
    {
        var result = await _orderService
            .UpdateOrderAsync(id, request);

        return HandleOrderResult(
            result,
            "Only newly created orders can be updated.");
    }

    [HttpPost("{id:int}/complete")]
    public async Task<ActionResult<ServiceOrderDto>>
        CompleteInstallation(int id)
    {
        var result = await _orderService
            .CompleteInstallationAsync(id);

        return HandleOrderResult(
            result,
            "Only scheduled orders with an active appointment can be completed.");
    }

    [HttpPost("{id:int}/activate")]
    public async Task<ActionResult<ServiceOrderDto>> ActivateOrder(int id)
    {
        var result = await _orderService
            .ActivateOrderAsync(id);

        return HandleOrderResult(
            result,
            "Installation must be completed before service activation.");
    }

    [HttpPost("{id:int}/cancel")]
    public async Task<ActionResult<ServiceOrderDto>> CancelOrder(int id)
    {
        var result = await _orderService
            .CancelOrderAsync(id);

        return HandleOrderResult(
            result,
            "Only created or scheduled orders can be cancelled.");
    }

    [HttpGet("{id:int}/history")]
    public async Task<ActionResult<List<OrderStatusHistoryDto>>>
        GetOrderHistory(int id)
    {
        var history = await _orderService
            .GetOrderHistoryAsync(id);

        if (history == null)
        {
            return NotFound(new
            {
                message = "Service order not found."
            });
        }

        return Ok(history);
    }

    private ActionResult<ServiceOrderDto> HandleOrderResult(
        (ServiceOrderDto? Order, bool Conflict) result,
        string conflictMessage)
    {
        if (result.Order == null)
        {
            return NotFound(new
            {
                message = "Service order not found."
            });
        }

        if (result.Conflict)
        {
            return Conflict(new
            {
                message = conflictMessage
            });
        }

        return Ok(result.Order);
    }
}