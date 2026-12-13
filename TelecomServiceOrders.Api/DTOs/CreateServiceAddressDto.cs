using System.ComponentModel.DataAnnotations;

namespace TelecomServiceOrders.Api.DTOs;

public class CreateServiceAddressDto
{
    [Required]
    [StringLength(200)]
    public string Street { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string City { get; set; } = string.Empty;

    [Required]
    [RegularExpression("^[A-Z]{2}$")]
    public string State { get; set; } = string.Empty;

    [Required]
    [RegularExpression(@"^\d{5}(-\d{4})?$")]
    public string ZipCode { get; set; } = string.Empty;
}