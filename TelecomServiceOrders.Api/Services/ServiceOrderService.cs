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

    public async Task<List<ServiceOrderDto>> GetOrdersAsync(
        OrderStatus? status = null)
    {
        var query = _context.ServiceOrders.AsNoTracking();

        if (status.HasValue)
        {
            query = query.Where(o => o.Status == status.Value);
        }

        var orders = await query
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

    public Task<(ServiceOrderDto? Order, bool Conflict)>
        CompleteInstallationAsync(int id)
    {
        return ChangeStatusAsync(
            id,
            OrderStatus.InstallationCompleted,
            "Installation completed.");
    }

    public Task<(ServiceOrderDto? Order, bool Conflict)>
        ActivateOrderAsync(int id)
    {
        return ChangeStatusAsync(
            id,
            OrderStatus.Active,
            "Internet service activated.");
    }

    public Task<(ServiceOrderDto? Order, bool Conflict)>
        CancelOrderAsync(int id)
    {
        return ChangeStatusAsync(
            id,
            OrderStatus.Cancelled,
            "Service order cancelled.");
    }

    private async Task<(ServiceOrderDto? Order, bool Conflict)>
        ChangeStatusAsync(
            int id,
            OrderStatus newStatus,
            string notes)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var order = await _context.ServiceOrders
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null)
        {
            return (null, false);
        }

        var previousStatus = order.Status;

        var validTransition = newStatus switch
        {
            OrderStatus.InstallationCompleted =>
                previousStatus == OrderStatus.Scheduled,

            OrderStatus.Active =>
                previousStatus == OrderStatus.InstallationCompleted,

            OrderStatus.Cancelled =>
                previousStatus == OrderStatus.Created ||
                previousStatus == OrderStatus.Scheduled,

            _ => false
        };

        if (!validTransition)
        {
            return (MapOrder(order), true);
        }

        var now = DateTime.UtcNow;

        var affectedRows = await _context.ServiceOrders
            .Where(o => o.Id == id &&
                        o.Status == previousStatus)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(o => o.Status, newStatus)
                .SetProperty(o => o.UpdatedAt, now));

        if (affectedRows == 0)
        {
            return (await GetOrderAsync(id), true);
        }

        if (newStatus == OrderStatus.InstallationCompleted)
        {
            var completedAppointments = await _context.Appointments
                .Where(a => a.ServiceOrderId == id &&
                            !a.IsCancelled &&
                            !a.IsCompleted)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(a => a.IsCompleted, true));

            if (completedAppointments != 1)
            {
                return (MapOrder(order), true);
            }
        }

        if (newStatus == OrderStatus.Cancelled &&
            previousStatus == OrderStatus.Scheduled)
        {
            var cancelledAppointments = await _context.Appointments
                .Where(a => a.ServiceOrderId == id &&
                            !a.IsCompleted &&
                            !a.IsCancelled)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(a => a.IsCancelled, true));

            if (cancelledAppointments != 1)
            {
                return (MapOrder(order), true);
            }
        }

        _context.OrderStatusHistories.Add(new OrderStatusHistory
        {
            ServiceOrderId = id,
            PreviousStatus = previousStatus,
            NewStatus = newStatus,
            ChangedAt = now,
            Notes = notes
        });

        await _context.SaveChangesAsync();

        var updatedOrder = await GetOrderAsync(id);

        await transaction.CommitAsync();

        return (updatedOrder, false);
    }

    public async Task<List<OrderStatusHistoryDto>?>
        GetOrderHistoryAsync(int id)
    {
        var exists = await _context.ServiceOrders
            .AnyAsync(o => o.Id == id);

        if (!exists)
        {
            return null;
        }

        var history = await _context.OrderStatusHistories
            .AsNoTracking()
            .Where(h => h.ServiceOrderId == id)
            .OrderBy(h => h.ChangedAt)
            .ThenBy(h => h.Id)
            .ToListAsync();

        return history.Select(h => new OrderStatusHistoryDto
        {
            Id = h.Id,
            ServiceOrderId = h.ServiceOrderId,
            PreviousStatus = h.PreviousStatus?.ToString(),
            NewStatus = h.NewStatus.ToString(),
            ChangedAt = h.ChangedAt,
            Notes = h.Notes
        }).ToList();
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