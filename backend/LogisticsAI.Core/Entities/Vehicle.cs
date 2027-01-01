using System.ComponentModel.DataAnnotations;

namespace LogisticsAI.Core.Entities;

public sealed class Vehicle
{
    public int Id { get; set; }
    [MaxLength(30)] public required string PlateNumber { get; set; }
    [MaxLength(50)] public required string VehicleType { get; set; }
    [MaxLength(100)] public string? Model { get; set; }
    public decimal CapacityKg { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
