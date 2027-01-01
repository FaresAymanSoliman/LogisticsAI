using System.ComponentModel.DataAnnotations;
using LogisticsAI.Core.Entities;
using LogisticsAI.Core.Enums;
using LogisticsAI.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace LogisticsAI.Api.Controllers;

public record VehicleData([Required, MaxLength(30)] string PlateNumber, [Required, MaxLength(50)] string VehicleType,
    [MaxLength(100)] string? Model, [Measure] decimal CapacityKg, bool IsActive = true);

[ApiController, Route("api/vehicles"), Authorize(Roles = Access.Dispatch)]
public sealed class VehiclesController(LogisticsDb db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) =>
        Ok(await db.Vehicles.OrderBy(v => v.PlateNumber).Select(v => new
        {
            v.Id, v.PlateNumber, v.VehicleType, v.Model, v.CapacityKg, v.IsActive,
            shipmentId = db.ShipmentAssignments.Where(a => a.VehicleId == v.Id && a.ReleasedAt == null)
                .Select(a => (int?)a.ShipmentId).FirstOrDefault()
        }).ToListAsync(ct));

    [HttpPost]
    public async Task<IActionResult> Create(VehicleData data, CancellationToken ct)
    {
        var vehicle = new Vehicle
        {
            PlateNumber = data.PlateNumber.Trim().ToUpperInvariant(), VehicleType = data.VehicleType.Trim(),
            Model = data.Model?.Trim(), CapacityKg = data.CapacityKg, IsActive = data.IsActive
        };
        db.Vehicles.Add(vehicle);
        await db.SaveChangesAsync(ct);
        return Created($"/api/vehicles/{vehicle.Id}", new { vehicle.Id });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, VehicleData data, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var vehicle = await db.Vehicles.FindAsync([id], ct);
        if (vehicle is null) return NotFound();
        if (await db.ShipmentAssignments.AnyAsync(a => a.VehicleId == id && a.ReleasedAt == null, ct))
            return Problem(statusCode: 409, detail: "Release this vehicle's assignment before editing it.");

        vehicle.PlateNumber = data.PlateNumber.Trim().ToUpperInvariant();
        vehicle.VehicleType = data.VehicleType.Trim();
        vehicle.CapacityKg = data.CapacityKg;
        vehicle.Model = data.Model?.Trim();
        vehicle.IsActive = data.IsActive;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return NoContent();
    }
}
