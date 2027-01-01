using System.Net.Http.Json;
using System.Text.Json;
using LogisticsAI.Core.Entities;
using LogisticsAI.Core.Enums;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;
using static LogisticsAI.Tests.ApiFixture;
using static System.Net.HttpStatusCode;

namespace LogisticsAI.Tests;

public sealed class WorkflowTests : IAsyncLifetime
{
    private readonly ApiFixture api = new();
    public Task InitializeAsync() => api.InitializeAsync();
    public Task DisposeAsync() => api.DisposeAsync();

    [Fact]
    public async Task Delayed_replacement_preserves_history_privacy_and_releases_on_delivery()
    {
        var id = await api.Create();
        var initial = await api.Read(id);
        Assert.Equal("Pending", initial.GetProperty("status").GetString());
        Assert.Empty(initial.GetProperty("assignments").EnumerateArray());
        await api.Change(id, "Assigned", expected: Conflict);
        await api.Change(id, "Delivered", expected: Conflict);
        await api.Assign(id, vehicleId: 3, expected: BadRequest);
        await api.Assign(id);
        Assert.Equal("Assigned", (await api.Read(id)).GetProperty("status").GetString());
        await api.Change(id, "PickedUp", api.Other, NotFound);
        await api.Change(id, "Cancelled", api.Driver, Conflict);
        await api.Change(id, "PickedUp", api.Driver);
        await api.Change(id, "InTransit", api.Driver);
        await api.Change(id, "Delayed", api.Driver);

        var second = await api.Create();
        await api.Assign(second, 1, 2, expected: Conflict);
        await api.Assign(second, 2, 1, expected: Conflict);
        await api.Assign(id, 2, 2, expected: BadRequest);
        await api.Assign(id, 2, 3, "Too small", BadRequest);
        var oldVersion = await api.Version(id);
        await api.Assign(id, 2, 2, "Replacement required");
        var delayed = await api.Read(id);
        Assert.NotEqual(oldVersion, await api.Version(id));
        Assert.Equal("Delayed", delayed.GetProperty("status").GetString());
        Assert.Equal(5, delayed.GetProperty("history").GetArrayLength());
        var chain = delayed.GetProperty("assignments");
        Assert.Equal(2, chain.GetArrayLength());
        Assert.Equal(chain[1].GetProperty("id").GetInt32(), chain[0].GetProperty("replacesAssignmentId").GetInt32());
        Assert.Equal(chain[0].GetProperty("assignedAt").GetDateTime(), chain[1].GetProperty("releasedAt").GetDateTime());
        Assert.Equal("Replacement required", chain[0].GetProperty("note").GetString());
        Assert.Equal(NotFound, (await api.Driver.GetAsync($"/api/shipments/{id}")).StatusCode);

        var tracking = delayed.GetProperty("trackingNumber").GetString();
        var result = await api.Public.GetFromJsonAsync<JsonElement>($"/api/tracking/{tracking}");
        Assert.Equal("Delayed", result.GetProperty("status").GetString());
        Assert.Equal(new[] { "destinationCity", "estimatedDeliveryDate", "history", "originCity", "status", "trackingNumber" },
            result.EnumerateObject().Select(p => p.Name).Order());
        Assert.All(result.GetProperty("history").EnumerateArray(), entry =>
        {
            Assert.Equal(new[] { "changedAt", "status" }, entry.EnumerateObject().Select(p => p.Name).Order());
            Assert.Equal(DateTimeKind.Utc, entry.GetProperty("changedAt").GetDateTime().Kind);
        });

        await api.Assign(second);
        await api.Change(second, "Cancelled");
        await api.Change(id, "InTransit", api.Other);
        await api.Change(id, "Delivered", api.Other);
        await api.Change(id, "Cancelled", expected: Conflict);
        await api.Change(second, "PickedUp", expected: Conflict);

        await using var db = api.Database;
        var closed = await db.Shipments.Where(s => s.Status == ShipmentStatus.Delivered ||
            s.Status == ShipmentStatus.Cancelled).Include(s => s.Assignments).ToListAsync();
        Assert.Equal(2, closed.Count);
        Assert.All(closed, s => Assert.DoesNotContain(s.Assignments, a => a.ReleasedAt == null));
        var delivered = closed.Single(s => s.Id == id);
        Assert.Equal(DateTimeKind.Utc, delivered.ActualDeliveryDate!.Value.Kind);
        Assert.Equal(DateTimeKind.Utc, delivered.ActualPickupDate!.Value.Kind);
        Assert.Equal(DateTimeKind.Utc, delivered.EstimatedDeliveryDate.Kind);
        Assert.Equal(DateTimeKind.Utc, delivered.CreatedAt.Kind);
        Assert.All(closed.SelectMany(s => s.Assignments), a =>
        {
            Assert.Equal(DateTimeKind.Utc, a.AssignedAt.Kind);
            Assert.Equal(DateTimeKind.Utc, a.ReleasedAt!.Value.Kind);
        });
        Assert.Equal(DateTimeKind.Utc, (await db.DelayPredictions.FirstAsync()).PredictedAt.Kind);
    }

