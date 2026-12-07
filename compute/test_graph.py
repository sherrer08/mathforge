import pytest
from fastapi.testclient import TestClient

from main import app

client = TestClient(app)


def post(body):
    return client.post("/graph", json=body)


def test_samples_the_requested_range():
    r = post({"expression": "x^2", "x_min": -2, "x_max": 2, "points": 5})
    assert r.status_code == 200
    body = r.json()
    assert body["x"] == [-2, -1, 0, 1, 2]
    assert body["y"] == [4, 1, 0, 1, 4]


@pytest.mark.parametrize("expression, undefined_at", [
    ("1/x", 1),      # x = 0: division by zero
    ("ln(x)", 0),    # x = -1: log of a negative
    ("sqrt(x)", 0),  # x = -1: square root of a negative
])
def test_undefined_points_are_null(expression, undefined_at):
    r = post({"expression": expression, "x_min": -1, "x_max": 1, "points": 3})
    assert r.status_code == 200
    assert r.json()["y"][undefined_at] is None


def test_overflow_is_null_not_an_error():
    r = post({"expression": "e^x", "x_min": 0, "x_max": 1000, "points": 2})
    assert r.json()["y"] == [1.0, None]


def test_complex_values_are_null():
    r = post({"expression": "x^(1/3)", "x_min": -8, "x_max": 8, "points": 3})
    assert r.json()["y"][0] is None


def test_other_variables_are_rejected():
    r = post({"expression": "x + y"})
    assert r.status_code == 422
    assert "y" in r.json()["detail"]


@pytest.mark.parametrize("body", [
    {"expression": "x", "x_min": 5, "x_max": 5},
    {"expression": "x", "points": 5000},
    {"expression": "x", "x_max": 1e9},
])
def test_invalid_ranges_return_422(body):
    assert post(body).status_code == 422


def test_injection_returns_400():
    assert post({"expression": "__import__('os')"}).status_code == 400