using System.ComponentModel.DataAnnotations;

namespace TelecomServiceOrders.Api.DTOs;

public class ScheduleAppointmentDto
{
    [Range(1, int.MaxValue)]
    public int TechnicianId { get; set; }

    [Required]
    public DateTimeOffset StartTime { get; set; }

    [Required]
    public DateTimeOffset EndTime { get; set; }
}