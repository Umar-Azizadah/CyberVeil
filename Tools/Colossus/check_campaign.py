"""Exercise the campaign Windows player on disposable profiles, including cold restarts."""
import argparse
from concurrent.futures import ThreadPoolExecutor
import json
from pathlib import Path
import subprocess
from uuid import uuid4

from check_heart import FAULT

# One save slot per scenario. Every string launches a new process.
CASES = {
    "west": ["M7SafeWest", "M7Restart"],
    "east": ["M7SafeEast", "M7Restart"],
    "west_risk": ["M7RiskWest", "M7Restart"],
    "east_risk": ["M7RiskEast", "M7Restart"],
    "altar": ["M7RiskCrossing", "M7RiskGift", "M7RiskSpine", "M7Altar", "M7Coda", "M7Resume", "M7Restart"],
    "vesper_loss": ["M7SafeEastFront", "M7Loss"],
    "decline": ["M7RiskWestDecline"],
    "opening": ["FieldNave"],
    "hunt": ["FieldCrown"],
    "lung": ["FieldLung"],
    "roster": ["OrderRecruit"],
    "extinction": ["OrderExtinct"],
    "risk": ["OrderShop", "OrderCrown"],
    "safe": ["OrderSafe"],
    "succession": ["OrderLoss"],
    "counterattack": ["OrderLung"],
    "chain": ["OrderShop", "OrderDecision", "OrderEntry", "OrderFinal", "OrderReceipt", "OrderReview"],
    "funds": ["OrderFunds"],
    "series": ["OrderSeries"],
    "travel": ["Travel"],
    "checkpoint": ["FieldNavePause", "FieldNave"],
    "kits": ["Kits"],
}


def run(name, exe, out):
    slot = "M7" + uuid4().hex
    width = 1160 + 20 * list(CASES).index(name)
    report = {"slot": slot, "steps": [], "errors": []}
    for i, step in enumerate(CASES[name]):
        print(name, step, flush=True)
        log = out / f"{name}-{i}-{step}.log"
        args = [str(exe), "-batchmode", "-screen-fullscreen", "0", "-screen-width", str(width),
                "-screen-height", "720", "-cvGuildTest", "-cvGuildSlot", slot, "-cvGuildLoop", step,
                "-logFile", str(log)]
        if step == "Travel":
            args[args.index("-cvGuildLoop"):args.index("-logFile")] = ["-cvGuildTravel"]
        if name == "decline":
            args.append("-cvAlternatePressure")
        if name == "lung":
            args.append("-cvThirty")
        try:
            player = subprocess.run(args, cwd=exe.parent, timeout=540 if step.startswith("M7") else 300,
                                    creationflags=subprocess.CREATE_NO_WINDOW)
            text = log.read_text(encoding="utf-8", errors="replace")
            report["steps"].append({"step": step, "log": log.name, "exit": player.returncode})
            fault = FAULT.search(text)
            if fault:
                raise ValueError(text[fault.start():].splitlines()[0])
            marker = "CV KITS PASS" if step == "Kits" else (
                "CV M7 PASS " if step.startswith("M7") else "CV M6 PASS ") + step
            if player.returncode or any(v not in text for v in ("CV TRAVEL PASS",
                    marker, "CodeReloadManager destroyed")):
                raise ValueError("player failed or stopped before shutdown")
        except (OSError, ValueError, subprocess.TimeoutExpired) as err:
            report["errors"].append(f"{step} failed. {err}")
            break
    print(name, report["errors"] or "PASS", flush=True)
    return name, report


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--exe", type=Path, required=True)
    parser.add_argument("--out", type=Path, required=True)
    parser.add_argument("--jobs", type=int, default=4, choices=range(1, 6))
    parser.add_argument("--only", nargs="+", choices=list(CASES), default=list(CASES))
    args = parser.parse_args()
    exe = args.exe.resolve(strict=True)
    out = args.out.resolve()
    out.mkdir(parents=True)
    with ThreadPoolExecutor(args.jobs) as pool:
        cases = dict(pool.map(lambda name: run(name, exe, out), args.only))
    (out / "summary.json").write_text(json.dumps({"exe": str(exe), "cases": cases}, indent=2),
                                      encoding="utf-8")
    return int(any(case["errors"] for case in cases.values()))


if __name__ == "__main__":
    raise SystemExit(main())
