import io
import json
import unittest

from model import predict
from service import MODEL, application
from train import train

ROW = dict(distanceKm=500, weightKg=150, shippingMethod="Standard", promisedHours=30)


class ModelTests(unittest.TestCase):
    def test_contract_and_promise_window(self):
        prediction = predict(MODEL, ROW)
        self.assertIn(prediction["riskLevel"], ("Low", "Medium", "High"))
        self.assertEqual(MODEL["version"], prediction["modelVersion"])
        self.assertGreaterEqual(prediction["delayProbability"], 0)
        self.assertLessEqual(prediction["delayProbability"], 1)
        self.assertGreater(predict(MODEL, dict(ROW, promisedHours=2))["delayProbability"],
                           prediction["delayProbability"])

    def test_rejects_single_class(self):
        with self.assertRaises(ValueError):
            train([dict(ROW, delayed=0)] * 25, "test")

    def test_service(self):
        for row, expected in [(ROW, "200 OK"), ({}, "400 Bad Request"),
                              (dict(ROW, weightKg=-1), "400 Bad Request"),
                              (dict(ROW, shippingMethod="Other"), "400 Bad Request")]:
            body = json.dumps(row).encode()
            env = {"PATH_INFO": "/predict", "REQUEST_METHOD": "POST", "wsgi.input": io.BytesIO(body),
                   "CONTENT_TYPE": "application/json", "CONTENT_LENGTH": str(len(body))}
            application(env, lambda status, _: self.assertEqual(status, expected))
