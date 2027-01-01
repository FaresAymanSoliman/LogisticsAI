using System.Data;
using LogisticsAI.Core;
using LogisticsAI.Core.Entities;
using LogisticsAI.Core.Enums;
using LogisticsAI.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace LogisticsAI.Api;

public sealed class WorkflowError(int status, string message) : Exception(message)
{
    public int Status { get; } = status;
}

// Keep the read, validation, history and release writes under one transaction.
// The unique indexes remain the final guard for concurrent allocations.
public sealed class ShipmentWorkflow(LogisticsDb db)
{
    public Task AssignAsync(int id, string version, int driverId, int vehicleId,
        string? note, int actor, CancellationToken ct) =>
        MutateAsync(id, version, null, async (shipment, current) =>
        {
            if (shipment.Status == ShipmentStatus.Delayed && current != null)
            {
                if (string.IsNullOrWhiteSpace(note))
                    throw new WorkflowError(400, "Explain why the assignment is changing.");
                if (current.DriverId == driverId && current.VehicleId == vehicleId)
                    throw new WorkflowError(400, "Choose a different driver or vehicle.");
            }
            else if (shipment.Status != ShipmentStatus.Pending || current != null)
                throw new WorkflowError(409, "Only pending or delayed shipments can be assigned.");

            var vehicle = await db.Vehicles.SingleOrDefaultAsync(v => v.Id == vehicleId && v.IsActive, ct);
            if (vehicle == null || !await db.Drivers.AnyAsync(d =>
                d.Id == driverId && d.IsActive && d.User.IsActive && d.User.Role == UserRole.Driver, ct))
                throw new WorkflowError(409, "Choose an active driver and vehicle.");
            if (vehicle.CapacityKg < shipment.WeightKg)
                throw new WorkflowError(400, "Shipment weight exceeds vehicle capacity.");
            if (await db.ShipmentAssignments.AnyAsync(a => a.ReleasedAt == null && a.ShipmentId != id &&
                (a.DriverId == driverId || a.VehicleId == vehicleId), ct))
                throw new WorkflowError(409, "This driver or vehicle is already assigned. Refresh and try again.");

            var now = DateTime.UtcNow;
            if (current == null)
                Record(shipment, ShipmentStatus.Assigned, actor, now, null);
            else
            {
                // Release before inserting to satisfy the filtered indexes. The outer transaction
                // rolls back both writes on failure. Touch the shipment to advance rowversion.
                current.ReleasedAt = now;
                db.Entry(shipment).Property(s => s.Status).IsModified = true;
                await db.SaveChangesAsync(ct);
            }
            shipment.Assignments.Add(new ShipmentAssignment
            {
                DriverId = driverId, VehicleId = vehicleId, AssignedByUserId = actor, AssignedAt = now,
                ReplacesAssignmentId = current?.Id, Note = note?.Trim()
            });
        }, ct);

    public Task ChangeStatusAsync(int id, string version, ShipmentStatus next, string? note,
        int actor, bool driver, CancellationToken ct) =>
        MutateAsync(id, version, driver ? actor : null, (shipment, current) =>
        {
            if (!ShipmentRules.CanTransition(shipment.Status, next, driver))
                throw new WorkflowError(409, $"Cannot move from {shipment.Status} to {next}.");
            if (shipment.Status != ShipmentStatus.Pending && current == null)
                throw new WorkflowError(409, "An active assignment is required.");
            if (next is ShipmentStatus.Delayed or ShipmentStatus.Cancelled && string.IsNullOrWhiteSpace(note))
                throw new WorkflowError(400, "A reason is required for a delay or cancellation.");

            var now = DateTime.UtcNow;
            if (next == ShipmentStatus.PickedUp) shipment.ActualPickupDate = now;
            if (next == ShipmentStatus.Delivered) shipment.ActualDeliveryDate = now;
            if (next is ShipmentStatus.Delivered or ShipmentStatus.Cancelled && current != null)
                current.ReleasedAt = now;
            Record(shipment, next, actor, now, note);
            return Task.CompletedTask;
        }, ct);

    private async Task MutateAsync(int id, string version, int? driverUserId,
        Func<Shipment, ShipmentAssignment?, Task> change, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var shipment = await db.Shipments.Include(s => s.Assignments.Where(a => a.ReleasedAt == null))
            .ThenInclude(a => a.Driver).SingleOrDefaultAsync(s => s.Id == id, ct);
        var current = shipment?.Assignments.SingleOrDefault();
        if (shipment == null || (driverUserId.HasValue && current?.Driver.UserId != driverUserId))
            throw new WorkflowError(404, "Shipment not found.");
        if (Convert.ToBase64String(shipment.RowVersion) != version)
            throw new WorkflowError(409, "Shipment changed. Refresh and try again.");
        await change(shipment, current);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    private static void Record(Shipment shipment, ShipmentStatus next, int actor, DateTime now, string? note)
    {
        shipment.History.Add(new StatusChange
        {
            PreviousStatus = shipment.Status, NewStatus = next, ChangedByUserId = actor,
            ChangedAt = now, Note = note?.Trim()
        });
        shipment.Status = next;
    }
}
