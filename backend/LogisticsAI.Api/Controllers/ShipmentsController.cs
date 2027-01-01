using System.ComponentModel.DataAnnotations;
using LogisticsAI.Core.Entities;
using LogisticsAI.Core.Enums;
using LogisticsAI.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace LogisticsAI.Api.Controllers;

public record ShipmentData(
    [Range(1, int.MaxValue)] int CustomerId,
    [Required, MaxLength(500)] string OriginAddress, [Required, MaxLength(100)] string OriginCity,
    [Required, MaxLength(500)] string DestinationAddress, [Required, MaxLength(100)] string DestinationCity,
    [Measure] decimal DistanceKm, [Measure] decimal WeightKg,
    [Required, EnumDataType(typeof(ShippingMethod))] ShippingMethod? ShippingMethod,
    DateTimeOffset EstimatedDeliveryDate, string? RowVersion = null);

[ApiController, Route("api/shipments"), Authorize]
public sealed class ShipmentsController(LogisticsDb db, PredictionService predictions) : ControllerBase
{
    private IQueryable<Shipment> Visible()
    {
        var shipments = db.Shipments.AsNoTracking();
        if (!User.IsInRole("Driver")) return shipments;
        var userId = User.UserId();
        return shipments.Where(s => s.Assignments.Any(a => a.ReleasedAt == null && a.Driver.UserId == userId));
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct, ShipmentStatus? status = null,
        [MaxLength(100)] string? search = null, [Range(1, 1000000)] int page = 1, [Range(1, 100)] int size = 20,
        bool highRisk = false)
    {
        var query = Visible();
        if (highRisk && User.IsInRole("Driver")) return Forbid();
        if (highRisk) query = query.WithHighRisk();
        if (status.HasValue) query = query.Where(x => x.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.TrackingNumber.Contains(term) || x.Customer.FullName.Contains(term)
                || x.OriginCity.Contains(term) || x.DestinationCity.Contains(term));
        }

        var dispatch = !User.IsInRole("Driver");
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(s => s.Id).Skip((page - 1) * size).Take(size)
            .Select(s => new
            {
                s.Id, s.TrackingNumber, customer = s.Customer.FullName, s.OriginCity, s.DestinationCity,
                s.WeightKg, s.ShippingMethod, s.Status, s.EstimatedDeliveryDate, s.CreatedAt,
                prediction = s.Predictions.Where(p => dispatch).OrderByDescending(p => p.Id)
                    .Select(p => new { p.RiskLevel, p.ModelVersion, p.DelayProbability }).FirstOrDefault(),
                driver = s.Assignments.Where(a => a.ReleasedAt == null).Select(a => a.Driver.User.FullName).FirstOrDefault(),
                plateNumber = s.Assignments.Where(a => a.ReleasedAt == null).Select(a => a.Vehicle.PlateNumber).FirstOrDefault()
            }).ToListAsync(ct);
        return Ok(new { items, total, page, size });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Detail(int id, CancellationToken ct)
    {
        var dispatch = !User.IsInRole("Driver");
        var shipment = await Visible().Where(s => s.Id == id).Select(s => new
        {
            s.Id, s.TrackingNumber, s.CustomerId, customer = s.Customer.FullName, s.Customer.PhoneNumber,
            s.OriginAddress, s.OriginCity, s.DestinationAddress, s.DestinationCity, s.DistanceKm, s.WeightKg,
            s.ShippingMethod, s.Status, s.EstimatedDeliveryDate, s.ActualPickupDate, s.ActualDeliveryDate, s.CreatedAt,
            s.RowVersion,
            predictions = s.Predictions.Where(p => dispatch).OrderByDescending(p => p.Id)
                .Select(p => new { p.DelayProbability, p.RiskLevel, p.PredictedAt, p.EstimatedDelayMinutes, p.ModelVersion }),
            history = s.History.OrderByDescending(h => h.Id).Select(h => new
            {
                h.PreviousStatus, h.NewStatus, h.ChangedAt, note = dispatch ? h.Note : null
            }),
            assignments = s.Assignments.Where(a => dispatch || a.ReleasedAt == null)
                .OrderByDescending(a => a.Id).Select(a => new
                {
                    a.Id, a.DriverId, driver = a.Driver.User.FullName, a.VehicleId, a.Vehicle.PlateNumber,
                    a.AssignedAt, a.ReleasedAt, a.ReplacesAssignmentId, note = dispatch ? a.Note : null
                })
        }).SingleOrDefaultAsync(ct);
        return shipment is null ? NotFound() : Ok(shipment);
    }

