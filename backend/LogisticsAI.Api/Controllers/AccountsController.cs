using System.ComponentModel.DataAnnotations;
using System.Data;
using LogisticsAI.Core.Entities;
using LogisticsAI.Core.Enums;
using LogisticsAI.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace LogisticsAI.Api.Controllers;

public record Login([Required, EmailAddress, MaxLength(255)] string Email, [Required, MaxLength(128)] string Password);
public record NewUser([Required, MaxLength(150)] string FullName,
    [Required, EmailAddress, MaxLength(255)] string Email, [Required, StringLength(128, MinimumLength = 12)] string Password,
    [Required, EnumDataType(typeof(UserRole))] UserRole? Role);
public record Activation([Required] bool? IsActive);

[ApiController, Route("api/users"), Authorize(Roles = "Admin")]
public sealed class AccountsController(LogisticsDb db, IPasswordHasher<User> hasher, SigningCredentials credentials)
    : ControllerBase
{
    [HttpPost("/api/auth/login"), AllowAnonymous, EnableRateLimiting("public")]
    public async Task<IActionResult> SignIn(Login input, CancellationToken ct)
    {
        var email = input.Email.Trim().ToLowerInvariant();
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == email, ct);
        if (user is null || !user.IsActive ||
            hasher.VerifyHashedPassword(user, user.PasswordHash, input.Password) == PasswordVerificationResult.Failed)
            return Unauthorized();

        var expires = DateTime.UtcNow.AddHours(1);
        Response.Headers.CacheControl = "no-store";
        return Ok(new { token = Access.Issue(user, credentials, expires), expires, user.Id, user.FullName, user.Role });
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) =>
        Ok(await db.Users.OrderBy(u => u.FullName).Select(u =>
            new { u.Id, u.FullName, u.Email, u.Role, u.IsActive, u.CreatedAt }).ToListAsync(ct));

    [HttpPost]
    public async Task<IActionResult> Create(NewUser input, CancellationToken ct)
    {
        var user = new User
        {
            Email = input.Email.Trim().ToLowerInvariant(), FullName = input.FullName.Trim(), Role = input.Role!.Value
        };
        user.PasswordHash = hasher.HashPassword(user, input.Password);
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
        return Created($"/api/users/{user.Id}", new { user.Id });
    }

    [HttpPut("{id:int}/activation")]
    public async Task<IActionResult> Activate(int id, Activation input, CancellationToken ct)
    {
        if (id == User.UserId() && input.IsActive == false)
            return Problem(statusCode: 409, detail: "You cannot disable your own account.");

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var user = await db.Users.FindAsync([id], ct);
        if (user == null) return NotFound();
        if (input.IsActive == false && await db.ShipmentAssignments.AnyAsync(
                a => a.Driver.UserId == id && a.ReleasedAt == null, ct))
            return Problem(statusCode: 409, detail: "Release this driver's assignment first.");

        user.IsActive = input.IsActive!.Value;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return NoContent();
    }
}
