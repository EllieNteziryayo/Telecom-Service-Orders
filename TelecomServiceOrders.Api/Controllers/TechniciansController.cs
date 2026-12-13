using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TelecomServiceOrders.Api.DTOs;
using TelecomServiceOrders.Api.Services;

namespace TelecomServiceOrders.Api.Controllers;

[ApiController]
[Route("api/technicians")]
public class TechniciansController : ControllerBase
{
    private readonly TechnicianService _technicianService;

    public TechniciansController(
        TechnicianService technicianService)
    {
        _technicianService = technicianService;
    }

    [HttpPost]
    public async Task<ActionResult<TechnicianDto>> CreateTechnician(
        CreateTechnicianDto request)
    {
        try
        {
            var technician = await _technicianService
                .CreateTechnicianAsync(request);

            if (technician == null)
            {
                return Conflict(new
                {
                    message = "Employee number already exists."
                });
            }

            return CreatedAtAction(
                nameof(GetTechnician),
                new { id = technician.Id },
                technician);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is PostgresException pg
                  && pg.SqlState == PostgresErrorCodes.UniqueViolation
                  && pg.ConstraintName == "IX_Technicians_EmployeeNumber")
        {
            return Conflict(new
            {
                message = "Employee number already exists."
            });
        }
    }

    [HttpGet]
    public async Task<ActionResult<List<TechnicianDto>>> GetTechnicians()
    {
        var technicians = await _technicianService
            .GetTechniciansAsync();

        return Ok(technicians);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TechnicianDto>> GetTechnician(int id)
    {
        var technician = await _technicianService
            .GetTechnicianAsync(id);

        if (technician == null)
        {
            return NotFound(new
            {
                message = "Technician not found."
            });
        }

        return Ok(technician);
    }
}