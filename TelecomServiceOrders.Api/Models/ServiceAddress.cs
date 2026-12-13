namespace TelecomServiceOrders.Api.Models;

public class ServiceAddress
{
    public int Id { get; set; }

    public int CustomerId { get; set; }

    public Customer Customer { get; set; } = null!;

    public string Street { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public string State { get; set; } = string.Empty;

    public string ZipCode { get; set; } = string.Empty;

    public ICollection<ServiceOrder> ServiceOrders { get; set; }
        = new List<ServiceOrder>();
}