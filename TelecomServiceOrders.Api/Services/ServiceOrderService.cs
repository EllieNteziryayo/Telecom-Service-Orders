using Microsoft.EntityFrameworkCore;
using TelecomServiceOrders.Api.Data;
using TelecomServiceOrders.Api.DTOs;
using TelecomServiceOrders.Api.Enums;
using TelecomServiceOrders.Api.Models;

namespace TelecomServiceOrders.Api.Services;

public class ServiceOrderService
{
    private readonly AppDbContext _context;

    public ServiceOrderService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceOrderDto?> CreateOrderAsync(
        CreateServiceOrderDto request)
    {
        var validAddress = await _context.ServiceAddresses
            .AnyAsync(a =>
                a.Id == request.ServiceAddressId &&
                a.CustomerId == request.CustomerId);

        if (!validAddress)
        {
            return null;
        }

        var now = DateTime.UtcNow;

        var order = new ServiceOrder
        {
            CustomerId = request.CustomerId,
            ServiceAddressId = request.ServiceAddressId,
            InternetPlan = request.InternetPlan.Trim(),
            Status = OrderStatus.Created,
            CreatedAt = now,
            UpdatedAt = now
        };

        order.StatusHistory.Add(new OrderStatusHistory
        {
            PreviousStatus = null,
            NewStatus = OrderStatus.Created,
            ChangedAt = now,
            Notes = "Service order created."
        });

        _context.ServiceOrders.Add(order);

        await _context.SaveChangesAsync();

        return MapOrder(order);
    }

    public async Task<List<ServiceOrderDto>> GetOrdersAsync()
    {
        var orders = await _context.ServiceOrders
            .AsNoTracking()
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

        return orders.Select(MapOrder).ToList();
    }

    public async Task<ServiceOrderDto?> GetOrderAsync(int id)
    {
        var order = await _context.ServiceOrders
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == id);

        return order == null ? null : MapOrder(order);
    }

    public async Task<(ServiceOrderDto? Order, bool Conflict)>
        UpdateOrderAsync(int id, UpdateServiceOrderDto request)
    {
        var plan = request.InternetPlan.Trim();
        var now = DateTime.UtcNow;

        var affectedRows = await _context.ServiceOrders
            .Where(o => o.Id == id &&
                        o.Status == OrderStatus.Created)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(o => o.InternetPlan, plan)
                .SetProperty(o => o.UpdatedAt, now));

        var order = await GetOrderAsync(id);

        return (order, affectedRows == 0 && order != null);
    }

    public async Task<(ServiceOrderDto? Order, bool Conflict)>
        CancelOrderAsync(int id)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var now = DateTime.UtcNow;

        var affectedRows = await _context.ServiceOrders
            .Where(o => o.Id == id &&
                        o.Status == OrderStatus.Created)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(o => o.Status, OrderStatus.Cancelled)
                .SetProperty(o => o.UpdatedAt, now));

        if (affectedRows == 0)
        {
            var existingOrder = await GetOrderAsync(id);

            return (existingOrder, existingOrder != null);
        }

        _context.OrderStatusHistories.Add(new OrderStatusHistory
        {
            ServiceOrderId = id,
            PreviousStatus = OrderStatus.Created,
            NewStatus = OrderStatus.Cancelled,
            ChangedAt = now,
            Notes = "Service order cancelled."
        });

        await _context.SaveChangesAsync();

        var order = await GetOrderAsync(id);

        await transaction.CommitAsync();

        return (order, false);
    }

    private static ServiceOrderDto MapOrder(ServiceOrder order)
    {
        return new ServiceOrderDto
        {
            Id = order.Id,
            CustomerId = order.CustomerId,
            ServiceAddressId = order.ServiceAddressId,
            InternetPlan = order.InternetPlan,
            Status = order.Status.ToString(),
            CreatedAt = order.CreatedAt,
            UpdatedAt = order.UpdatedAt
        };
    }
}