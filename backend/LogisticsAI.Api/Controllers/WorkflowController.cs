using System.ComponentModel.DataAnnotations;
using LogisticsAI.Core.Entities;
using LogisticsAI.Core.Enums;
using LogisticsAI.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LogisticsAI.Api.Controllers;

public record AssignShipment([Range(1, int.MaxValue)] int DriverId, [Range(1, int.MaxValue)] int VehicleId,
    [Required, MaxLength(20)] string RowVersion, [MaxLength(1000)] string? Note);

public record ChangeStatus([Required, EnumDataType(typeof(ShipmentStatus))] ShipmentStatus? Status,
    [Required, MaxLength(20)] string RowVersion, [MaxLength(1000)] string? Note);

[ApiController, Authorize, Route("api/shipments/{id:int}")]
public sealed class WorkflowController(ShipmentWorkflow workflow) : ControllerBase
{
    [HttpPost("status")]
    public async Task<IActionResult> UpdateStatus(int id, ChangeStatus data, CancellationToken ct)
    {
        await workflow.ChangeStatusAsync(id, data.RowVersion, data.Status!.Value, data.Note,
            User.UserId(), User.IsInRole("Driver"), ct);
        return NoContent();
    }

    [HttpPost("assignments"), Authorize(Roles = Access.Dispatch)]
    public async Task<IActionResult> Assign(int id, AssignShipment data, CancellationToken ct)
    {
        await workflow.AssignAsync(id, data.RowVersion, data.DriverId, data.VehicleId, data.Note, User.UserId(), ct);
        return NoContent();
    }
}
