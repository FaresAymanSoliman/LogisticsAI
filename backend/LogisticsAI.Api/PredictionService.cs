using System.Data;
using System.Text;
using System.Text.Json;
using LogisticsAI.Core.Entities;
using LogisticsAI.Core.Enums;
using LogisticsAI.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace LogisticsAI.Api;

public sealed class PredictionService(HttpClient http, LogisticsDb db, ILogger<PredictionService> logger)
{
    private record Score(decimal? DelayProbability, string? RiskLevel, string? ModelVersion, int? EstimatedDelayMinutes);

    // A slow model must never hold the shipment transaction open. Recheck the
    // feature snapshot before appending a result so edits cannot race inference.
    public async Task<DelayPrediction?> PredictAsync(Shipment shipment, CancellationToken ct)
    {
        Score? score;
        try
        {
            // WSGI reads CONTENT_LENGTH. Buffer this small JSON payload to avoid chunked transfer.
            var payload = JsonSerializer.Serialize(new
            {
                shipment.DistanceKm, shipment.WeightKg, shippingMethod = shipment.ShippingMethod.ToString(),
                promisedHours = (shipment.EstimatedDeliveryDate - shipment.CreatedAt).TotalHours
            }, JsonSerializerOptions.Web);
            using var content = new StringContent(payload, Encoding.UTF8, "application/json");
            using var response = await http.PostAsync("predict", content, ct);
            response.EnsureSuccessStatusCode();
            score = await response.Content.ReadFromJsonAsync<Score>(ct);
        }
        catch (Exception e) when (!ct.IsCancellationRequested &&
            e is HttpRequestException or OperationCanceledException or JsonException or IOException)
        {
            logger.LogWarning("Delay service failed for shipment {Id} ({Error})", shipment.Id, e.GetType().Name);
            return null;
        }

        if (score?.DelayProbability is not (>= 0 and <= 1) || score.EstimatedDelayMinutes < 0 ||
            string.IsNullOrWhiteSpace(score.ModelVersion) || score.ModelVersion.Length > 50 ||
            score.RiskLevel is not ("Low" or "Medium" or "High")) return null;
        var probability = decimal.Round(score.DelayProbability.Value, 4);
        var risk = probability switch { < 0.35m => RiskLevel.Low, < 0.65m => RiskLevel.Medium, _ => RiskLevel.High };
        if (risk.ToString() != score.RiskLevel) return null;

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var version = await db.Shipments.Where(s => s.Id == shipment.Id).Select(s => s.RowVersion).SingleAsync(ct);
        if (!version.SequenceEqual(shipment.RowVersion)) return null;

        var prediction = new DelayPrediction
        {
            ShipmentId = shipment.Id, ModelVersion = score.ModelVersion, DelayProbability = probability,
            RiskLevel = risk, EstimatedDelayMinutes = score.EstimatedDelayMinutes
        };
        db.DelayPredictions.Add(prediction);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return prediction;
    }
}
