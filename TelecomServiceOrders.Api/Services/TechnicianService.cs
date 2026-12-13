using Microsoft.EntityFrameworkCore;
using TelecomServiceOrders.Api.Data;
using TelecomServiceOrders.Api.DTOs;
using TelecomServiceOrders.Api.Models;

namespace TelecomServiceOrders.Api.Services;

public class TechnicianService
{
    private readonly AppDbContext _context;

    public TechnicianService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<TechnicianDto?> CreateTechnicianAsync(
        CreateTechnicianDto request)
    {
        var employeeNumber =
            request.EmployeeNumber.Trim().ToUpperInvariant();

        var exists = await _context.Technicians
            .AnyAsync(t => t.EmployeeNumber == employeeNumber);

        if (exists)
        {
            return null;
        }

        var technician = new Technician
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            EmployeeNumber = employeeNumber,
            IsActive = true
        };

        _context.Technicians.Add(technician);

        await _context.SaveChangesAsync();

        return MapTechnician(technician);
    }

    public async Task<List<TechnicianDto>> GetTechniciansAsync()
    {
        var technicians = await _context.Technicians
            .AsNoTracking()
            .OrderBy(t => t.LastName)
            .ToListAsync();

        return technicians.Select(MapTechnician).ToList();
    }

    public async Task<TechnicianDto?> GetTechnicianAsync(int id)
    {
        var technician = await _context.Technicians
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id);

        return technician == null
            ? null
            : MapTechnician(technician);
    }

    private static TechnicianDto MapTechnician(
        Technician technician)
    {
        return new TechnicianDto
        {
            Id = technician.Id,
            FirstName = technician.FirstName,
            LastName = technician.LastName,
            EmployeeNumber = technician.EmployeeNumber,
            IsActive = technician.IsActive
        };
    }
}