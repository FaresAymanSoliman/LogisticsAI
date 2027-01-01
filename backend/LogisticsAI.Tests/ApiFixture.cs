using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using LogisticsAI.Api;
using LogisticsAI.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace LogisticsAI.Tests;

public sealed class ApiFixture : IAsyncLifetime
{
    private readonly string database = $"LogisticsAI_Test_{Guid.NewGuid():N}";
    private readonly string password = Guid.NewGuid().ToString("N");
    private WebApplicationFactory<Program> server = null!;
    private readonly ModelHandler model = new();
    public HttpClient Public { get; private set; } = null!;
    public HttpClient Admin { get; private set; } = null!;
    public HttpClient Manager { get; private set; } = null!;
    public HttpClient Driver { get; private set; } = null!;
    public HttpClient Other { get; private set; } = null!;
    private string connectionString = "";
    public LogisticsDb Database => new(new DbContextOptionsBuilder<LogisticsDb>()
        .UseSqlServer(connectionString).Options);

    public async Task InitializeAsync()
    {
        var connection = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("LOGISTICS_TEST_SQL")
            ?? @"Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=true")
            { InitialCatalog = database, AttachDBFilename = "" };
        connectionString = connection.ConnectionString;
        server = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development").UseSetting("ConnectionStrings:Logistics", connection.ConnectionString)
                .UseSetting("Bootstrap:Email", "admin@example.test").UseSetting("Bootstrap:Password", password);
            builder.ConfigureTestServices(services =>
                services.AddHttpClient<PredictionService>().ConfigurePrimaryHttpMessageHandler(() => model));
        });
        Public = server.CreateClient();
        using var scope = server.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LogisticsDb>();
        Assert.Equal(database, db.Database.GetDbConnection().Database);
        await Access.InitializeAsync(server.Services, server.Services.GetRequiredService<IConfiguration>());
        Admin = await Login("admin");
        Manager = await Account("manager", "Manager");
        Driver = await Account("first", "Driver");
        Other = await Account("second", "Driver");

        await Post(Manager, "customers", new { fullName = "Private Name", address = "Not public", phoneNumber = "555" });
        foreach (var id in new[] { 1, 2 })
            await Post(Manager, "drivers", new { userId = id + 2, licenseNumber = $"D{id}", phoneNumber = "777" });
        foreach (var id in new[] { 1, 2, 3 })
            await Post(Manager, "vehicles", new { plateNumber = $"V{id}", vehicleType = "Van", capacityKg = id == 3 ? 5 : 500 });
    }

    private async Task<HttpClient> Account(string name, string role)
    {
        await Post(Admin, "users", new { fullName = name, email = name + "@example.test", password, role });
        return await Login(name);
    }

    private async Task<HttpClient> Login(string name)
    {
        var client = server.CreateClient();
        var result = await Post(client, "auth/login", new { email = name + "@example.test", password });
        client.DefaultRequestHeaders.Authorization = new("Bearer", result.GetProperty("token").GetString());
        return client;
    }

    public static async Task<JsonElement> Post(HttpClient client, string path, object data,
        HttpStatusCode? expected = null)
    {
        var response = await client.PostAsJsonAsync("/api/" + path, data);
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(expected.HasValue ? response.StatusCode == expected : response.IsSuccessStatusCode,
            $"{path} returned {response.StatusCode}: {body}");
        return body.Length > 0 ? JsonSerializer.Deserialize<JsonElement>(body) : default;
    }

    public static object Shipment(string? rowVersion = null, decimal weightKg = 100) => new
    {
        customerId = 1, originAddress = "Secret Street", originCity = "Cairo", destinationAddress = "End Street",
        destinationCity = "Giza", weightKg, distanceKm = 22.5, shippingMethod = "Express",
        estimatedDeliveryDate = DateTimeOffset.UtcNow.AddDays(1), rowVersion
    };

    public async Task<int> Create() => (await Post(Manager, "shipments", Shipment())).GetProperty("id").GetInt32();

    public Task<JsonElement> Read(int id) => Manager.GetFromJsonAsync<JsonElement>($"/api/shipments/{id}");

    public async Task<string> Version(int id) => (await Read(id)).GetProperty("rowVersion").GetString()!;

    public async Task Assign(int id, int driverId = 1, int vehicleId = 1, string? note = null,
        HttpStatusCode? expected = null) => await Post(Manager, $"shipments/{id}/assignments",
            new { driverId, vehicleId, note, rowVersion = await Version(id) }, expected);

    public async Task Change(int id, string status, HttpClient? client = null, HttpStatusCode? expected = null) =>
        await Post(client ?? Manager, $"shipments/{id}/status",
            new { status, rowVersion = await Version(id), note = "Internal reason" }, expected);

    public void SetModelResponse(string? response) => model.Response = response;

    public async Task SeedDemoAsync(string password)
    {
        await using var scope = server.Services.CreateAsyncScope();
        var demo = ActivatorUtilities.CreateInstance<DemoData>(scope.ServiceProvider);
        await demo.SeedAsync(password);
    }

    public async Task DisposeAsync()
    {
        if (server is null) return;
        await using (var db = Database)
        {
            Assert.Equal(database, db.Database.GetDbConnection().Database);
            await db.Database.EnsureDeletedAsync();
        }
        await server.DisposeAsync();
    }

    private sealed class ModelHandler : HttpMessageHandler
    {
        public string? Response { get; set; } =
            """{"delayProbability":0.79,"riskLevel":"High","modelVersion":"test-v1"}""";

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Assert.InRange(request.Content!.Headers.ContentLength ?? 0, 1, 4096);
            var input = await request.Content!.ReadFromJsonAsync<JsonElement>(ct);
            Assert.Equal(4, input.EnumerateObject().Count());
            Assert.True(input.GetProperty("distanceKm").GetDouble() > 0);
            Assert.True(input.GetProperty("weightKg").GetDouble() > 0);
            Assert.True(input.GetProperty("promisedHours").GetDouble() > 0);
            return Response == null ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Response) };
        }
    }
}
