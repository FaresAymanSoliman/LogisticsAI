using LogisticsAI.Core.Entities;
using LogisticsAI.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace LogisticsAI.Infrastructure;

public sealed class LogisticsDb(DbContextOptions<LogisticsDb> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Driver> Drivers => Set<Driver>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<ShipmentAssignment> ShipmentAssignments => Set<ShipmentAssignment>();
    public DbSet<StatusChange> ShipmentStatusHistory => Set<StatusChange>();
    public DbSet<DelayPrediction> DelayPredictions => Set<DelayPrediction>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        builder.Properties<DateTime>().HaveConversion<UtcConverter>();
        builder.Properties<decimal>().HavePrecision(10, 2);
        builder.Properties<UserRole>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<ShipmentStatus>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<ShippingMethod>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<RiskLevel>().HaveConversion<string>().HaveMaxLength(20);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        var users = builder.Entity<User>();
        users.HasIndex(x => x.Email).IsUnique();
        users.ToTable(t => t.HasCheckConstraint("CK_Users_Role", Allowed<UserRole>("Role")));

        builder.Entity<Customer>().HasOne<User>().WithOne().HasForeignKey<Customer>(x => x.UserId);
        var drivers = builder.Entity<Driver>();
        drivers.HasOne(x => x.User).WithOne().HasForeignKey<Driver>(x => x.UserId);
        drivers.HasIndex(x => x.LicenseNumber).IsUnique();

        var vehicles = builder.Entity<Vehicle>();
        vehicles.HasIndex(x => x.PlateNumber).IsUnique();
        vehicles.ToTable(t => t.HasCheckConstraint("CK_Vehicles_Capacity", "[CapacityKg] > 0"));

        var shipments = builder.Entity<Shipment>();
        shipments.HasAlternateKey(x => x.TrackingNumber);
        shipments.HasIndex(x => x.Status);
        shipments.HasOne<User>().WithMany().HasForeignKey(x => x.CreatedByUserId);
        shipments.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Shipments_Status", Allowed<ShipmentStatus>("Status"));
            t.HasCheckConstraint("CK_Shipments_Method", Allowed<ShippingMethod>("ShippingMethod"));
            t.HasCheckConstraint("CK_Shipments_Size", "[WeightKg] > 0 AND [DistanceKm] > 0");
        });

        var history = builder.Entity<StatusChange>();
        history.HasOne<User>().WithMany().HasForeignKey(x => x.ChangedByUserId);
        history.ToTable(t =>
        {
            t.HasCheckConstraint("CK_History_Previous", Allowed<ShipmentStatus>("PreviousStatus"));
            t.HasCheckConstraint("CK_History_New", Allowed<ShipmentStatus>("NewStatus"));
        });

        var assignments = builder.Entity<ShipmentAssignment>();
        assignments.HasOne<User>().WithMany().HasForeignKey(x => x.AssignedByUserId);
        assignments.HasOne<ShipmentAssignment>().WithMany().HasForeignKey(x => x.ReplacesAssignmentId);
        foreach (var key in new[] { "Driver", "Vehicle", "Shipment" })
        {
            assignments.HasIndex(key + "Id");
            assignments.HasIndex([key + "Id"], "UX_Assignments_Active_" + key)
                .IsUnique().HasFilter("[ReleasedAt] IS NULL");
        }

        var predictions = builder.Entity<DelayPrediction>();
        predictions.HasIndex(x => new { x.ShipmentId, x.PredictedAt });
        predictions.Property(x => x.DelayProbability).HasPrecision(5, 4);
        predictions.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Predictions_Risk", Allowed<RiskLevel>("RiskLevel"));
            t.HasCheckConstraint("CK_Predictions_Probability", "[DelayProbability] BETWEEN 0 AND 1");
            t.HasCheckConstraint("CK_Predictions_Minutes", "[EstimatedDelayMinutes] >= 0");
        });

        foreach (var fk in builder.Model.GetEntityTypes().SelectMany(t => t.GetForeignKeys()))
            fk.DeleteBehavior = DeleteBehavior.Restrict;
    }

    private static string Allowed<T>(string column) where T : struct, Enum =>
        $"[{column}] IN ('{string.Join("','", Enum.GetNames<T>())}')";

    // DATETIME2 loses DateTime.Kind. Restore it before serialization or date arithmetic.
    private sealed class UtcConverter() : ValueConverter<DateTime, DateTime>(
        date => date.ToUniversalTime(), date => DateTime.SpecifyKind(date, DateTimeKind.Utc));
}
