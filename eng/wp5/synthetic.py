"""Materialize the frozen, dependency-free F# scale workload."""

import argparse
import json
from pathlib import Path

from domain.synthetic_plan import workload


def materialize(destination, frozen, fixture):
    files = workload(
        frozen["synthetic"],
        (fixture / "global.json").read_bytes().decode("utf-8"),
        json.loads((fixture / "fsassay-policy.lock.json").read_bytes()),
        json.loads((fixture / "foundation/packages.lock.json.fixture").read_bytes()),
    )
    if files is None:
        raise ValueError("The workload shape must match the first WP5 packet.")
    destination.mkdir()
    for name, content in files.items():
        path = destination / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(content.encode("utf-8"))


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("frozen_config", type=Path)
    parser.add_argument("architecture_fixture", type=Path)
    parser.add_argument("fresh_destination", type=Path)
    args = parser.parse_args()
    materialize(args.fresh_destination, json.loads(args.frozen_config.read_bytes()), args.architecture_fixture)


if __name__ == "__main__":
    main()
