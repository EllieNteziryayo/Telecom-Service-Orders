using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using TelecomServiceOrders.Api.Data;
using TelecomServiceOrders.Api.DTOs;
using Xunit;

namespace TelecomServiceOrders.Tests.IntegrationTests;

public class TelecomApiTests :
    IClassFixture<PostgreSqlTestFixture>
{
    private readonly PostgreSqlTestFixture _fixture;
    private readonly HttpClient _client;

    public TelecomApiTests(PostgreSqlTestFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Client;
    }

    [Fact]
    public async Task CreateCustomer_ValidRequest_ReturnsCreated()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/customers",
            NewCustomer());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task CreateCustomer_DuplicateEmail_ReturnsConflict()
    {
        var customer = NewCustomer();

        var first = await _client.PostAsJsonAsync(
            "/api/customers", customer);

        var second = await _client.PostAsJsonAsync(
            "/api/customers", customer);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task CreateCustomer_InvalidEmail_ReturnsBadRequest()
    {
        var customer = NewCustomer();
        customer.Email = "invalid-email";

        var response = await _client.PostAsJsonAsync(
            "/api/customers", customer);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task CreateOrder_ValidRequest_ReturnsCreated()
    {
        var order = await CreateOrderAsync();

        Assert.True(order.Id > 0);
        Assert.Equal("Created", order.Status);
    }

    [Fact]
    public async Task CreateOrder_InvalidAddress_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/orders",
            new
            {
                customerId = int.MaxValue,
                serviceAddressId = int.MaxValue,
                internetPlan = "500 Mbps Fiber"
            });

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task GetOrder_NonexistentOrder_ReturnsNotFound()
    {
        var response = await _client.GetAsync(
            $"/api/orders/{int.MaxValue}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ScheduleAppointment_ValidRequest_Succeeds()
    {
        var order = await CreateOrderAsync();
        var technician = await CreateTechnicianAsync();

        var booking = NewBooking(technician.Id);

        var response = await ScheduleAsync(
            order.Id, booking);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var updatedOrder = await GetOrderAsync(order.Id);

        Assert.Equal("Scheduled", updatedOrder.Status);
    }

    [Fact]
    public async Task ScheduleAppointment_PastTime_ReturnsBadRequest()
    {
        var order = await CreateOrderAsync();
        var technician = await CreateTechnicianAsync();

        var booking = NewBooking(technician.Id);

        booking.StartTime = DateTimeOffset.UtcNow.AddDays(-1);
        booking.EndTime = booking.StartTime.AddHours(2);

        var response = await ScheduleAsync(order.Id, booking);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        var updatedOrder = await GetOrderAsync(order.Id);

        Assert.Equal("Created", updatedOrder.Status);
    }

    [Fact]
    public async Task ScheduleAppointment_Overlap_ReturnsConflict()
    {
        var firstOrder = await CreateOrderAsync();
        var secondOrder = await CreateOrderAsync();

        var technician = await CreateTechnicianAsync();
        var booking = NewBooking(technician.Id);

        var first = await ScheduleAsync(
            firstOrder.Id, booking);

        var second = await ScheduleAsync(
            secondOrder.Id, booking);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);

        var rejectedOrder = await GetOrderAsync(secondOrder.Id);

        Assert.Equal("Created", rejectedOrder.Status);
    }

    [Fact]
    public async Task ConcurrentBookings_OnlyOneSucceeds()
    {
        var firstOrder = await CreateOrderAsync();
        var secondOrder = await CreateOrderAsync();

        var technician = await CreateTechnicianAsync();
        var booking = NewBooking(technician.Id);

        var responses = await Task.WhenAll(
            ScheduleAsync(firstOrder.Id, booking),
            ScheduleAsync(secondOrder.Id, booking));

        var statusCodes = responses
            .Select(r => (int)r.StatusCode)
            .OrderBy(code => code)
            .ToArray();

        Assert.Equal(new[] { 201, 409 }, statusCodes);

        var first = await GetOrderAsync(firstOrder.Id);
        var second = await GetOrderAsync(secondOrder.Id);

        var orderStatuses = new[]
        {
            first.Status,
            second.Status
        }.OrderBy(status => status).ToArray();

        Assert.Equal(
            new[] { "Created", "Scheduled" },
            orderStatuses);

        using var scope = _fixture.Factory.Services
            .CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var appointments = await context.Appointments
            .CountAsync(a =>
                a.ServiceOrderId == firstOrder.Id ||
                a.ServiceOrderId == secondOrder.Id);

        Assert.Equal(1, appointments);
    }

    [Fact]
    public async Task OrderLifecycle_CompleteAndActivate_Succeeds()
    {
        var order = await CreateOrderAsync();
        var technician = await CreateTechnicianAsync();

        var scheduling = await ScheduleAsync(
            order.Id, NewBooking(technician.Id));

        Assert.Equal(
            HttpStatusCode.Created,
            scheduling.StatusCode);

        var prematureActivation = await _client.PostAsync(
            $"/api/orders/{order.Id}/activate", null);

        Assert.Equal(
            HttpStatusCode.Conflict,
            prematureActivation.StatusCode);

        var completion = await _client.PostAsync(
            $"/api/orders/{order.Id}/complete", null);

        Assert.Equal(HttpStatusCode.OK, completion.StatusCode);

        var activation = await _client.PostAsync(
            $"/api/orders/{order.Id}/activate", null);

        Assert.Equal(HttpStatusCode.OK, activation.StatusCode);

        var updatedOrder = await GetOrderAsync(order.Id);

        Assert.Equal("Active", updatedOrder.Status);

        var history = await _client
            .GetFromJsonAsync<List<OrderStatusHistoryDto>>(
                $"/api/orders/{order.Id}/history");

        Assert.NotNull(history);

        Assert.Equal(
            new[]
            {
                "Created",
                "Scheduled",
                "InstallationCompleted",
                "Active"
            },
            history.Select(h => h.NewStatus).ToArray());

        var cancellation = await _client.PostAsync(
            $"/api/orders/{order.Id}/cancel", null);

        Assert.Equal(
            HttpStatusCode.Conflict,
            cancellation.StatusCode);
    }

    [Fact]
    public async Task CancelScheduledOrder_ReleasesAppointment()
    {
        var order = await CreateOrderAsync();
        var technician = await CreateTechnicianAsync();

        var booking = NewBooking(technician.Id);

        var scheduling = await ScheduleAsync(
            order.Id, booking);

        Assert.Equal(
            HttpStatusCode.Created,
            scheduling.StatusCode);

        var cancellation = await _client.PostAsync(
            $"/api/orders/{order.Id}/cancel", null);

        Assert.Equal(HttpStatusCode.OK, cancellation.StatusCode);

        var cancelledOrder = await GetOrderAsync(order.Id);

        Assert.Equal("Cancelled", cancelledOrder.Status);

        var replacementOrder = await CreateOrderAsync();

        var replacementBooking = await ScheduleAsync(
            replacementOrder.Id, booking);

        Assert.Equal(
            HttpStatusCode.Created,
            replacementBooking.StatusCode);
    }

    private static CreateCustomerDto NewCustomer()
    {
        return new CreateCustomerDto
        {
            FirstName = "Test",
            LastName = "Customer",
            Email = $"test-{Guid.NewGuid():N}@example.com",
            PhoneNumber = "4055550123"
        };
    }

    private async Task<ServiceOrderDto> CreateOrderAsync()
    {
        var customerResponse = await _client.PostAsJsonAsync(
            "/api/customers", NewCustomer());

        customerResponse.EnsureSuccessStatusCode();

        var customer = await customerResponse.Content
            .ReadFromJsonAsync<CustomerDto>();

        Assert.NotNull(customer);

        var addressResponse = await _client.PostAsJsonAsync(
            $"/api/customers/{customer.Id}/addresses",
            new
            {
                street = "123 Test Street",
                city = "Edmond",
                state = "OK",
                zipCode = "73013"
            });

        addressResponse.EnsureSuccessStatusCode();

        var address = await addressResponse.Content
            .ReadFromJsonAsync<ServiceAddressDto>();

        Assert.NotNull(address);

        var orderResponse = await _client.PostAsJsonAsync(
            "/api/orders",
            new
            {
                customerId = customer.Id,
                serviceAddressId = address.Id,
                internetPlan = "500 Mbps Fiber"
            });

        Assert.Equal(
            HttpStatusCode.Created,
            orderResponse.StatusCode);

        var order = await orderResponse.Content
            .ReadFromJsonAsync<ServiceOrderDto>();

        Assert.NotNull(order);

        return order;
    }

    private async Task<TechnicianDto> CreateTechnicianAsync()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/technicians",
            new
            {
                firstName = "Test",
                lastName = "Technician",
                employeeNumber = $"TECH-{Guid.NewGuid():N}"
            });

        response.EnsureSuccessStatusCode();

        var technician = await response.Content
            .ReadFromJsonAsync<TechnicianDto>();

        Assert.NotNull(technician);

        return technician;
    }

    private static ScheduleAppointmentDto NewBooking(
        int technicianId)
    {
        var start = DateTimeOffset.UtcNow.AddDays(2);

        return new ScheduleAppointmentDto
        {
            TechnicianId = technicianId,
            StartTime = start,
            EndTime = start.AddHours(2)
        };
    }

    private Task<HttpResponseMessage> ScheduleAsync(
        int orderId,
        ScheduleAppointmentDto booking)
    {
        return _client.PostAsJsonAsync(
            $"/api/orders/{orderId}/schedule",
            booking);
    }

    private async Task<ServiceOrderDto> GetOrderAsync(int id)
    {
        var order = await _client
            .GetFromJsonAsync<ServiceOrderDto>(
                $"/api/orders/{id}");

        Assert.NotNull(order);

        return order;
    }
}