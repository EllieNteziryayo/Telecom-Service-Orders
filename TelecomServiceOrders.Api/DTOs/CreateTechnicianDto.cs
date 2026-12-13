using System.ComponentModel.DataAnnotations;

namespace TelecomServiceOrders.Api.DTOs;

public class CreateTechnicianDto
{
    [Required]
    [StringLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string EmployeeNumber { get; set; } = string.Empty;
}