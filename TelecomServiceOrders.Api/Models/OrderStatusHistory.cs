using TelecomServiceOrders.Api.Enums;

namespace TelecomServiceOrders.Api.Models;

public class OrderStatusHistory
{
    public int Id { get; set; }

    public int ServiceOrderId { get; set; }

    public ServiceOrder ServiceOrder { get; set; } = null!;

    public OrderStatus? PreviousStatus { get; set; }

    public OrderStatus NewStatus { get; set; }

    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;

    public string Notes { get; set; } = string.Empty;
}