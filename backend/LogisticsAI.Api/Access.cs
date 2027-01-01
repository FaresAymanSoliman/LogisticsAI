using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using LogisticsAI.Core.Entities;
using LogisticsAI.Core.Enums;
using LogisticsAI.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace LogisticsAI.Api;

public static class Access
{
    public const string Dispatch = "Admin,Manager";
    private const string Issuer = "LogisticsAI";
    private const string Audience = "LogisticsAI.Web";

    public static int UserId(this ClaimsPrincipal principal) =>
        int.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static void AddAccess(this IServiceCollection services, IConfiguration config, IHostEnvironment env)
    {
        var secret = config["Jwt:Key"];
        var keyBytes = string.IsNullOrEmpty(secret) && env.IsDevelopment()
            ? RandomNumberGenerator.GetBytes(32)
            : Encoding.UTF8.GetBytes(secret ?? "");
        if (keyBytes.Length < 32)
            throw new InvalidOperationException("Configure Jwt__Key with at least 32 random bytes.");

        var key = new SymmetricSecurityKey(keyBytes);
        services.AddSingleton(new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddAuthorization();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new()
            {
                ValidIssuer = Issuer, ValidAudience = Audience, IssuerSigningKey = key,
                ValidateIssuerSigningKey = true, ValidateLifetime = true, ClockSkew = TimeSpan.FromSeconds(15),
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256]
            };
            options.Events = new()
            {
                OnTokenValidated = async context =>
                {
                    var db = context.HttpContext.RequestServices.GetRequiredService<LogisticsDb>();
                    var userId = context.Principal!.UserId();
                    var account = await db.Users.AsNoTracking().SingleOrDefaultAsync(
                        x => x.Id == userId && x.IsActive, context.HttpContext.RequestAborted);
                    if (account == null || !context.Principal!.IsInRole(account.Role.ToString()))
                        context.Fail("Account is unavailable.");
                }
            };
        });
    }

    public static string Issue(User user, SigningCredentials credentials, DateTime expires) =>
        new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(Issuer, Audience,
            [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Role, user.Role.ToString())],
            expires: expires, signingCredentials: credentials));

    public static async Task InitializeAsync(IServiceProvider services, IConfiguration config)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LogisticsDb>();
        await db.Database.MigrateAsync();
        if (await db.Users.AnyAsync(x => x.Role == UserRole.Admin)) return;

        var email = config["Bootstrap:Email"]?.Trim().ToLowerInvariant();
        var password = config["Bootstrap:Password"];
        if (string.IsNullOrEmpty(email) || email.Length > 255 || !new EmailAddressAttribute().IsValid(email)
            || string.IsNullOrWhiteSpace(password) || password.Length is < 12 or > 128)
            throw new InvalidOperationException("Supply Bootstrap__Email and Bootstrap__Password (12–128 characters).");

        var admin = new User { FullName = "Administrator", Email = email, Role = UserRole.Admin };
        admin.PasswordHash = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>().HashPassword(admin, password);
        db.Users.Add(admin);
        await db.SaveChangesAsync();
    }
}
