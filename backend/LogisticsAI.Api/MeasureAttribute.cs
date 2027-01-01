using System.ComponentModel.DataAnnotations;

namespace LogisticsAI.Api;

// Match SQL decimal(10,2) exactly so persistence cannot round a load past capacity.
public sealed class MeasureAttribute() : ValidationAttribute("Enter a positive value up to 99999999.99 with at most two decimal places.")
{
    public override bool IsValid(object? value) =>
        value is decimal amount and >= 0.01m and <= 99999999.99m && decimal.Round(amount, 2) == amount;
}
