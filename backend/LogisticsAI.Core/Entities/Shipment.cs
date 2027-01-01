using System.ComponentModel.DataAnnotations;
using LogisticsAI.Core.Enums;

namespace LogisticsAI.Core.Entities;

public sealed class Shipment
{
    public int Id { get; set; }
    [MaxLength(50)] public required string TrackingNumber { get; set; }
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public int CreatedByUserId { get; set; }
    [MaxLength(500)] public required string OriginAddress { get; set; }
    [MaxLength(100)] public required string OriginCity { get; set; }
    [MaxLength(500)] public required string DestinationAddress { get; set; }
    [MaxLength(100)] public required string DestinationCity { get; set; }
    public decimal DistanceKm { get; set; }
    public ShippingMethod ShippingMethod { get; set; }
    public decimal WeightKg { get; set; }
    public ShipmentStatus Status { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime EstimatedDeliveryDate { get; set; }
    public DateTime? ActualPickupDate { get; set; }
    public DateTime? ActualDeliveryDate { get; set; }
    [Timestamp] public byte[] RowVersion { get; set; } = [];
    public List<ShipmentAssignment> Assignments { get; } = [];
    public List<StatusChange> History { get; } = [];
    public List<DelayPrediction> Predictions { get; } = [];
}
