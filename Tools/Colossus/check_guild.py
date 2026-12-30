"""Run the real two-scene Windows player on isolated, disposable profiles.

python Tools/Colossus/check_guild.py --exe Build/CyberVeil-M5-Review/CyberVeil/CyberVeil.exe --out Build/M5-Check
"""
import argparse
from concurrent.futures import ThreadPoolExecutor
import json
from pathlib import Path
import re
import subprocess
import time
from uuid import uuid4

from check_heart import FAULT


# Each sequence uses one profile. Each step launches a separate player.
ROUTES = {
    "cycles": ["Mixed"],
    "lung": ["LungDraft", "LungRank", "Lung"],
    "hunt": ["Hunt"],
    "stress": ["Stress"],
    "thirty": ["Lung"],
    "normal": ["Lung"],
    "continuation": ["Draft", "Evolve", "Decision", "Entry", "Full"],
    "bank": ["Result", "Review", "Review", "Short"],
    "founder": ["Fall", "Chamber", "Recover", "Abandon"],
    "travel": ["Travel"],
}


def validate_cycles(log):
    inventories = [dict((k, int(v)) for k, v in re.findall(r"(\w+)=(\d+)", line))
                   for line in log.splitlines() if line.startswith("CV LOOP inventory")]
    if [entry["cycle"] for entry in inventories] != list(range(1, 21)):
        raise ValueError("incomplete cycle count")
    if len(set(re.findall(r"CV LOOP receipt \w+ id=(\w+)", log))) != 20:
        raise ValueError("expected twenty unique receipts")
    for key in ("objects", "meshes", "materials", "audio", "clips"):
        if len({row[key] for row in inventories[4:]}) != 1:
            raise ValueError("unstable HQ inventory for " + key)
    return inventories


def run_case(name, exe, out):
    slot = "QA" + uuid4().hex
    result = {"slot": slot, "steps": [], "errors": []}
    carry = None
    for index, step in enumerate(ROUTES[name]):
        log = out / f"{name}-{index}-{step}.log"
        args = [str(exe), "-batchmode", "-screen-fullscreen", "0", "-screen-width",
                str({"travel": 960, "bank": 1152, "founder": 1080, "cycles": 1280, "lung": 1300,
                     "hunt": 1360, "stress": 1440, "thirty": 1260, "normal": 1320}.get(name, 1200)),
                "-screen-height", "720", "-cvGuildTest", "-cvGuildSlot", slot, "-logFile", str(log)]
        args.extend(["-cvGuildTravel"] if step == "Travel" else ["-cvGuildLoop", step])
        if name == "thirty":
            args.append("-cvThirty")
        start = time.monotonic()
        print(name, step, flush=True)
        try:
            player = subprocess.run(args, cwd=exe.parent, timeout=900 if step == "Mixed" else 240,
                                    creationflags=subprocess.CREATE_NO_WINDOW)
            text = log.read_text(encoding="utf-8", errors="replace")
            elapsed = round(time.monotonic() - start, 2)
            result["steps"].append({"step": step, "seconds": elapsed, "exit": player.returncode,
                                    "log": log.name})
            fault = FAULT.search(text)
            if fault:
                raise ValueError(text[fault.start():].splitlines()[0])
            if player.returncode or "CV TRAVEL PASS" not in text or "CodeReloadManager destroyed" not in text:
                raise ValueError("player failed, stopped early or did not shut down")
            if step != "Travel" and "CV LOOP PASS " + step not in text:
                raise ValueError("wrong verdict")
            if step == "Mixed":
                result["inventory"] = validate_cycles(text)
            if step in ("Lung", "Hunt", "Stress") and name != "lung":
                result["pace"] = re.findall(r"^CV PACE (.+)$", text, re.M)
                contacts = re.findall(r"^CV IMPACT (\w+) .* kick=([\d.]+) .* frameMs=([\d.]+)", text, re.M)
                result["contacts"] = sorted({c[0] for c in contacts})
                if not contacts or len(result["pace"]) != 3 or not re.search(r"CV RECOIL samples=[1-9]", text):
                    raise ValueError("missing combat, recovery or pacing samples")
                result["peak_kick_m"] = max(float(c[1]) for c in contacts)
                result["median_frame_ms"] = sorted(float(c[2]) for c in contacts)[len(contacts)//2]
                if result["peak_kick_m"] > 0.25 or "CV PACE depth=2" not in text:
                    raise ValueError("invalid recoil or missing wing")
                if step == "Hunt" and ("hunt=True" not in text or "earned=9" not in text):
                    raise ValueError("hunt target or reward")
                if step != "Hunt" and ("zone=2" not in text or "earned=8" not in text):
                    raise ValueError("Lung target or reward")
            if name == "continuation":
                for line in text.splitlines():
                    if line.startswith(("CV LOOP decision ", "CV LOOP carry ")) and "cargo=3 " in line:
                        value = line.split(" ", 3)[3]
                        if carry and carry != value:
                            raise ValueError("decision and arrival diverged across relaunch")
                        carry = value
                        result.setdefault("matches", []).append(value)
            if name == "bank" and step == "Short" and "bank=6 earned=3 lost=0 xp=4" not in text:
                raise ValueError("reopening the result changed the wallet")
        except (OSError, ValueError, KeyError, subprocess.TimeoutExpired) as error:
            result["errors"].append(f"{step} failed. {error}")
            break
    if name == "continuation" and len(result.get("matches", [])) != 4:
        result["errors"].append("missing decision / arrival verification")
    print(name, result["errors"] or "PASS", flush=True)
    return name, result


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--exe", required=True, type=Path)
    parser.add_argument("--out", required=True, type=Path)
    parser.add_argument("--only", nargs="+", choices=list(ROUTES), default=list(ROUTES))
    parser.add_argument("--jobs", type=int, choices=range(1, 6), default=3)
    args = parser.parse_args()
    exe = args.exe.resolve(strict=True)
    out = args.out.resolve()
    out.mkdir(parents=True)
    with ThreadPoolExecutor(args.jobs) as pool:
        results = dict(pool.map(lambda name: run_case(name, exe, out), args.only))
    (out / "summary.json").write_text(json.dumps({"exe": str(exe), "cases": results}, indent=2), encoding="utf-8")
    return int(any(case["errors"] for case in results.values()))


if __name__ == "__main__":
    raise SystemExit(main())
