"""Pure validation, ownership selection and watchdog decisions."""


def plan_error(plan, settings):
    if not 1 <= settings["maxWorkers"] <= 2:
        return "The frozen benchmark supports one or two concurrent processes."
    if not 0.05 <= settings["sampleSeconds"] <= 2:
        return "Unsupported process sample interval."
    if not 0 < settings["maxJobSeconds"] <= 600:
        return "Unsupported job deadline."
    if settings["aggregateRssWatchdogKiB"] <= 0:
        return "The RSS watchdog must be positive."
    if "batchRssWatchdogKiB" in settings and settings["batchRssWatchdogKiB"] <= 0:
        return "The batch RSS watchdog must be positive."
    labels = set()
    for batch in plan["batches"]:
        if not 1 <= len(batch) <= settings["maxWorkers"]:
            return "The batch exceeds the frozen worker count."
        if len({job["cwd"] for job in batch}) != len(batch):
            return "Parallel cases require independent workspaces."
        private = [path for job in batch for path in job["paths"].values()]
        if len(private) != len(set(private)):
            return "Parallel cases require independent state paths."
        for job in batch:
            label = job["label"]
            if not label or not label.replace("-", "").isalnum() or label in labels:
                return "Job labels must be distinct file names."
            if not job["canLaunch"]:
                return "Job requires an absolute executable and an existing workspace."
            labels.add(label)
    return None


def process_identity(row):
    return row["pid"], row["startTick"]


def owned_rows(table, group, observed):
    owned = {
        row["pid"] for row in table.values()
        if row["group"] == group or process_identity(row) in observed
    }
    while True:
        children = {row["pid"] for row in table.values() if row["parent"] in owned} - owned
        if not children:
            break
        owned.update(children)
    return [table[pid] for pid in sorted(owned) if table[pid]["state"] != "Z"]


def interruption(job, elapsed, rss, batch_rss, settings, interrupted):
    cancel_at = job.get("cancelAfterSeconds")
    if interrupted or (cancel_at is not None and elapsed >= cancel_at):
        return "cancelled"
    if elapsed >= settings["maxJobSeconds"]:
        return "deadline"
    if rss >= settings["aggregateRssWatchdogKiB"]:
        return "resource-limit"
    batch_limit = settings.get("batchRssWatchdogKiB")
    if batch_limit is not None and batch_rss >= batch_limit:
        return "batch-resource-limit"
    return None


def matches_plan(job, termination, exit_code, survivors, after_cleanup, errors):
    return (
        not (survivors or after_cleanup or errors)
        and termination == job.get("expectedTermination", "exited")
        and (termination != "exited" or exit_code == job["expectedExit"])
    )
