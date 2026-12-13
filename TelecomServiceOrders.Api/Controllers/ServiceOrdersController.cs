using Microsoft.AspNetCore.Mvc;
using TelecomServiceOrders.Api.DTOs;
using TelecomServiceOrders.Api.Services;

namespace TelecomServiceOrders.Api.Controllers;

[ApiController]
[Route("api/orders")]
public class ServiceOrdersController : ControllerBase
{
    private readonly ServiceOrderService _orderService;

    public ServiceOrdersController(ServiceOrderService orderService)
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
    public async Task<ActionResult<List<ServiceOrderDto>>> GetOrders()
    {
        var orders = await _orderService.GetOrdersAsync();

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
        var result = await _orderService.UpdateOrderAsync(id, request);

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
                message = "Only newly created orders can be updated."
            });
        }

        return Ok(result.Order);
    }

    [HttpPost("{id:int}/cancel")]
    public async Task<ActionResult<ServiceOrderDto>> CancelOrder(int id)
    {
        var result = await _orderService.CancelOrderAsync(id);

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
                message = "Only newly created orders can be cancelled."
            });
        }

        return Ok(result.Order);
    }
}