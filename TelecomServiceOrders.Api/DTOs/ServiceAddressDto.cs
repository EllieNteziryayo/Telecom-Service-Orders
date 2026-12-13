namespace TelecomServiceOrders.Api.DTOs;

public class ServiceAddressDto
{
    public int Id { get; set; }

    public int CustomerId { get; set; }

    public string Street { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public string State { get; set; } = string.Empty;

    public string ZipCode { get; set; } = string.Empty;
}