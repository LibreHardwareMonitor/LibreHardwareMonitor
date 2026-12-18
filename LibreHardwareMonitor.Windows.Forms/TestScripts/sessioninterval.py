"""Test a running Windows Forms instance started with --web-server --allow-web-interval --web-no-auth."""

import argparse
import json
from http.client import HTTPConnection


def test_interval(port):
    def request(method, milliseconds=None, expected_status=200):
        path = "/api/session/update-interval"
        if milliseconds is not None:
            path += f"?milliseconds={milliseconds}"

        connection = HTTPConnection("127.0.0.1", port, timeout=5)
        try:
            connection.request(method, path)
            response = connection.getresponse()
            if response.status != expected_status:
                raise RuntimeError(f"{method} {path} returned {response.status}, expected {expected_status}")
            if response.status == 200:
                return json.load(response)["milliseconds"]
        finally:
            connection.close()

    original = request("GET")
    if original not in (250, 500, 1000, 2000, 5000, 10000):
        raise RuntimeError(f"Unrecognized original interval {original!r}")
    changed = 2000 if original == 1000 else 1000
    try:
        if request("PUT", changed) != changed or request("GET") != changed:
            raise RuntimeError(f"Could not set the interval to {changed} ms")
        request("PUT", 1500, expected_status=400)
        if request("GET") != changed:
            raise RuntimeError("A rejected update changed the interval")
    finally:
        if request("PUT", original) != original or request("GET") != original:
            raise RuntimeError(f"Could not restore the original interval of {original} ms")

    print(f"Interval checks passed and the original {original} ms interval was restored.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--port", type=int, default=8085)
    test_interval(parser.parse_args().port)
