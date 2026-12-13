namespace TelecomServiceOrders.Api.Models;

public class Customer
{
    public int Id { get; set; }

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string PhoneNumber { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ServiceAddress> ServiceAddresses { get; set; }
        = new List<ServiceAddress>();

    public ICollection<ServiceOrder> ServiceOrders { get; set; }
        = new List<ServiceOrder>();
}