    [HttpPost, Authorize(Roles = Access.Dispatch)]
    public async Task<IActionResult> Create(ShipmentData input, CancellationToken ct)
    {
        if (await ValidateShipment(input, ct) is { } error) return error;
        var shipment = new Shipment
        {
            TrackingNumber = "LA-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(12)),
            CreatedByUserId = User.UserId(), CustomerId = input.CustomerId,
            OriginAddress = input.OriginAddress.Trim(), OriginCity = input.OriginCity.Trim(),
            DestinationAddress = input.DestinationAddress.Trim(), DestinationCity = input.DestinationCity.Trim(),
            DistanceKm = input.DistanceKm, WeightKg = input.WeightKg, ShippingMethod = input.ShippingMethod!.Value,
            EstimatedDeliveryDate = input.EstimatedDeliveryDate.UtcDateTime, Status = ShipmentStatus.Pending
        };
        shipment.History.Add(new StatusChange
        {
            NewStatus = shipment.Status, ChangedByUserId = shipment.CreatedByUserId, ChangedAt = shipment.CreatedAt
        });
        db.Shipments.Add(shipment);
        await db.SaveChangesAsync(ct);
        var prediction = await predictions.PredictAsync(shipment, ct);
        return CreatedAtAction(nameof(Detail), new { id = shipment.Id },
            new { shipment.Id, shipment.TrackingNumber, shipment.RowVersion, predicted = prediction != null });
    }

    [HttpPut("{id:int}"), Authorize(Roles = Access.Dispatch)]
    public async Task<IActionResult> Update(int id, ShipmentData input, CancellationToken ct)
    {
        var shipment = await db.Shipments.FindAsync([id], ct);
        if (shipment is null) return NotFound();
        if (shipment.Status != ShipmentStatus.Pending || input.RowVersion != Convert.ToBase64String(shipment.RowVersion))
            return Problem(statusCode: 409, detail: "Only the latest pending shipment can be edited. Refresh first.");
        if (await ValidateShipment(input, ct) is { } error) return error;
        shipment.CustomerId = input.CustomerId;
        shipment.OriginAddress = input.OriginAddress.Trim();
        shipment.OriginCity = input.OriginCity.Trim();
        shipment.DestinationAddress = input.DestinationAddress.Trim();
        shipment.DestinationCity = input.DestinationCity.Trim();
        shipment.DistanceKm = input.DistanceKm;
        shipment.WeightKg = input.WeightKg;
        shipment.ShippingMethod = input.ShippingMethod!.Value;
        shipment.EstimatedDeliveryDate = input.EstimatedDeliveryDate.UtcDateTime;
        await db.SaveChangesAsync(ct);
        var prediction = await predictions.PredictAsync(shipment, ct);
        return Ok(new { shipment.RowVersion, predicted = prediction != null });
    }

    [HttpPost("{id:int}/predictions"), Authorize(Roles = Access.Dispatch)]
    public async Task<IActionResult> Predict(int id, CancellationToken ct)
    {
        var shipment = await db.Shipments.AsNoTracking().SingleOrDefaultAsync(s => s.Id == id, ct);
        if (shipment == null) return NotFound();
        if (shipment.Status is ShipmentStatus.Delivered or ShipmentStatus.Cancelled)
            return Problem(statusCode: 409, detail: "This shipment is closed.");
        return await predictions.PredictAsync(shipment, ct) is null
            ? Problem(statusCode: 503, detail: "Prediction unavailable. Refresh the shipment and retry.")
            : NoContent();
    }

    private async Task<IActionResult?> ValidateShipment(ShipmentData input, CancellationToken ct)
    {
        if (input.EstimatedDeliveryDate <= DateTimeOffset.UtcNow)
            return Problem(statusCode: 400, detail: "Choose an estimated delivery time in the future.");
        if (!await db.Customers.AnyAsync(c => c.Id == input.CustomerId, ct))
            return Problem(statusCode: 400, detail: "Select an existing customer.");
        return null;
    }
}
