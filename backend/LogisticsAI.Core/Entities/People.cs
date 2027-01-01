using System.ComponentModel.DataAnnotations;
using LogisticsAI.Core.Enums;

namespace LogisticsAI.Core.Entities;

public sealed class User
{
    public int Id { get; set; }
    [MaxLength(150)] public required string FullName { get; set; }
    [MaxLength(255)] public required string Email { get; set; }
    [MaxLength(500)] public string PasswordHash { get; set; } = "";
    public UserRole Role { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class Customer
{
    public int Id { get; set; }
    [MaxLength(150)] public required string FullName { get; set; }
    [MaxLength(255)] public string? Email { get; set; }
    [MaxLength(30)] public required string PhoneNumber { get; set; }
    [MaxLength(500)] public required string Address { get; set; }
    public int? UserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class Driver
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    [MaxLength(50)] public required string LicenseNumber { get; set; }
    [MaxLength(30)] public required string PhoneNumber { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
