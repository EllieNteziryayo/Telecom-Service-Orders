using Microsoft.EntityFrameworkCore;
using TelecomServiceOrders.Api.Models;

namespace TelecomServiceOrders.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<ServiceAddress> ServiceAddresses => Set<ServiceAddress>();

    public DbSet<ServiceOrder> ServiceOrders => Set<ServiceOrder>();

    public DbSet<Technician> Technicians => Set<Technician>();

    public DbSet<Appointment> Appointments => Set<Appointment>();

    public DbSet<OrderStatusHistory> OrderStatusHistories
        => Set<OrderStatusHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Customer>()
            .HasIndex(c => c.Email)
            .IsUnique();

        modelBuilder.Entity<Customer>()
            .Property(c => c.Email)
            .HasMaxLength(254);

        modelBuilder.Entity<Technician>()
            .HasIndex(t => t.EmployeeNumber)
            .IsUnique();

        modelBuilder.Entity<Customer>()
            .HasMany(c => c.ServiceAddresses)
            .WithOne(a => a.Customer)
            .HasForeignKey(a => a.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Customer>()
            .HasMany(c => c.ServiceOrders)
            .WithOne(o => o.Customer)
            .HasForeignKey(o => o.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ServiceAddress>()
            .HasAlternateKey(a => new { a.Id, a.CustomerId });

        modelBuilder.Entity<ServiceAddress>()
            .HasMany(a => a.ServiceOrders)
            .WithOne(o => o.ServiceAddress)
            .HasForeignKey(o => new { o.ServiceAddressId, o.CustomerId })
            .HasPrincipalKey(a => new { a.Id, a.CustomerId })
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ServiceOrder>()
            .Property(o => o.Status)
            .HasConversion<string>();

        modelBuilder.Entity<ServiceOrder>()
            .HasOne(o => o.Appointment)
            .WithOne(a => a.ServiceOrder)
            .HasForeignKey<Appointment>(a => a.ServiceOrderId);

        modelBuilder.Entity<Technician>()
            .HasMany(t => t.Appointments)
            .WithOne(a => a.Technician)
            .HasForeignKey(a => a.TechnicianId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Appointment>()
            .ToTable("Appointments", table =>
                table.HasCheckConstraint(
                    "CK_Appointment_Time",
                    "\"EndTime\" > \"StartTime\""));

        modelBuilder.Entity<ServiceOrder>()
            .HasMany(o => o.StatusHistory)
            .WithOne(h => h.ServiceOrder)
            .HasForeignKey(h => h.ServiceOrderId);

        modelBuilder.Entity<OrderStatusHistory>()
            .Property(h => h.PreviousStatus)
            .HasConversion<string>();

        modelBuilder.Entity<OrderStatusHistory>()
            .Property(h => h.NewStatus)
            .HasConversion<string>();
    }
}