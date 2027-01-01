using LogisticsAI.Core.Entities;
using LogisticsAI.Core.Enums;

namespace LogisticsAI.Api;

internal static class OpenRisk
{
    public static IQueryable<Shipment> WithHighRisk(this IQueryable<Shipment> query) =>
        query.Where(s => s.Status != ShipmentStatus.Delivered && s.Status != ShipmentStatus.Cancelled &&
            s.Predictions.OrderByDescending(p => p.Id).Select(p => (RiskLevel?)p.RiskLevel).FirstOrDefault() == RiskLevel.High);
}
