"""Run Windows Heart pilots without packaging or touching normal profile data.

python Tools/Colossus/check_heart.py --exe Build/Heart-Crimson/CyberVeil.exe --out Build/QA-01
Add --only West Pad Soak for a subset, or --jobs 1 for uncontended measurements.
Run one suite at a time. Suspend and Resume share Unity's disposable HeartQaSlot.
Player screenshots remain in CampaignQA and each path is recorded in summary.json.
"""
import argparse
import ctypes
from datetime import datetime
import json
import os
from pathlib import Path
import re
import subprocess
import time


# Start long pilots first. Schedule Resume immediately after a successful Suspend.
CASES = ("Trial", "Suspend", "East", "Brawl", "West", "Clean", "Vow", "Explore", "Pad", "Soak", "Resume")
SEQUENCES = {
    "Soak": ("PASS storage migration", "PASS biter commitment", "PASS shield counter and flank",
             "PASS first visit, shield stagger and 72 Lung angles", "PASS guardian pursuit",
             "PASS wave sockets and all evolution ranks", "PASS memory gating",
             "PASS 20 reconstructions, empty casts, 1000 seeded plans per order"),
    "Pad": ("pad PASS step 10 page Run controller True",),
    "Explore": ("image 70_Aqueduct", "image 72_Starwell", "image 73_Bellows",
                "PASS aqueduct circuit / 3 valves / 2 vent reversals"),
    "Suspend": ("PASS storage migration", "clear 0 ", "guardian fallen f5", "clear 1 ",
                "draft 2 ", "PASS suspended "),
}
FAULT = re.compile(r"Exception:|QA .*?\bFAIL(?:ED)?\b|Shader error|Missing Colossus audio|"
                   r"Non-Legacy animations cannot be sampled|remaining Allocations on the JobTempAlloc|"
                   r"Vein mist unavailable|QA escaped|fatal error|crash!!!|missingreference|"
                   r"referenced script .* is missing|failed to load", re.I)


def sequence(name):
    if name in SEQUENCES:
        return SEQUENCES[name]
    if name == "East":
        steps = ["clear 0 ", "guardian fallen f8", "clear 2 ", "conduit 2 ", "clear 3 ",
                 "conduit cleared", "guardian fallen f5", "clear 1 ", "conduit reroll spent"]
    else:
        steps = {
            "West": ["first awakening", "duel Butt", "sentries awaken", "first relic after",
                     "draft 1 ", "wave 0/1", "evolution "],
            "Trial": ["impact Charge", "death ", "reconstructed at Nave"],
            "Vow": ["begin resume=False", "draft 1 relic=2 awakened=2 corruption=2"],
            "Resume": ["begin resume=True", "resumed "],
        }.get(name, [])
        if name != "Resume":
            steps += ["clear 0 ", "guardian fallen f5", "clear 1 "]
        steps += ["conduit 1 ", "guardian fallen f8", "clear 2 "]
    return steps + ["draft 4 ", "clear 4 ", "Spine clear", "image 29_VesperArrival",
                    "image 14_Bond", "image 13_End", "profile ", "PASS after "]


def inspect_log(name, text, suspended=None):
    """Validate the entire file, including failures logged after the pilot verdict."""
    errors = []
    fault = FAULT.search(text)
    if fault:
        errors.append("runtime fault: " + text[fault.start():].splitlines()[0][:200])
    cursor = 0
    for tag in ["16/16 original combat clips", *("QA " + s for s in sequence(name)),
                "Input System module state changed to: Shutdown.", "CodeReloadManager destroyed"]:
        index = text.find(tag, cursor)
        if index < 0:
            errors.append("missing or out of order: " + tag)
            break
        cursor = index + len(tag)

    result = {"errors": errors}
    capture = re.search(r"^QA   (.+)$", text, re.M)
    if capture:
        result["captures"] = capture[1].strip()
    if name in ("Suspend", "Resume"):
        marker = "PASS suspended" if name == "Suspend" else "resumed"
        match = re.search(r"^QA " + marker + r" ([^,\s]+, hp=[^\n]+)", text, re.M)
        if not match or (name == "Resume" and suspended != match[1]):
            errors.append("missing or mismatched expedition ID, health or Veil")
        else:
            result["checkpoint"] = match[1]
    if name not in SEQUENCES:
        treatment = {"Trial": 0, "East": 2}.get(name, 1)
        corruption = 0 if name in ("Trial", "Clean") else 4
        if not re.search(rf"^QA draft 4 .* corruption={corruption}$", text, re.M):
            errors.append("wrong final draft corruption")
        profile = re.search(rf"^QA profile .* treatment {treatment},.*$", text, re.M)
        if not profile or "QA evolution " not in text:
            errors.append("missing evolution or expected Garden treatment")
        else:
            result["profile"] = profile[0]
        if name == "West" and "QA duel Pounce" not in text:
            errors.append("missing pounce")
        if name == "Trial" and "with 1 retries" not in text:
            errors.append("expected one reconstruction")
    return result


