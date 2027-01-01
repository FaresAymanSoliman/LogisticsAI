using System.ComponentModel.DataAnnotations;
using LogisticsAI.Core.Entities;
using LogisticsAI.Core.Enums;
using LogisticsAI.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LogisticsAI.Api.Controllers;

[ApiController, Authorize(Roles = Access.Dispatch), Route("api/dashboard")]
public sealed class DashboardController(LogisticsDb db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Summary(CancellationToken ct)
    {
        var counts = await db.Shipments.GroupBy(s => s.Status)
            .Select(g => new { status = g.Key, count = g.Count() }).ToListAsync(ct);
        var byStatus = Enum.GetValues<ShipmentStatus>().ToDictionary(status => status.ToString(),
            status => counts.FirstOrDefault(c => c.status == status)?.count ?? 0);
        var assigned = await db.ShipmentAssignments.CountAsync(a => a.ReleasedAt == null, ct);
        var drivers = await db.Drivers.CountAsync(d => d.IsActive && d.User.IsActive, ct);
        var vehicles = await db.Vehicles.CountAsync(v => v.IsActive, ct);
        var risk = await db.Shipments
            .Where(s => s.Status != ShipmentStatus.Delivered && s.Status != ShipmentStatus.Cancelled)
            .Select(s => s.Predictions.OrderByDescending(p => p.Id).Select(p => (RiskLevel?)p.RiskLevel).FirstOrDefault())
            .CountAsync(level => level == RiskLevel.High, ct);
        var since = DateTime.UtcNow.Date.AddDays(-6);
        var activity = await db.ShipmentStatusHistory.Where(h => h.ChangedAt >= since &&
                (h.NewStatus == ShipmentStatus.Pending || h.NewStatus == ShipmentStatus.Delivered))
            .GroupBy(h => h.ChangedAt.Date).Select(g => new
            {
                date = g.Key, created = g.Count(h => h.NewStatus == ShipmentStatus.Pending),
                delivered = g.Count(h => h.NewStatus == ShipmentStatus.Delivered)
            }).ToListAsync(ct);
        var days = Enumerable.Range(0, 7).Select(i =>
        {
            var date = since.AddDays(i);
            var row = activity.FirstOrDefault(x => x.date == date);
            return new { date, created = row?.created ?? 0, delivered = row?.delivered ?? 0 };
        });
        return Ok(new { total = byStatus.Values.Sum(), byStatus, assigned, drivers, vehicles, highRisk = risk, days });
    }
}
