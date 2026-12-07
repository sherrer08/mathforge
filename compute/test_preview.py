import pytest
from fastapi.testclient import TestClient

from main import app

client = TestClient(app)


def post(expression):
    return client.post("/preview", json={"expression": expression})


@pytest.mark.parametrize("expression, expected", [
    ("x^2 sin(x)", r"x^{2} \sin{\left(x \right)}"),
    ("e^x", "e^{x}"),
    ("x^2 = 4", "x^{2} = 4"),
    ("x - x = 0", "0 = 0"),
])
def test_preview_shows_how_input_is_read(expression, expected):
    r = post(expression)
    assert r.status_code == 200
    assert r.json()["input_latex"] == expected


def test_preview_returns_the_expression_not_a_result():
    r = post("x^3")
    assert r.json()["result"] == "x**3"


@pytest.mark.parametrize("expression, status", [
    ("sin(x", 400),
    ("x = 1 = 2", 400),
    ("__import__('os')", 400),
    ("", 422),
])
def test_preview_rejects_bad_input(expression, status):
    assert post(expression).status_code == status