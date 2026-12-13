using System.ComponentModel.DataAnnotations;

namespace TelecomServiceOrders.Api.DTOs;

public class CreateServiceOrderDto
{
    [Range(1, int.MaxValue)]
    public int CustomerId { get; set; }

    [Range(1, int.MaxValue)]
    public int ServiceAddressId { get; set; }

    [Required]
    [StringLength(100)]
    public string InternetPlan { get; set; } = string.Empty;
}