using Microsoft.EntityFrameworkCore;
using TelecomServiceOrders.Api.Data;
using TelecomServiceOrders.Api.DTOs;
using TelecomServiceOrders.Api.Enums;
using TelecomServiceOrders.Api.Models;

namespace TelecomServiceOrders.Api.Services;

public enum SchedulingOutcome
{
    Success,
    InvalidRequest,
    NotFound,
    Conflict
}

public record SchedulingResult(
    SchedulingOutcome Outcome,
    AppointmentDto? Appointment = null,
    string? Message = null);

public class AppointmentService
{
    private readonly AppDbContext _context;

    public AppointmentService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<SchedulingResult> ScheduleAsync(
        int orderId,
        ScheduleAppointmentDto request,
        bool reschedule = false)
    {
        var startTime = request.StartTime.UtcDateTime;
        var endTime = request.EndTime.UtcDateTime;
        var now = DateTime.UtcNow;

        if (startTime <= now || endTime <= startTime)
        {
            return new SchedulingResult(
                SchedulingOutcome.InvalidRequest,
                Message: "Provide a valid future appointment time.");
        }

        var technician = await _context.Technicians
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == request.TechnicianId);

        if (technician == null)
        {
            return new SchedulingResult(
                SchedulingOutcome.NotFound,
                Message: "Technician not found.");
        }

        if (!technician.IsActive)
        {
            return new SchedulingResult(
                SchedulingOutcome.Conflict,
                Message: "Technician is inactive.");
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var requiredStatus = reschedule
            ? OrderStatus.Scheduled
            : OrderStatus.Created;

        var affectedRows = await _context.ServiceOrders
            .Where(o => o.Id == orderId &&
                        o.Status == requiredStatus)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(o => o.Status, OrderStatus.Scheduled)
                .SetProperty(o => o.UpdatedAt, now));

        if (affectedRows == 0)
        {
            var orderExists = await _context.ServiceOrders
                .AnyAsync(o => o.Id == orderId);

            return orderExists
                ? new SchedulingResult(
                    SchedulingOutcome.Conflict,
                    Message: "The order cannot be scheduled or rescheduled in its current status.")
                : new SchedulingResult(
                    SchedulingOutcome.NotFound,
                    Message: "Service order not found.");
        }

        Appointment appointment;

        if (reschedule)
        {
            var existingAppointment = await _context.Appointments
                .FirstOrDefaultAsync(a =>
                    a.ServiceOrderId == orderId &&
                    !a.IsCompleted &&
                    !a.IsCancelled);

            if (existingAppointment == null)
            {
                return new SchedulingResult(
                    SchedulingOutcome.Conflict,
                    Message: "No active appointment to reschedule.");
            }

            appointment = existingAppointment;
        }
        else
        {
            appointment = new Appointment
            {
                ServiceOrderId = orderId
            };

            _context.Appointments.Add(appointment);

            _context.OrderStatusHistories.Add(new OrderStatusHistory
            {
                ServiceOrderId = orderId,
                PreviousStatus = OrderStatus.Created,
                NewStatus = OrderStatus.Scheduled,
                ChangedAt = now,
                Notes = "Installation appointment scheduled."
            });
        }

        appointment.TechnicianId = request.TechnicianId;
        appointment.StartTime = startTime;
        appointment.EndTime = endTime;

        await _context.SaveChangesAsync();

        await transaction.CommitAsync();

        return new SchedulingResult(
            SchedulingOutcome.Success,
            new AppointmentDto
            {
                Id = appointment.Id,
                ServiceOrderId = appointment.ServiceOrderId,
                TechnicianId = appointment.TechnicianId,
                StartTime = appointment.StartTime,
                EndTime = appointment.EndTime,
                IsCompleted = appointment.IsCompleted,
                IsCancelled = appointment.IsCancelled
            });
    }
}