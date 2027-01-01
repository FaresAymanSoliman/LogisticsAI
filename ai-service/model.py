"""Features shared by offline training and the read-only prediction service."""
import math

METHODS = ("Standard", "Express", "SameDay")


def features(row):
    distance, weight, hours = (
        float(row[key]) for key in ("distanceKm", "weightKg", "promisedHours")
    )
    method = row["shippingMethod"]
    if method not in METHODS or not all(0 < x <= 1e8 for x in (distance, weight, hours)):
        raise ValueError("Invalid shipment features")
    return [1.0, math.log1p(distance) - 5, math.log1p(weight) - 4,
            math.log1p(hours) - 3, float(method == "Express"), float(method == "SameDay")]


def probability(coefficients, values):
    score = math.fsum(a * b for a, b in zip(coefficients, values, strict=True))
    return 1 / (1 + math.exp(-max(-40, min(40, score))))


def predict(model, row):
    p = round(probability(model["coefficients"], features(row)), 4)
    return {
        "delayProbability": p,
        "riskLevel": "High" if p >= 0.65 else "Medium" if p >= 0.35 else "Low",
        "modelVersion": model["version"],
    }
