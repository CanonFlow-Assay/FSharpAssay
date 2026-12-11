"""Replay bounded Linux watchdog, OS exhaustion and ownership controls."""

import argparse
import errno
import json
from pathlib import Path
import subprocess
import sys
import time

from benchmark import write_json
from domain.benchmark_plan import matches_plan
from process_ownership import cleanup_adopted, enable_subreaper


DETACH = """
import os
from pathlib import Path
import sys
import time

launcher = os.getpid()
if os.fork() == 0:
    os.setsid()
    deadline = time.monotonic() + 2
    while os.getppid() == launcher and time.monotonic() < deadline:
        time.sleep(0.005)
    Path(sys.argv[1]).write_text(str(os.getpid()))
    time.sleep(20)
    os._exit(0)
os._exit(0)
"""

EXHAUST = """
import json
import mmap
import resource
import sys

resource.setrlimit(resource.RLIMIT_AS, (64 << 20, 64 << 20))
try:
    mmap.mmap(-1, 128 << 20)
except OSError as error:
    print(json.dumps({"operation": "mmap", "errno": error.errno, "message": str(error)}))
    sys.exit(75)
sys.exit(0)
"""


def run_cases(output, monitor, previous=False):
    folder = output / ("before" if previous else "after")
    folder.mkdir()
    result = folder / "samples"
    python = str(Path(sys.executable).resolve())
    settings = {"sampleSeconds": 0.125, "maxWorkers": 2, "maxJobSeconds": 2.0,
                "aggregateRssWatchdogKiB": 24000}
    config = folder / "settings.json"
    write_json(config, {"settings": settings})

    def job(label, source, termination="exited", expected=0):
        work = folder / label
        work.mkdir()
        argv = [python, "-c", source]
        if label == "detach":
            argv += [str(work / "adopted.pid")]
        return {"label": label, "cwd": str(work), "argv": argv,
                "env": {}, "paths": {"temporary": str(work)},
                "expectedTermination": termination, "expectedExit": expected}

    detach = job("detach", DETACH)
    batches = [[detach]] if previous else [
        [job("deadline", "import time; time.sleep(20)", "deadline")],
        [job("resource", "import time; block = bytearray(48 << 20); time.sleep(20)", "resource-limit")],
        [job("exhaustion", EXHAUST, expected=75)],
        [detach],
    ]
    plan = folder / "plan.json"
    write_json(plan, {"batches": batches})
    command = [python, str(monitor), str(config), str(plan), str(result)]
    write_json(folder / "command.json", command)
    with (folder / "stdout.log").open("wb") as stdout, (folder / "stderr.log").open("wb") as stderr:
        measured = subprocess.run(command, stdout=stdout, stderr=stderr, timeout=45, check=False)
    ownership = cleanup_adopted(set())
    write_json(folder / "supervisor-ownership.json", ownership)
    write_json(folder / "exit.json", {"exitCode": measured.returncode})
    rows = {row["label"]: row for row in json.loads((result / "summary.json").read_bytes())}
    detached = rows["detach"]
    if ownership["survivorsAfterCleanup"] or ownership["errors"]:
        raise RuntimeError("The control supervisor did not clean up all its children.")
    if previous:
        if measured.returncode != 0 or not detached["valid"] or not ownership["survivorsAtExit"]:
            raise RuntimeError("The previous sampler did not reproduce unobserved detached ownership.")
        return
    if measured.returncode != 1 or detached["valid"] or detached["completed"]:
        raise RuntimeError("An escaped descendant did not invalidate the monitored batch.")
    for label, termination in (("deadline", "deadline"), ("resource", "resource-limit")):
        row = rows[label]
        if row["termination"] != termination or row["exitCode"] != -15 or not row["valid"] or row["completed"]:
            raise RuntimeError(f"The {label} interruption did not retain the expected signal exit.")
    error = json.loads((result / "exhaustion/stdout.log").read_bytes())
    if error["errno"] != errno.ENOMEM or rows["exhaustion"]["exitCode"] != 75:
        raise RuntimeError("The allocation control did not preserve native ENOMEM.")
    adopted = json.loads((result / "batches.json").read_bytes())[-1]["adopted"]
    if not (adopted["survivorsAtExit"] or detached["survivorsAtExit"]) or adopted["survivorsAfterCleanup"]:
        raise RuntimeError("The monitor did not detect and dispose of the detached child.")


def cleanup_failure(output):
    marker = output / "cleanup.pid"
    subprocess.run([sys.executable, "-c", DETACH, str(marker)], timeout=5, check=True)
    deadline = time.monotonic() + 3
    while not marker.is_file() and time.monotonic() < deadline:
        time.sleep(0.01)

    def denied(_row, _number):
        raise PermissionError(errno.EPERM, "injected refusal at the Linux signal adapter")

    try:
        result = cleanup_adopted(set(), deliver=denied)
        result["valid"] = matches_plan({"expectedExit": 0}, "exited", 0,
                                       result["survivorsAtExit"], result["survivorsAfterCleanup"], result["errors"])
        write_json(output / "cleanup-failure.json", result)
        if not result["survivorsAfterCleanup"] or result["valid"] or [x["errno"] for x in result["errors"]] != [errno.EPERM]:
            raise RuntimeError("The cleanup control did not retain the native failure and live descendant.")
    finally:
        recovered = cleanup_adopted(set())
        write_json(output / "cleanup-recovery.json", recovered)
    if recovered["survivorsAfterCleanup"] or recovered["errors"]:
        raise RuntimeError("The cleanup control did not finish its recovery.")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("output", type=Path)
    parser.add_argument("--previous-monitor", type=Path)
    args = parser.parse_args()
    output = args.output.resolve()
    output.mkdir()
    enable_subreaper()
    if args.previous_monitor is not None:
        run_cases(output, args.previous_monitor.resolve(), previous=True)
    run_cases(output, Path(__file__).with_name("benchmark.py"))
    cleanup_failure(output)


if __name__ == "__main__":
    main()
