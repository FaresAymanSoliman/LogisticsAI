using System.Data;
using System.Security.Cryptography;
using LogisticsAI.Core;
using LogisticsAI.Core.Entities;
using LogisticsAI.Core.Enums;
using LogisticsAI.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static LogisticsAI.Core.Enums.ShipmentStatus;
using static LogisticsAI.Core.Enums.ShippingMethod;

namespace LogisticsAI.Api;

// Explicit development import only. No seed data is added by migrations or normal startup.
public sealed class DemoData(LogisticsDb db, IPasswordHasher<User> hasher, PredictionService predictions)
{
    private const string Dispatcher = "dispatch@demo.logistics.test";
    private static readonly (string Name, string City, int Km)[] Recipients =
    [
        ("Delta Stationery", "Mansoura", 130), ("Mariam Fawzy", "Alexandria", 220),
        ("Oasis Textiles", "Fayoum", 102), ("Tarek Bassem", "Tanta", 94),
        ("Canal Office Supplies", "Ismailia", 128), ("Salma Nabil", "Giza", 18),
        ("Nile Ceramics", "Minya", 249), ("Adel Farouk", "Zagazig", 86),
        ("Horizon Furniture", "Port Said", 198), ("Dina Hamdy", "Suez", 140),
        ("Lotus Books", "Luxor", 660), ("Youssef Gaber", "Aswan", 875)
    ];

    private static readonly string[] Names =
    [
        "Omar Samir", "Nour Khaled", "Karim Adel", "Mona Yasser",
        "Hassan Magdy", "Layla Hany", "Ahmed Nader", "Farah Sherif"
    ];

    private static readonly (string Type, string Model, int Capacity)[] Fleet =
    [
        ("Cargo van", "Ford Transit", 1250), ("Pickup", "Toyota Hilux", 900),
        ("Box truck", "Isuzu NPR", 3500), ("Cargo van", "Renault Master", 1400),
        ("Flatbed", "Mitsubishi Fuso", 4500), ("Panel van", "Fiat Doblo", 750),
        ("Box truck", "Hino 300", 3000), ("Cargo van", "Mercedes Sprinter", 1600)
    ];

    // Each index refers to the arrays above, never to a database identity.
    private record Example(int Recipient, int? Crew, int Kg, ShippingMethod Method,
        int AgeMinutes, int PromiseHours, ShipmentStatus State);

    private static readonly Example[] Examples =
    [
        new(0, 0, 320, Standard, 9200, 24, Delivered),
        new(1, 1, 180, Express, 8430, 10, Delivered),
        new(2, 2, 920, Standard, 7650, 24, Delivered),
        new(3, 3, 340, Express, 6280, 8, Delivered),
        new(4, 4, 1450, Standard, 5090, 24, Delivered),
        new(5, 5, 64, SameDay, 3700, 5, Delivered),
        new(6, 6, 750, Standard, 2980, 24, Delivered),
        new(7, 7, 260, Express, 1760, 12, Delivered),
        new(3, 5, 140, Standard, 980, 24, Cancelled),
        new(8, 4, 1850, Express, 390, 6, Delayed),
        new(10, 2, 990, Express, 255, 8, InTransit),
        new(9, 3, 410, SameDay, 130, 6, InTransit),
        new(1, 1, 230, Express, 75, 12, PickedUp),
        new(0, 0, 380, Standard, 45, 24, Assigned),
        new(11, null, 1280, Express, 26, 12, Pending),
        new(5, null, 48, SameDay, 12, 5, Pending)
    ];

