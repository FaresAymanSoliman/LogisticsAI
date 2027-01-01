"""Local WSGI application. Load the versioned coefficients once at startup."""
import json
import os
from pathlib import Path
from wsgiref.simple_server import make_server

from model import predict

MODEL = json.loads(Path(os.getenv("LOGISTICS_MODEL", Path(__file__).with_name("model.json")))
                   .read_text(encoding="utf-8"))


def application(environ, start_response):
    status, response = "404 Not Found", {"error": "Unknown path"}
    if environ["PATH_INFO"] == "/health" and environ["REQUEST_METHOD"] == "GET":
        status, response = "200 OK", {"modelVersion": MODEL["version"]}
    if environ["PATH_INFO"] == "/predict" and environ["REQUEST_METHOD"] == "POST":
        try:
            length = int(environ.get("CONTENT_LENGTH") or 0)
            if not 0 < length <= 4096 or environ["CONTENT_TYPE"].split(";")[0] != "application/json":
                raise ValueError()
            row = json.loads(environ["wsgi.input"].read(length))
            response = predict(MODEL, row)
            status = "200 OK"
        except (KeyError, TypeError, ValueError, OverflowError, RecursionError):
            status, response = "400 Bad Request", {"error": "Invalid shipment features"}
    start_response(status, [("Content-Type", "application/json")])
    return [json.dumps(response).encode()]


if __name__ == "__main__":
    with make_server("127.0.0.1", 8010, application) as server:
        server.serve_forever()
