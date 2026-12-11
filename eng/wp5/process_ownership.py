"""Linux process ownership, signalling and native cleanup evidence."""

import ctypes
import os
from pathlib import Path
import signal
from subprocess import TimeoutExpired
import time

from domain.benchmark_plan import owned_rows, process_identity

PROC = Path("/proc")
KIB_PER_PAGE = os.sysconf("SC_PAGE_SIZE") // 1024
PR_SET_CHILD_SUBREAPER = 36


def enable_subreaper():
    prctl = ctypes.CDLL(None, use_errno=True).prctl
    prctl.argtypes = [ctypes.c_int, *([ctypes.c_ulong] * 4)]
    prctl.restype = ctypes.c_int
    if prctl(PR_SET_CHILD_SUBREAPER, 1, 0, 0, 0) != 0:
        number = ctypes.get_errno()
        raise OSError(number, os.strerror(number))


def process_row(pid):
    try:
        content = (PROC / str(pid) / "stat").read_text(encoding="utf-8", errors="replace")
    except (FileNotFoundError, ProcessLookupError, PermissionError):
        return None
    end = content.rindex(")")
    fields = content[end + 2:].split()
    return {
        "pid": pid, "command": content[content.index("(") + 1:end], "state": fields[0],
        "parent": int(fields[1]), "group": int(fields[2]), "startTick": int(fields[19]),
        "threads": int(fields[17]), "rssKiB": max(0, int(fields[21])) * KIB_PER_PAGE,
    }


def process_table():
    table = {}
    for path in PROC.iterdir():
        if path.name.isdecimal():
            row = process_row(int(path.name))
            if row is not None:
                table[row["pid"]] = row
    return table


def native_error(operation, target, error):
    return {"operation": operation, "target": target, "errno": getattr(error, "errno", None),
            "type": type(error).__name__, "message": str(error)}


def signal_group(group, number, errors):
    try:
        os.killpg(group, number)
    except ProcessLookupError:
        return
    except OSError as error:
        errors.append(native_error("killpg", group, error))


def signal_identity(row, number):
    descriptor = os.pidfd_open(row["pid"])
    try:
        current = process_row(row["pid"])
        if current is not None and process_identity(current) == process_identity(row):
            signal.pidfd_send_signal(descriptor, number)
    finally:
        os.close(descriptor)


def stop_rows(rows, errors, deliver=signal_identity):
    for row in rows:
        try:
            deliver(row, signal.SIGKILL)
        except ProcessLookupError:
            continue
        except OSError as error:
            errors.append(native_error("pidfd_send_signal", row["pid"], error))


def wait_until_stopped(get_rows, timeout=2):
    deadline = time.monotonic() + timeout
    rows = get_rows()
    while rows and time.monotonic() < deadline:
        time.sleep(0.05)
        rows = get_rows()
    return rows


def cleanup(child, observed, errors):
    if child.poll() is None:
        signal_group(child.pid, signal.SIGKILL, errors)
        try:
            child.wait(timeout=5)
        except TimeoutExpired as error:
            errors.append(native_error("wait", child.pid, error))

    def live_rows():
        return owned_rows(process_table(), child.pid, observed)

    remaining = live_rows()
    if not remaining:
        return remaining, remaining
    stop_rows(remaining, errors)
    return remaining, wait_until_stopped(live_rows)


def cleanup_adopted(leader_pids, deliver=signal_identity):
    """Reap orphans inherited by this dedicated benchmark process."""
    parent = os.getpid()
    reaped, errors = [], []

    def live_adopted():
        children = [
            row for row in process_table().values()
            if row["parent"] == parent and row["pid"] not in leader_pids
        ]
        for row in children:
            if row["state"] == "Z":
                try:
                    pid, status = os.waitpid(row["pid"], os.WNOHANG)
                    if pid:
                        reaped.append(row | {"exitCode": os.waitstatus_to_exitcode(status)})
                except ChildProcessError as error:
                    errors.append(native_error("waitpid", row["pid"], error))
        return [row for row in children if row["state"] != "Z"]

    remaining = live_adopted()
    stop_rows(remaining, errors, deliver)
    after = wait_until_stopped(live_adopted) if remaining else remaining
    return {"survivorsAtExit": remaining, "survivorsAfterCleanup": after,
            "reaped": reaped, "errors": errors}
