namespace TelecomServiceOrders.Api.DTOs;

public class AppointmentDto
{
    public int Id { get; set; }

    public int ServiceOrderId { get; set; }

    public int TechnicianId { get; set; }

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    public bool IsCompleted { get; set; }

    public bool IsCancelled { get; set; }
}