    public async Task SeedAsync(string? firstDriverPassword = null)
    {
        var now = DateTime.UtcNow;
        var registered = now.AddDays(-10);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (await db.Users.AnyAsync(u => u.Email == Dispatcher))
        {
            Console.WriteLine("Demo import marker exists. No records changed.");
            return;
        }
        if (!await db.Users.AnyAsync(u => u.IsActive && u.Role == UserRole.Admin))
            throw new InvalidOperationException("Initialize the database with an administrator first.");
        if (firstDriverPassword != null && (string.IsNullOrWhiteSpace(firstDriverPassword)
            || firstDriverPassword.Length is < 12 or > 128))
            throw new InvalidOperationException("Demo driver password must contain 12–128 characters.");

        // The disabled manager attributes historical events to the demo instead of a real user.
        var dispatcher = Account("Demo Dispatch", Dispatcher, UserRole.Manager, registered);
        dispatcher.IsActive = false;
        db.Users.Add(dispatcher);
        var drivers = Names.Select((name, i) => new Driver
        {
            User = Account(name, $"driver{i + 1}@demo.logistics.test", UserRole.Driver, registered,
                i == 0 ? firstDriverPassword : null),
            PhoneNumber = $"+1 202-555-01{i + 20:D2}", LicenseNumber = $"DEMO-D{i + 1:D3}",
            CreatedAt = registered
        }).ToArray();
        var vehicles = Fleet.Select((v, i) => new Vehicle
        {
            PlateNumber = $"DEMO-{i + 1:D3}", VehicleType = v.Type, Model = v.Model,
            CapacityKg = v.Capacity, CreatedAt = registered
        }).ToArray();
        var customers = Recipients.Select((c, i) => new Customer
        {
            FullName = c.Name, Email = $"customer{i + 1}@demo.logistics.test",
            Address = $"{i + 10} Demo Square, {c.City}", PhoneNumber = $"+1 202-555-01{i:D2}",
            CreatedAt = registered
        }).ToArray();
        db.Drivers.AddRange(drivers);
        db.Vehicles.AddRange(vehicles);
        db.Customers.AddRange(customers);
        await db.SaveChangesAsync();

        var shipments = Examples.Select(example => BuildShipment(example, now, dispatcher.Id,
            customers[example.Recipient], drivers, vehicles)).ToList();
        db.Shipments.AddRange(shipments);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        Console.WriteLine($"Added {customers.Length} customers, {drivers.Length} drivers, " +
            $"{vehicles.Length} vehicles and {shipments.Count} shipments.");

        // Inference runs after commit, outside the database locks. Closed jobs stay historical.
        var open = shipments.Where(s => s.Status is not (Delivered or Cancelled)).ToList();
        var scored = 0;
        foreach (var job in open)
        {
            if (await predictions.PredictAsync(job, CancellationToken.None) == null) break;
            scored++;
        }
        Console.WriteLine($"Predictions recorded for {scored} of {open.Count} open shipments.");
    }

    private User Account(string name, string email, UserRole role, DateTime createdAt, string? password = null)
    {
        var user = new User { FullName = name, Email = email, Role = role, CreatedAt = createdAt };
        user.PasswordHash = hasher.HashPassword(user, password ?? Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
        return user;
    }

    private static Shipment BuildShipment(Example example, DateTime now, int actor, Customer recipient,
        Driver[] drivers, Vehicle[] vehicles)
    {
        var created = now.AddMinutes(-example.AgeMinutes);
        var destination = Recipients[example.Recipient];
        var job = new Shipment
        {
            TrackingNumber = "LA-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(12)),
            CustomerId = recipient.Id, CreatedByUserId = actor, CreatedAt = created,
            OriginAddress = "1 Demo Logistics Park, Cairo", OriginCity = "Cairo",
            DestinationAddress = recipient.Address, DestinationCity = destination.City,
            DistanceKm = destination.Km, WeightKg = example.Kg, ShippingMethod = example.Method,
            EstimatedDeliveryDate = created.AddHours(example.PromiseHours), Status = Pending
        };
        job.History.Add(new StatusChange { NewStatus = Pending, ChangedAt = created, ChangedByUserId = actor });
        if (example.State == Pending) return job;

        var crew = example.Crew ?? throw new InvalidOperationException("Missing demo assignment.");
        if (example.Kg > vehicles[crew].CapacityKg) throw new InvalidOperationException("Demo load exceeds capacity.");
        var assignment = new ShipmentAssignment
        {
            DriverId = drivers[crew].Id, VehicleId = vehicles[crew].Id, AssignedByUserId = actor,
            AssignedAt = created.AddMinutes(15)
        };
        job.Assignments.Add(assignment);
        Record(Assigned, 15);
        if (example.State == Assigned) return job;
        if (example.State == Cancelled)
        {
            assignment.ReleasedAt = Record(Cancelled, 30, "Demo customer requested cancellation before pickup.");
            return job;
        }
        job.ActualPickupDate = Record(PickedUp, 55);
        if (example.State == PickedUp) return job;
        Record(InTransit, 85);
        if (example.State == Delayed)
            Record(Delayed, 310, "Demo route temporarily closed for roadworks.");
        if (example.State == Delivered)
            assignment.ReleasedAt = job.ActualDeliveryDate = Record(Delivered, 100 + destination.Km);
        return job;

        DateTime Record(ShipmentStatus next, int minutes, string? note = null)
        {
            var at = created.AddMinutes(minutes);
            if (at > now || (next != Assigned && !ShipmentRules.CanTransition(job.Status, next, false)))
                throw new InvalidOperationException("Invalid demo timeline.");
            job.History.Add(new StatusChange
            {
                PreviousStatus = job.Status, NewStatus = next, ChangedAt = at, ChangedByUserId = actor, Note = note
            });
            job.Status = next;
            return at;
        }
    }
}
