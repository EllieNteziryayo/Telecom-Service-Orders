using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TelecomServiceOrders.Api.DTOs;
using TelecomServiceOrders.Api.Services;

namespace TelecomServiceOrders.Api.Controllers;

[ApiController]
[Route("api/orders/{id:int}")]
public class AppointmentsController : ControllerBase
{
    private readonly AppointmentService _appointmentService;

    public AppointmentsController(
        AppointmentService appointmentService)
    {
        _appointmentService = appointmentService;
    }

    [HttpPost("schedule")]
    public async Task<ActionResult<AppointmentDto>>
        ScheduleAppointment(
            int id,
            ScheduleAppointmentDto request)
    {
        return await SaveAppointment(id, request, false);
    }

    [HttpPut("appointment")]
    public async Task<ActionResult<AppointmentDto>>
        RescheduleAppointment(
            int id,
            ScheduleAppointmentDto request)
    {
        return await SaveAppointment(id, request, true);
    }

    private async Task<ActionResult<AppointmentDto>> SaveAppointment(
        int id,
        ScheduleAppointmentDto request,
        bool reschedule)
    {
        try
        {
            var result = await _appointmentService
                .ScheduleAsync(id, request, reschedule);

            return result.Outcome switch
            {
                SchedulingOutcome.Success =>
                    StatusCode(
                        reschedule ? 200 : 201,
                        result.Appointment),

                SchedulingOutcome.InvalidRequest =>
                    BadRequest(new { message = result.Message }),

                SchedulingOutcome.NotFound =>
                    NotFound(new { message = result.Message }),

                SchedulingOutcome.Conflict =>
                    Conflict(new { message = result.Message }),

                _ => StatusCode(500)
            };
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is PostgresException pg
                  && pg.SqlState == "23P01"
                  && pg.ConstraintName ==
                     "EX_Appointments_Technician_Time")
        {
            return Conflict(new
            {
                message =
                    "The technician already has an overlapping appointment."
            });
        }
    }
}