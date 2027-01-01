using System.ComponentModel.DataAnnotations;
using LogisticsAI.Core.Enums;

namespace LogisticsAI.Core.Entities;

public sealed class StatusChange
{
    public int Id { get; set; }
    public int ShipmentId { get; set; }
    public ShipmentStatus? PreviousStatus { get; set; }
    public ShipmentStatus NewStatus { get; set; }
    public int ChangedByUserId { get; set; }
    [MaxLength(1000)] public string? Note { get; set; }
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
}

public sealed class ShipmentAssignment
{
    public int Id { get; set; }
    public int ShipmentId { get; set; }
    public int DriverId { get; set; }
    public Driver Driver { get; set; } = null!;
    public int VehicleId { get; set; }
    public Vehicle Vehicle { get; set; } = null!;
    public int AssignedByUserId { get; set; }
    public int? ReplacesAssignmentId { get; set; }
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReleasedAt { get; set; }
    [MaxLength(1000)] public string? Note { get; set; }
}

public sealed class DelayPrediction
{
    public int Id { get; set; }
    public int ShipmentId { get; set; }
    public decimal DelayProbability { get; set; }
    public RiskLevel RiskLevel { get; set; }
    public DateTime PredictedAt { get; set; } = DateTime.UtcNow;
    public int? EstimatedDelayMinutes { get; set; }
    [MaxLength(50)] public required string ModelVersion { get; set; }
}
