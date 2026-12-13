namespace TelecomServiceOrders.Api.DTOs;

public class TechnicianDto
{
    public int Id { get; set; }

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string EmployeeNumber { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}