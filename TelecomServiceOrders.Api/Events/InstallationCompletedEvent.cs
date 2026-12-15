namespace TelecomServiceOrders.Api.Events;

public class InstallationCompletedEvent
{
    public Guid EventId { get; set; } = Guid.NewGuid();

    public int ServiceOrderId { get; set; }

    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
}