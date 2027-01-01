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

[ApiController, Authorize, Route("api/shipments/{id:int}")]
public sealed class WorkflowController(ShipmentWorkflow workflow) : ControllerBase
{
    [HttpPost("assignments"), Authorize(Roles = Access.Dispatch)]
    public async Task<IActionResult> Assign(int id, AssignShipment data, CancellationToken ct)
    {
        await workflow.AssignAsync(id, data.RowVersion, data.DriverId, data.VehicleId, data.Note, User.UserId(), ct);
        return NoContent();
    }
}
