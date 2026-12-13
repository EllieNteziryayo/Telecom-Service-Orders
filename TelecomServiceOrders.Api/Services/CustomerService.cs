using Microsoft.EntityFrameworkCore;
using TelecomServiceOrders.Api.Data;
using TelecomServiceOrders.Api.DTOs;
using TelecomServiceOrders.Api.Models;

namespace TelecomServiceOrders.Api.Services;

public class CustomerService
{
    private readonly AppDbContext _context;

    public CustomerService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<CustomerDto?> CreateCustomerAsync(
        CreateCustomerDto request)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        var exists = await _context.Customers
            .AnyAsync(c => c.Email == email);

        if (exists)
        {
            return null;
        }

        var customer = new Customer
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = email,
            PhoneNumber = request.PhoneNumber.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _context.Customers.Add(customer);

        await _context.SaveChangesAsync();

        return MapCustomer(customer);
    }

    public async Task<CustomerDto?> GetCustomerAsync(int id)
    {
        var customer = await _context.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);

        return customer == null ? null : MapCustomer(customer);
    }

    public async Task<ServiceAddressDto?> CreateAddressAsync(
        int customerId,
        CreateServiceAddressDto request)
    {
        var customerExists = await _context.Customers
            .AnyAsync(c => c.Id == customerId);

        if (!customerExists)
        {
            return null;
        }

        var address = new ServiceAddress
        {
            CustomerId = customerId,
            Street = request.Street.Trim(),
            City = request.City.Trim(),
            State = request.State.Trim().ToUpperInvariant(),
            ZipCode = request.ZipCode.Trim()
        };

        _context.ServiceAddresses.Add(address);

        await _context.SaveChangesAsync();

        return new ServiceAddressDto
        {
            Id = address.Id,
            CustomerId = address.CustomerId,
            Street = address.Street,
            City = address.City,
            State = address.State,
            ZipCode = address.ZipCode
        };
    }

    private static CustomerDto MapCustomer(Customer customer)
    {
        return new CustomerDto
        {
            Id = customer.Id,
            FirstName = customer.FirstName,
            LastName = customer.LastName,
            Email = customer.Email,
            PhoneNumber = customer.PhoneNumber,
            CreatedAt = customer.CreatedAt
        };
    }
}