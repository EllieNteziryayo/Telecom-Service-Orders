namespace TelecomServiceOrders.Api.DTOs;

public class ServiceOrderDto
{
    public int Id { get; set; }

    public int CustomerId { get; set; }

    public int ServiceAddressId { get; set; }

    public string InternetPlan { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}