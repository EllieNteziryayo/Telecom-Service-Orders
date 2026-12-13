namespace TelecomServiceOrders.Api.Models;

public class Appointment
{
    public int Id { get; set; }

    public int ServiceOrderId { get; set; }

    public ServiceOrder ServiceOrder { get; set; } = null!;

    public int TechnicianId { get; set; }

    public Technician Technician { get; set; } = null!;

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    public bool IsCompleted { get; set; }

    public bool IsCancelled { get; set; }
}