    [Fact]
    public async Task Sql_indexes_protect_each_resource_even_without_application_checks()
    {
        var first = await api.Create();
        var second = await api.Create();
        await api.Assign(first);
        foreach (var (shipment, driver, vehicle) in new[] { (first, 2, 2), (second, 1, 2), (second, 2, 1) })
        {
            await using var db = api.Database;
            db.ShipmentAssignments.Add(new ShipmentAssignment
            {
                ShipmentId = shipment, DriverId = driver, VehicleId = vehicle, AssignedByUserId = 1
            });
            var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            Assert.Equal(2601, Assert.IsType<SqlException>(error.GetBaseException()).Number);
        }
        var duplicate = await Post(api.Manager, "vehicles",
            new { plateNumber = "V1", vehicleType = "Van", capacityKg = 100 }, Conflict);
        Assert.Contains("Refresh", duplicate.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Simultaneous_requests_acquire_exactly_one_assignment()
    {
        var a = await api.Create();
        var b = await api.Create();
        var versionA = await api.Version(a);
        var versionB = await api.Version(b);
        Task<HttpResponseMessage> Allocate(int id, string rowVersion) =>
            api.Manager.PostAsJsonAsync($"/api/shipments/{id}/assignments", new { driverId = 1, vehicleId = 1, rowVersion });
        var responses = await Task.WhenAll(Allocate(a, versionA), Allocate(b, versionB));
        Assert.Single(responses, r => r.StatusCode == NoContent);
        Assert.Single(responses, r => r.StatusCode == Conflict);
        await using var db = api.Database;
        Assert.Equal(1, await db.ShipmentAssignments.CountAsync(x => x.ReleasedAt == null));
        Assert.Equal(1, await db.Shipments.CountAsync(x => x.Status == ShipmentStatus.Pending));
    }

    [Fact]
    public async Task Access_validation_and_stale_updates_are_enforced()
    {
        Assert.Equal(Unauthorized, (await api.Public.GetAsync("/api/shipments")).StatusCode);
        Assert.Equal(Forbidden, (await api.Manager.GetAsync("/api/users")).StatusCode);
        Assert.Equal(Forbidden, (await api.Driver.GetAsync("/api/dashboard")).StatusCode);
        await Post(api.Driver, "shipments", Shipment(), Forbidden);
        await Post(api.Manager, "shipments", Shipment(weightKg: 0.001m), BadRequest);
        var id = await api.Create();
        var original = await api.Version(id);
        var path = $"/api/shipments/{id}";
        Assert.Equal(OK, (await api.Manager.PutAsJsonAsync(path, Shipment(original, 120))).StatusCode);
        Assert.Equal(Conflict, (await api.Manager.PutAsJsonAsync(path, Shipment(original, 200))).StatusCode);
        await Post(api.Manager, $"shipments/{id}/assignments", new { driverId = 1, vehicleId = 1, rowVersion = original }, Conflict);
        await api.Assign(id);
        var disabled = new { isActive = false };
        Assert.Equal(Conflict, (await api.Admin.PutAsJsonAsync("/api/users/3/activation", disabled)).StatusCode);
        Assert.Equal(Conflict, (await api.Manager.PutAsJsonAsync("/api/vehicles/1",
            new { plateNumber = "V1", vehicleType = "Van", capacityKg = 1 })).StatusCode);
        await api.Change(id, "Cancelled");
        Assert.Equal(NoContent, (await api.Admin.PutAsJsonAsync("/api/users/3/activation", disabled)).StatusCode);
        Assert.Equal(Unauthorized, (await api.Driver.GetAsync("/api/shipments")).StatusCode);
        await api.Assign(await api.Create(), expected: Conflict);
    }

    [Fact]
    public async Task Predictions_are_append_only_optional_validated_and_separate_from_status()
    {
        var id = await api.Create();
        await Post(api.Manager, $"shipments/{id}/predictions", new { }, NoContent);
        var dashboard = await api.Manager.GetFromJsonAsync<JsonElement>("/api/dashboard");
        Assert.Equal(1, dashboard.GetProperty("highRisk").GetInt32());
        var high = await api.Manager.GetFromJsonAsync<JsonElement>("/api/shipments?highRisk=true");
        Assert.Equal(1, high.GetProperty("total").GetInt32());
        Assert.Equal(Forbidden, (await api.Driver.GetAsync("/api/shipments?highRisk=true")).StatusCode);
        Assert.Equal(7, dashboard.GetProperty("days").GetArrayLength());
        var list = await api.Manager.GetFromJsonAsync<JsonElement>("/api/shipments?search=Cairo&status=Pending");
        Assert.Equal(1, list.GetProperty("total").GetInt32());
        api.SetModelResponse("""{"delayProbability":2,"riskLevel":"High","modelVersion":"v2"}""");
        await Post(api.Manager, $"shipments/{id}/predictions", new { }, ServiceUnavailable);
        var result = await api.Read(id);
        Assert.Equal(2, result.GetProperty("predictions").GetArrayLength());
        Assert.Equal("Pending", result.GetProperty("status").GetString());
        api.SetModelResponse(null);
        var offline = await api.Read(await api.Create());
        Assert.Empty(offline.GetProperty("predictions").EnumerateArray());
        await api.Change(id, "Cancelled");
        high = await api.Manager.GetFromJsonAsync<JsonElement>("/api/shipments?highRisk=true");
        Assert.Equal(0, high.GetProperty("total").GetInt32());
    }
}
