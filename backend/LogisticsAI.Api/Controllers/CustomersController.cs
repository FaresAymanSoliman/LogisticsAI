using System.ComponentModel.DataAnnotations;
using LogisticsAI.Core.Entities;
using LogisticsAI.Core.Enums;
using LogisticsAI.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LogisticsAI.Api.Controllers;

public record CustomerData([Required, MaxLength(150)] string FullName, [EmailAddress, MaxLength(255)] string? Email,
    [Required, MaxLength(30)] string PhoneNumber, [Required, MaxLength(500)] string Address);

[ApiController, Route("api/customers"), Authorize(Roles = Access.Dispatch)]
public sealed class CustomersController(LogisticsDb db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) =>
        Ok(await db.Customers.OrderBy(x => x.FullName).Select(x =>
            new { x.Id, x.FullName, x.Email, x.PhoneNumber, x.Address }).ToListAsync(ct));

    [HttpPost]
    public async Task<IActionResult> Create(CustomerData data, CancellationToken ct)
    {
        var customer = new Customer
        {
            FullName = data.FullName.Trim(), Email = data.Email?.Trim(), PhoneNumber = data.PhoneNumber.Trim(),
            Address = data.Address.Trim()
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync(ct);
        return Created($"/api/customers/{customer.Id}", new { customer.Id });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, CustomerData data, CancellationToken ct)
    {
        var customer = await db.Customers.FindAsync([id], ct);
        if (customer is null) return NotFound();
        customer.FullName = data.FullName.Trim();
        customer.PhoneNumber = data.PhoneNumber.Trim();
        customer.Address = data.Address.Trim();
        customer.Email = data.Email?.Trim();
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
}
