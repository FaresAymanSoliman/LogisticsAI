using System.Net.Http.Json;
using System.Text.Json;
using LogisticsAI.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;
using static LogisticsAI.Core.Enums.ShipmentStatus;

namespace LogisticsAI.Tests;

public sealed class DemoDataTests : IClassFixture<ApiFixture>
{
    private readonly ApiFixture api;

    public DemoDataTests(ApiFixture api) => this.api = api;

    [Fact]
    public async Task Demo_is_additive_and_repeatable_with_valid_histories_and_driver_access()
    {
        var existing = await api.Create();
        var version = await api.Version(existing);
        var password = Guid.NewGuid().ToString("N");
        await api.SeedDemoAsync(password);
        await api.SeedDemoAsync(Guid.NewGuid().ToString("N"));

        await using var db = api.Database;
        Assert.Equal(version, await api.Version(existing));
        Assert.Equal(13, await db.Customers.CountAsync());
        Assert.Equal(10, await db.Drivers.CountAsync());
        Assert.Equal(11, await db.Vehicles.CountAsync());
        Assert.False((await db.Users.SingleAsync(u => u.Email == "dispatch@demo.logistics.test")).IsActive);
        var jobs = await db.Shipments.Where(s => s.Id != existing)
            .Include(s => s.History).Include(s => s.Assignments).ThenInclude(a => a.Vehicle)
            .Include(s => s.Predictions).AsSplitQuery().ToListAsync();
        Assert.Equal(16, jobs.Count);
        Assert.Equal(Enum.GetValues<ShipmentStatus>().Order(), jobs.Select(s => s.Status).Distinct().Order());
        Assert.Equal(5, jobs.SelectMany(s => s.Assignments).Count(a => a.ReleasedAt == null));
        foreach (var job in jobs)
        {
            var events = job.History.OrderBy(e => e.Id).ToArray();
            Assert.Equal(Pending, events[0].NewStatus);
            Assert.Equal(job.Status, events[^1].NewStatus);
            Assert.True(events[^1].ChangedAt <= DateTime.UtcNow);
            for (var i = 1; i < events.Length; i++)
            {
                Assert.Equal(events[i - 1].NewStatus, events[i].PreviousStatus);
                Assert.True(events[i - 1].ChangedAt < events[i].ChangedAt);
            }
            var closed = job.Status is Delivered or Cancelled;
            Assert.Equal(closed ? 0 : 1, job.Predictions.Count);
            if (job.Status == Pending) Assert.Empty(job.Assignments);
            else
            {
                var assignment = Assert.Single(job.Assignments);
                Assert.Equal(closed, assignment.ReleasedAt.HasValue);
                Assert.True(assignment.Vehicle.CapacityKg >= job.WeightKg);
            }
        }
        var login = await ApiFixture.Post(api.Public, "auth/login",
            new { email = "driver1@demo.logistics.test", password });
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/shipments");
        request.Headers.Authorization = new("Bearer", login.GetProperty("token").GetString());
        using var response = await api.Public.SendAsync(request);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, result.GetProperty("total").GetInt32());
        Assert.Equal("Assigned", result.GetProperty("items")[0].GetProperty("status").GetString());
    }
}
