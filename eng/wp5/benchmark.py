"""Measure bounded Linux subprocess batches and retain the raw evidence."""

import argparse
from contextlib import ExitStack
from datetime import datetime, timezone
import json
import os
from pathlib import Path
import resource
import signal
import subprocess
import time

from domain.benchmark_plan import interruption, matches_plan, owned_rows, plan_error, process_identity
from process_ownership import (
    PROC, cleanup, cleanup_adopted, enable_subreaper, native_error, process_table, signal_group,
)

interrupted = False


def write_json(path, value):
    path.write_text(json.dumps(value, indent=2) + "\n", encoding="utf-8")


def process_details(rows, cwd, directories):
    details = []
    for row in rows:
        root = PROC / str(row["pid"])
        try:
            fd_count = len(os.listdir(root / "fd"))
            directory = Path(os.readlink(root / "cwd"))
        except (FileNotFoundError, ProcessLookupError, PermissionError):
            details.append(row | {"fds": None, "cwdRole": "unavailable"})
            continue
        if str(directory).endswith(" (deleted)"):
            role = "deleted"
        elif directory.is_relative_to(cwd):
            role = "workspace"
        elif any(directory.is_relative_to(path) for path in directories):
            role = "private-state"
        else:
            role = "other"
        details.append(row | {"fds": fd_count, "cwdRole": role})
    return details


def usage(path):
    files, size = 0, 0
    for root, _, names in os.walk(path, followlinks=False):
        for name in names:
            try:
                size += (Path(root) / name).lstat().st_size
                files += 1
            except FileNotFoundError:
                continue
    return {"files": files, "logicalBytes": size}


def state_sizes(paths):
    return {name: usage(path) for name, path in paths.items()}


def validate_plan(plan, settings):
    local = {"batches": [[job | {
        "cwd": str(Path(job["cwd"]).resolve()),
        "paths": {key: str(Path(path).resolve()) for key, path in job["paths"].items()},
        "canLaunch": Path(job["argv"][0]).is_absolute() and Path(job["cwd"]).is_dir(),
    } for job in batch] for batch in plan["batches"]]}
    error = plan_error(local, settings)
    if error is not None:
        raise ValueError(error)


def start_job(job, out, stack):
    directory = out / job["label"]
    directory.mkdir()
    paths = {name: Path(path) for name, path in job["paths"].items()}
    before = state_sizes(paths)
    stdout = stack.enter_context((directory / "stdout.log").open("wb"))
    stderr = stack.enter_context((directory / "stderr.log").open("wb"))
    samples = stack.enter_context((directory / "proc.jsonl").open("w", encoding="utf-8"))
    time_file = directory / "time.txt"
    command = ["/usr/bin/time", "-f", "%e|%U|%S|%M|%x", "-o", str(time_file), "--", *job["argv"]]
    written = datetime.now(timezone.utc).isoformat()
    started = time.monotonic()
    try:
        child = subprocess.Popen(command, cwd=job["cwd"], env=os.environ | job["env"],
                                 stdout=stdout, stderr=stderr, start_new_session=True)
    except OSError as error:
        write_json(directory / "launch-error.json", native_error("launch", command[0], error))
        raise
    observed = set()
    errors = []
    stack.callback(cleanup, child, observed, errors)
    return {"job": job, "child": child, "directory": directory, "paths": paths, "before": before,
            "samples": samples, "started": started, "startedUtc": written, "observed": observed,
            "peakRss": 0, "peakProcessCount": 0, "peakFds": 0, "frameCount": 0, "signal": None,
            "signalsSent": [], "commands": set(), "finished": None, "processErrors": errors}


def sample_job(run, table, now):
    child, job = run["child"], run["job"]
    if run["finished"] is not None:
        return 0, 0
    elapsed = now - run["started"]
    rows = owned_rows(table, child.pid, run["observed"])
    run["observed"].update(process_identity(row) for row in rows)
    run["commands"].update(row["command"] for row in rows)
    details = process_details(rows, Path(job["cwd"]), run["paths"].values())
    rss = sum(row["rssKiB"] for row in rows)
    run["peakRss"] = max(run["peakRss"], rss)
    run["peakProcessCount"] = max(run["peakProcessCount"], len(rows))
    run["peakFds"] = max(run["peakFds"], sum(row["fds"] or 0 for row in details))
    run["frameCount"] += 1
    run["samples"].write(json.dumps({"elapsedSeconds": round(elapsed, 5), "processes": details}) + "\n")
    if child.poll() is not None:
        run["finished"] = now
    return rss, len(rows)


def enforce_watchdog(run, rss, batch_rss, now, settings):
    if run["finished"] is not None:
        return
    child, job = run["child"], run["job"]
    elapsed = now - run["started"]
    if run["signal"] is None:
        reason = interruption(job, elapsed, rss, batch_rss, settings, interrupted)
        if reason:
            run["signal"] = reason
            run["signalsSent"].append({"signal": "SIGTERM", "elapsedSeconds": elapsed})
            signal_group(child.pid, signal.SIGTERM, run["processErrors"])
    elif len(run["signalsSent"]) == 1 and elapsed >= run["signalsSent"][0]["elapsedSeconds"] + 2:
        run["signalsSent"].append({"signal": "SIGKILL", "elapsedSeconds": elapsed})
        signal_group(child.pid, signal.SIGKILL, run["processErrors"])
    elif len(run["signalsSent"]) == 2 and elapsed >= run["signalsSent"][1]["elapsedSeconds"] + 5:
        run["finished"] = now
        run["processErrors"].append({"operation": "watchdog", "target": child.pid,
                                     "message": "leader did not exit after SIGKILL"})


