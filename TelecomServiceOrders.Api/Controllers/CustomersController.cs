using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TelecomServiceOrders.Api.DTOs;
using TelecomServiceOrders.Api.Services;

namespace TelecomServiceOrders.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CustomersController : ControllerBase
{
    private readonly CustomerService _customerService;

    public CustomersController(CustomerService customerService)
    {
        _customerService = customerService;
    }

    [HttpPost]
    public async Task<ActionResult<CustomerDto>> CreateCustomer(
        CreateCustomerDto request)
    {
        try
        {
            var customer = await _customerService
                .CreateCustomerAsync(request);

            if (customer == null)
            {
                return Conflict(new
                {
                    message = "A customer with this email already exists."
                });
            }

            return CreatedAtAction(
                nameof(GetCustomer),
                new { id = customer.Id },
                customer);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is PostgresException pg
                  && pg.SqlState == PostgresErrorCodes.UniqueViolation
                  && pg.ConstraintName == "IX_Customers_Email")
        {
            return Conflict(new
            {
                message = "A customer with this email already exists."
            });
        }
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CustomerDto>> GetCustomer(int id)
    {
        var customer = await _customerService.GetCustomerAsync(id);

        if (customer == null)
        {
            return NotFound(new
            {
                message = "Customer not found."
            });
        }

        return Ok(customer);
    }

    [HttpPost("{id:int}/addresses")]
    public async Task<ActionResult<ServiceAddressDto>> CreateAddress(
        int id,
        CreateServiceAddressDto request)
    {
        var address = await _customerService
            .CreateAddressAsync(id, request);

        if (address == null)
        {
            return NotFound(new
            {
                message = "Customer not found."
            });
        }

        return StatusCode(StatusCodes.Status201Created, address);
    }
}