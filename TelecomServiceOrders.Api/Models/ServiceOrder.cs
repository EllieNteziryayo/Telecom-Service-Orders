using TelecomServiceOrders.Api.Enums;

namespace TelecomServiceOrders.Api.Models;

public class ServiceOrder
{
    public int Id { get; set; }

    public int CustomerId { get; set; }

    public Customer Customer { get; set; } = null!;

    public int ServiceAddressId { get; set; }

    public ServiceAddress ServiceAddress { get; set; } = null!;

    public string InternetPlan { get; set; } = string.Empty;

    public OrderStatus Status { get; set; } = OrderStatus.Created;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Appointment? Appointment { get; set; }

    public ICollection<OrderStatusHistory> StatusHistory { get; set; }
        = new List<OrderStatusHistory>();
}