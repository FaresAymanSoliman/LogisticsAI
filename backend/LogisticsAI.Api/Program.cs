using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using LogisticsAI.Api;
using LogisticsAI.Infrastructure;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<LogisticsDb>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Logistics")));
builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddOpenApi();
builder.Services.AddHttpClient<PredictionService>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Prediction:Url"] ?? "http://127.0.0.1:8010/");
    client.Timeout = TimeSpan.FromSeconds(3);
    client.MaxResponseContentBufferSize = 16384;
});
builder.Services.AddScoped<ShipmentWorkflow>();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiErrors>();
builder.Services.AddAccess(builder.Configuration, builder.Environment);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("public", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

if (args.Contains("--seed-demo"))
{
    if (!app.Environment.IsDevelopment() || args.Contains("--initialize"))
        throw new InvalidOperationException("Run --seed-demo separately in Development only.");

    await using var scope = app.Services.CreateAsyncScope();
    var demo = ActivatorUtilities.CreateInstance<DemoData>(scope.ServiceProvider);
    await demo.SeedAsync(app.Configuration["Demo:DriverPassword"]);
    return;
}

if (args.Contains("--initialize"))
{
    await Access.InitializeAsync(app.Services, app.Configuration);
    return;
}

if (app.Environment.IsDevelopment())
    app.MapOpenApi();
else
    app.UseHttpsRedirection();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

public partial class Program;
