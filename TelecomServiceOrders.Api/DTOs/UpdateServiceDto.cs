using System.ComponentModel.DataAnnotations;

namespace TelecomServiceOrders.Api.DTOs;

public class UpdateServiceOrderDto
{
    [Required]
    [StringLength(100)]
    public string InternetPlan { get; set; } = string.Empty;
}