def summarize_job(run):
    child = run["child"]
    job = run["job"]
    errors = run["processErrors"]
    remaining, after_cleanup = cleanup(child, run["observed"], errors)
    after = state_sizes(run["paths"])
    termination = run["signal"] or "exited"
    valid = matches_plan(job, termination, child.returncode, remaining, after_cleanup, errors)
    result = {
        "label": job["label"], "cwd": job["cwd"], "argv": job["argv"], "environment": job["env"],
        "startedUtc": run["startedUtc"], "wallSeconds": round(run["finished"] - run["started"], 5),
        "exitCode": child.returncode, "termination": termination, "signalsSent": run["signalsSent"],
        "valid": valid, "observedProcessCount": len(run["observed"]), "observedCommands": sorted(run["commands"]),
        "samples": run["frameCount"], "peakSampledAggregateRssKiB": run["peakRss"],
        "peakSampledProcesses": run["peakProcessCount"], "peakSampledFds": run["peakFds"],
        "survivorsAtExit": remaining, "survivorsAfterCleanup": after_cleanup,
        "processErrors": errors,
        "storageBefore": run["before"], "storageAfter": after,
    }
    timing = run["directory"] / "time.txt"
    if timing.exists():
        row = timing.read_text(encoding="utf-8").splitlines()
        if row and len(row[-1].split("|")) == 5:
            wall, user, system, maximum_rss, status = row[-1].split("|")
            result["gnuTime"] = {"wallSeconds": float(wall), "userSeconds": float(user),
                                 "systemSeconds": float(system), "maximumResidentKiB": int(maximum_rss),
                                 "status": int(status)}
    return result


def run_batch(batch, out, settings):
    runs = []
    peak_rss, peak_processes, concurrent_samples = 0, 0, 0
    with ExitStack() as stack:
        for job in batch:
            runs.append(start_job(job, out, stack))
        while any(run["finished"] is None for run in runs):
            table = process_table()
            now = time.monotonic()
            measurements = [sample_job(run, table, now) for run in runs]
            batch_rss = sum(rss for rss, _ in measurements)
            for run, (rss, _) in zip(runs, measurements, strict=True):
                enforce_watchdog(run, rss, batch_rss, now, settings)
            peak_rss = max(peak_rss, batch_rss)
            peak_processes = max(peak_processes, sum(count for _, count in measurements))
            if sum(count > 0 for _, count in measurements) > 1:
                concurrent_samples += 1
            if any(run["finished"] is None for run in runs):
                time.sleep(settings["sampleSeconds"])
        result = [summarize_job(run) for run in runs]
        adopted = cleanup_adopted({run["child"].pid for run in runs})
        clean = not (adopted["survivorsAtExit"] or adopted["survivorsAfterCleanup"] or adopted["errors"])
        for run, row in zip(runs, result, strict=True):
            row["valid"] = row["valid"] and clean
            row["completed"] = row["valid"] and row["termination"] == "exited"
            write_json(run["directory"] / "resource.json", row)
        batch_result = {
            "labels": [job["label"] for job in batch],
            "wallSeconds": round(max(run["finished"] for run in runs) - min(run["started"] for run in runs), 5),
            "peakSampledAggregateRssKiB": peak_rss, "peakSampledProcesses": peak_processes,
            "concurrentSamples": concurrent_samples,
            "adopted": adopted,
        }
        return result, batch_result


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("frozen_config", type=Path)
    parser.add_argument("local_plan", type=Path)
    parser.add_argument("fresh_output", type=Path)
    args = parser.parse_args()
    config = json.loads(args.frozen_config.read_bytes())
    plan = json.loads(args.local_plan.read_bytes())
    validate_plan(plan, config["settings"])
    out = args.fresh_output.resolve()
    out.mkdir()
    write_json(out / "plan.json", plan)
    results = []
    batches = []
    start = resource.getrusage(resource.RUSAGE_SELF)
    try:
        enable_subreaper()
        for batch in plan["batches"]:
            if interrupted:
                break
            observed, profile = run_batch(batch, out, config["settings"])
            results.extend(observed)
            batches.append(profile)
            write_json(out / "summary.json", results)
            write_json(out / "batches.json", batches)
    except OSError as error:
        write_json(out / "monitor-error.json", native_error("benchmark", os.getpid(), error))
        return 1
    finally:
        final = cleanup_adopted(set())
        write_json(out / "final-ownership.json", final)
    end = resource.getrusage(resource.RUSAGE_SELF)
    write_json(out / "sampler.json", {"userSeconds": end.ru_utime - start.ru_utime,
                                     "systemSeconds": end.ru_stime - start.ru_stime})
    if interrupted:
        return 130
    clean = not (final["survivorsAtExit"] or final["survivorsAfterCleanup"] or final["errors"])
    return 0 if clean and all(row["valid"] for row in results) else 1


def handle_interrupt(_number, _frame):
    global interrupted
    interrupted = True


if __name__ == "__main__":
    signal.signal(signal.SIGTERM, handle_interrupt)
    signal.signal(signal.SIGINT, handle_interrupt)
    try:
        raise SystemExit(main())
    except KeyboardInterrupt:
        raise SystemExit(130) from None
