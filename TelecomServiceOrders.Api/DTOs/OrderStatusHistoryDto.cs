namespace TelecomServiceOrders.Api.DTOs;

public class OrderStatusHistoryDto
{
    public int Id { get; set; }

    public int ServiceOrderId { get; set; }

    public string? PreviousStatus { get; set; }

    public string NewStatus { get; set; } = string.Empty;

    public DateTime ChangedAt { get; set; }

    public string Notes { get; set; } = string.Empty;
}