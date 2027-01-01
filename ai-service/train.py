"""Train logistic regression using full-batch gradient descent."""
import argparse
import csv
import hashlib
import json
import math
import random
from pathlib import Path

from model import METHODS, features, probability


def example_data():
    rng = random.Random(42)
    for _ in range(1200):
        distance = rng.uniform(5, 1200)
        weight = rng.uniform(1, 3500)
        method = rng.choice(METHODS)
        hours = rng.uniform(3, {"Standard": 90, "Express": 36, "SameDay": 12}[method])
        # Simulate collection, loading and travel. Never use actual duration at inference.
        duration = (2 + weight / 900 + distance / 55) * rng.lognormvariate(0, 0.48)
        yield dict(distanceKm=distance, weightKg=weight, promisedHours=hours,
                   shippingMethod=method, delayed=int(duration > hours))


def train(rows, source):
    data = [(features(row), int(row["delayed"])) for row in rows]
    if len(data) < 20 or {y for _, y in data} != {0, 1}:
        raise ValueError("Provide at least 20 labeled examples with both outcomes (0, 1).")
    # Input should be chronological so the final fifth represents future jobs.
    split = len(data) * 4 // 5
    if len({y for _, y in data[:split]}) != 2:
        raise ValueError("Both outcomes must appear in the training partition.")
    weights = [0.0] * len(data[0][0])
    for _ in range(300):
        gradient = [0.0] * len(weights)
        for x, y in data[:split]:
            error = probability(weights, x) - y
            for i, value in enumerate(x):
                gradient[i] += error * value
        for i, value in enumerate(gradient):
            weights[i] -= 0.35 * (value / split + 0.001 * weights[i])

    checksum = hashlib.sha256(json.dumps(weights).encode()).hexdigest()[:12]
    loss = math.fsum((probability(weights, x) - y) ** 2 for x, y in data[split:])
    return {"version": f"{source}-lr1-{checksum}", "coefficients": weights,
            "trainingRows": split, "validationRows": len(data) - split,
            "validationBrierScore": round(loss / (len(data) - split), 6)}


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--csv", type=Path)
    parser.add_argument("--output", type=Path, default=Path(__file__).with_name("model.json"))
    args = parser.parse_args()
    if args.csv:
        with args.csv.open(encoding="utf-8-sig", newline="") as stream:
            model = train(csv.DictReader(stream), "historical")
    else:
        model = train(example_data(), "demo")
    args.output.write_text(json.dumps(model, indent=2) + "\n", encoding="utf-8")
    print(model["version"], "held-out Brier score", model["validationBrierScore"])
