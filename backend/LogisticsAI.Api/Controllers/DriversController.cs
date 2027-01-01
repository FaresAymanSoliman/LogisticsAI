using System.ComponentModel.DataAnnotations;
using LogisticsAI.Core.Entities;
using LogisticsAI.Core.Enums;
using LogisticsAI.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace LogisticsAI.Api.Controllers;

public record RegisterDriver([Range(1, int.MaxValue)] int UserId,
    [Required, MaxLength(50)] string LicenseNumber, [Required, MaxLength(30)] string PhoneNumber);
public record EditDriver([Required, MaxLength(50)] string LicenseNumber,
    [Required, MaxLength(30)] string PhoneNumber, [Required] bool? IsActive);

[ApiController, Route("api/drivers"), Authorize(Roles = Access.Dispatch)]
public sealed class DriversController(LogisticsDb db) : ControllerBase
{
    [HttpGet("accounts")]
    public async Task<IActionResult> Accounts(CancellationToken ct) =>
        Ok(await db.Users.Where(u => u.Role == UserRole.Driver && u.IsActive &&
            !db.Drivers.Any(d => d.UserId == u.Id)).OrderBy(u => u.FullName)
            .Select(u => new { u.Id, u.FullName, u.Email }).ToListAsync(ct));

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) =>
        Ok(await db.Drivers.OrderBy(d => d.User.FullName).Select(d => new
        {
            d.Id, d.UserId, d.User.FullName, d.LicenseNumber, d.PhoneNumber, d.IsActive,
            accountActive = d.User.IsActive,
            shipmentId = db.ShipmentAssignments.Where(a => a.DriverId == d.Id && a.ReleasedAt == null)
                .Select(a => (int?)a.ShipmentId).FirstOrDefault()
        }).ToListAsync(ct));

    [HttpPost]
    public async Task<IActionResult> Create(RegisterDriver data, CancellationToken ct)
    {
        if (!await db.Users.AnyAsync(u => u.Id == data.UserId && u.Role == UserRole.Driver && u.IsActive, ct))
            return Problem(statusCode: 400, detail: "Select an active driver account.");
        var driver = new Driver
        {
            UserId = data.UserId, LicenseNumber = data.LicenseNumber.Trim().ToUpperInvariant(),
            PhoneNumber = data.PhoneNumber.Trim()
        };
        db.Drivers.Add(driver);
        await db.SaveChangesAsync(ct);
        return Created($"/api/drivers/{driver.Id}", new { driver.Id });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, EditDriver data, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var driver = await db.Drivers.FindAsync([id], ct);
        if (driver is null) return NotFound();
        if (data.IsActive == false && await db.ShipmentAssignments.AnyAsync(a =>
                a.DriverId == id && a.ReleasedAt == null, ct))
            return Problem(statusCode: 409, detail: "Release this driver's assignment first.");
        driver.IsActive = data.IsActive!.Value;
        driver.LicenseNumber = data.LicenseNumber.Trim().ToUpperInvariant();
        driver.PhoneNumber = data.PhoneNumber.Trim();
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return NoContent();
    }
}
