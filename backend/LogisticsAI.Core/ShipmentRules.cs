using LogisticsAI.Core.Enums;
using static LogisticsAI.Core.Enums.ShipmentStatus;

namespace LogisticsAI.Core;

public static class ShipmentRules
{
    // Assignment is intentionally absent. Only the allocation operation can create it.
    public static bool CanTransition(ShipmentStatus from, ShipmentStatus to, bool driver) =>
        (from, to) switch
        {
            (Assigned, PickedUp) or (PickedUp, InTransit) or (InTransit, Delivered or Delayed)
                or (Delayed, InTransit) => true,
            (Pending or Assigned or PickedUp or InTransit or Delayed, Cancelled) => !driver,
            _ => false
        };
}
