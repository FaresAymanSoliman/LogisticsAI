using System.ComponentModel.DataAnnotations;
using LogisticsAI.Core.Entities;
using LogisticsAI.Core.Enums;
using LogisticsAI.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.RateLimiting;

namespace LogisticsAI.Api.Controllers;

public record PublicEvent(ShipmentStatus Status, DateTime ChangedAt);
public record TrackingResult(string TrackingNumber, ShipmentStatus Status, string OriginCity, string DestinationCity,
    DateTime EstimatedDeliveryDate, List<PublicEvent> History);

[ApiController, Route("api/tracking"), AllowAnonymous, EnableRateLimiting("public")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class TrackingController(LogisticsDb db) : ControllerBase
{
    [HttpGet("{number}")]
    public async Task<ActionResult<TrackingResult>> Track([MaxLength(50)] string number, CancellationToken ct)
    {
        var key = number.Trim().ToUpperInvariant();
        var result = await db.Shipments.AsNoTracking().Where(x => x.TrackingNumber == key)
            .Select(x => new TrackingResult(x.TrackingNumber, x.Status, x.OriginCity, x.DestinationCity,
                x.EstimatedDeliveryDate, x.History.OrderBy(h => h.Id)
                    .Select(h => new PublicEvent(h.NewStatus, h.ChangedAt)).ToList()))
            .SingleOrDefaultAsync(ct);
        return result is null ? NotFound() : Ok(result);
    }
}
