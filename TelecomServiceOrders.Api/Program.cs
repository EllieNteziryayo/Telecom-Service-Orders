using Microsoft.EntityFrameworkCore;
using TelecomServiceOrders.Api.Consumers;
using TelecomServiceOrders.Api.Data;
using TelecomServiceOrders.Api.Producers;
using TelecomServiceOrders.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddOpenApi();

builder.Services.AddDbContext<AppDbContext>((services, options) =>
{
    var configuration =
        services.GetRequiredService<IConfiguration>();

    var connectionString =
        configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException(
            "Database connection string is missing.");

    options.UseNpgsql(connectionString);
});

builder.Services.AddScoped<CustomerService>();
builder.Services.AddScoped<ServiceOrderService>();
builder.Services.AddScoped<TechnicianService>();
builder.Services.AddScoped<AppointmentService>();

builder.Services.AddSingleton<InstallationEventProducer>();

builder.Services.AddHostedService<InstallationEventConsumer>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(
            "/openapi/v1.json",
            "Telecom Service Orders API v1");

        options.DocumentTitle = "Telecom Service Orders API";
    });
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program
{
}