using AutoCare.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace AutoCare.Web.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<ServiceType> ServiceTypes => Set<ServiceType>();
    public DbSet<MaintenanceRecord> MaintenanceRecords => Set<MaintenanceRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(e =>
        {
            e.ToTable("Users");
            e.HasKey(u => u.UserId);
            e.Property(u => u.Name).HasMaxLength(100).IsRequired();
            e.Property(u => u.Email).HasMaxLength(150).IsRequired();
            e.Property(u => u.Password).HasMaxLength(100).IsRequired();
            e.Property(u => u.Role).HasMaxLength(20).IsRequired();
            e.HasIndex(u => u.Email).IsUnique();
        });

        modelBuilder.Entity<Vehicle>(e =>
        {
            e.ToTable("Vehicles");
            e.HasKey(v => v.VehicleId);
            e.Property(v => v.PlateNumber).HasMaxLength(20).IsRequired();
            e.Property(v => v.Model).HasMaxLength(100).IsRequired();
            e.HasIndex(v => v.PlateNumber).IsUnique();

            // User 1 -> N Vehicle. Deleting a user deletes their vehicles.
            e.HasOne(v => v.User)
             .WithMany(u => u.Vehicles)
             .HasForeignKey(v => v.UserId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ServiceType>(e =>
        {
            e.ToTable("Service_Types");
            e.HasKey(t => t.TypeId);
            e.Property(t => t.TypeName).HasMaxLength(100).IsRequired();
        });

        modelBuilder.Entity<MaintenanceRecord>(e =>
        {
            e.ToTable("Maintenance");
            e.HasKey(r => r.RecordId);
            e.Property(r => r.Cost).HasPrecision(10, 2);

            // Vehicle 1 -> N MaintenanceRecord. Deleting a vehicle deletes its history.
            e.HasOne(r => r.Vehicle)
             .WithMany(v => v.Records)
             .HasForeignKey(r => r.VehicleId)
             .OnDelete(DeleteBehavior.Cascade);

            // ServiceType 1 -> N MaintenanceRecord. A type in use cannot be deleted (FR-5).
            e.HasOne(r => r.ServiceType)
             .WithMany(t => t.Records)
             .HasForeignKey(r => r.TypeId)
             .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