class ProcessMemoryCounters(ctypes.Structure):
    _fields_ = [("cb", ctypes.c_uint32), ("faults", ctypes.c_uint32),
                ("peak_working_set", ctypes.c_size_t), ("remaining", ctypes.c_size_t * 7)]


def peak_mib(process):
    # CPython retains its Windows process handle until Popen is released.
    counters = ProcessMemoryCounters()
    counters.cb = ctypes.sizeof(counters)
    if ctypes.windll.kernel32.K32GetProcessMemoryInfo(
            ctypes.c_void_p(int(process._handle)), ctypes.byref(counters), counters.cb):
        return round(counters.peak_working_set / 1048576, 1)
    return None


def finish(name, process, start, started_at, peak, timed_out, args, results):
    path = args.out / (name + ".log")
    text = path.read_text(encoding="utf-8", errors="replace") if path.is_file() else ""
    result = inspect_log(name, text, results.get("Suspend", {}).get("checkpoint"))
    result.update(exit_code=process.returncode, elapsed_s=round(time.monotonic() - start, 2),
                  peak_working_set_mib=peak, log=path.name)
    # InitPilot names the capture folder using local wall time, just before Title.
    if "captures" in result:
        stamp = Path(result["captures"]).name
        if re.fullmatch(r"\d{8}-\d{6}-\d{3}", stamp):
            init = datetime.strptime(stamp, "%Y%m%d-%H%M%S-%f").timestamp()
            result["launch_to_init_pilot_s"] = round(init - started_at, 3)
        if any(result["captures"] == r.get("captures") for r in results.values()):
            result["errors"].append("shared capture directory")
    if timed_out:
        result["errors"].append(f"timeout after {args.timeout}s")
    if process.returncode:
        result["errors"].append(f"exit code {process.returncode}")
    if peak is None:
        result["errors"].append("peak working set unavailable")
    return result


def run(args):
    selected = set(args.only or CASES)
    if selected.intersection(("Suspend", "Resume")):
        selected.update(("Suspend", "Resume"))
    queue = [n for n in CASES if n in selected and n != "Resume"]
    running, results = {}, {}
    report = {"exe": str(args.exe), "jobs": args.jobs, "cases": results}
    try:
        while queue or running:
            if queue and len(running) < args.jobs:
                name = queue.pop(0)
                log = args.out / (name + ".log")
                flag = "-cvHud" if name == "West" else "-cv" + name
                cmd = [str(args.exe), "-batchmode", "-cvTest", flag, "-logFile", str(log)]
                print("Starting", name, flush=True)
                start, wall = time.monotonic(), time.time()
                proc = subprocess.Popen(cmd, cwd=args.exe.parent, creationflags=subprocess.CREATE_NO_WINDOW)
                running[name] = (proc, start, wall, None)
            for name, (proc, start, wall, peak) in list(running.items()):
                peak = peak_mib(proc) or peak
                if proc.poll() is None:
                    if time.monotonic() - start < args.timeout:
                        running[name] = (proc, start, wall, peak)
                        continue
                    proc.kill()
                    proc.wait()
                    timed_out = True
                else:
                    timed_out = False
                del running[name]
                result = results[name] = finish(name, proc, start, wall, peak, timed_out, args, results)
                failures = result["errors"]
                print(name, result["elapsed_s"], "s,", peak, "MiB", failures or "PASS", flush=True)
                if name == "Suspend":
                    if failures:
                        results["Resume"] = {"errors": ["skipped after failed Suspend"]}
                    else:
                        queue.insert(0, "Resume")
                (args.out / "summary.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
            time.sleep(0.2)
    finally:
        for proc, *_ in running.values():
            if proc.poll() is None:
                proc.kill()
            proc.wait()
    return int(set(results) != selected or any(r["errors"] for r in results.values()))


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--exe", type=Path, required=True)
    parser.add_argument("--out", type=Path, required=True, help="new directory for logs and summary")
    parser.add_argument("--jobs", type=int, default=4)
    parser.add_argument("--timeout", type=int, default=600, help="wall seconds per process")
    parser.add_argument("--only", nargs="+", choices=CASES, type=str.title)
    args = parser.parse_args()
    args.exe, args.out = args.exe.resolve(), args.out.resolve()
    if os.name != "nt" or args.timeout <= 0 or args.jobs <= 0:
        parser.error("requires Windows and positive --jobs and --timeout")
    data = args.exe.parent / (args.exe.stem + "_Data")
    if (args.exe.suffix.lower() != ".exe" or not args.exe.is_file() or not (data / "level0").is_file()
            or (data / "level1").exists() or not (data / "Managed/Assembly-CSharp.dll").is_file()):
        parser.error("provide a Heart-only Windows Mono player executable")
    if args.out.exists():
        parser.error("output directory must not already exist")
    args.out.mkdir(parents=True)
    return run(args)


if __name__ == "__main__":
    raise SystemExit(main())
