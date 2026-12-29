"""Test a Windows Forms instance started with --web-server --allow-web-config --web-no-auth."""

import argparse
import json
from http.client import HTTPConnection
from urllib.parse import urlencode


def test_categories(port, category):
    def request(method, names=None, enabled=None, expected_status=200):
        path = "/api/session/categories"
        if names is not None:
            path += "?" + urlencode({"names": names, "enabled": str(enabled).lower()})
        connection = HTTPConnection("127.0.0.1", port, timeout=30)
        try:
            connection.request(method, path)
            response = connection.getresponse()
            if response.status != expected_status:
                raise RuntimeError(f"{method} {path} returned {response.status}, expected {expected_status}")
            if response.status == 200:
                return json.load(response)
        finally:
            connection.close()

    original = request("GET")
    if not isinstance(original, dict) or not original or not all(isinstance(v, bool) for v in original.values()):
        raise RuntimeError(f"Unexpected category listing: {original!r}")
    if category is None:
        print(json.dumps(original, indent=2))
        return

    key = next((name for name in original if name.casefold() == category.casefold()), None)
    if key is None:
        raise ValueError(f"Choose one category from {', '.join(original)}")
    changed = not original[key]
    try:
        request("PUT", key + ",unknown-category", changed, 400)
        if request("GET") != original:
            raise RuntimeError("A rejected category list changed the settings")
        expected = {**original, key: changed}
        for _ in range(2):
            if request("PUT", key, changed) != expected or request("GET") != expected:
                raise RuntimeError(f"Could not set {key} to {changed}")
    finally:
        if request("PUT", key, original[key])[key] != original[key] or request("GET")[key] != original[key]:
            raise RuntimeError(f"Could not restore {key} to {original[key]}")

    print(f"Category checks passed and {key} was restored to {original[key]}.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--port", type=int, default=8085)
    parser.add_argument("--category", help="Temporarily change and restore this category. Omit to list current states.")
    args = parser.parse_args()
    test_categories(args.port, args.category)
