"""Observe repeated reads and completed updates from a running WinForms web server."""

import argparse
import json
import time
import uuid
from urllib.request import urlopen


def check(url, timeout):
    deadline = time.monotonic() + timeout
    previous = None
    repeated = advanced = False
    while time.monotonic() < deadline:
        with urlopen(url, timeout=5) as response:
            tree = json.load(response)
        assert isinstance(tree["Children"], list)
        stamp = tree["Refresh"]
        if stamp is not None:
            uuid.UUID(stamp["InstanceId"])
            assert type(stamp["CompletedAtUnixMs"]) is int and stamp["CompletedAtUnixMs"] > 0
            assert type(stamp["Sequence"]) is int and stamp["Sequence"] > 0
            if previous is not None:
                assert stamp["InstanceId"] == previous["InstanceId"], "Application restarted during the test"
                if stamp["Sequence"] == previous["Sequence"]:
                    assert stamp == previous, "A repeated sequence had a different completion time"
                    repeated = True
                else:
                    assert stamp["Sequence"] > previous["Sequence"], "Sequence moved backwards"
                    advanced = True
                if repeated and advanced:
                    return
            previous = stamp
        time.sleep(0.05)
    raise RuntimeError("Did not observe both a repeated read and an advancing update within the timeout")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--url", default="http://127.0.0.1:8085/data.json")
    parser.add_argument("--timeout", type=float, default=30)
    args = parser.parse_args()
    check(args.url, args.timeout)
    print("Observed repeated reads and an advancing hardware update.")
