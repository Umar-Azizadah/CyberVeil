"""Package a verified Heart player. Keep Unity's separate debug output local."""
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED
from shutil import copyfile
import re
import sys

root = Path(__file__).resolve().parents[2] / "Build"
review = next((name for name in ("Crimson", "Immune", "Journey", "M3", "M2")
               if "--" + name.lower() in sys.argv), "")
player = root / ("Heart-" + (review or "Restored"))
required = (
    "CyberVeil.exe", "UnityPlayer.dll", "CyberVeil_Data/level0",
    "CyberVeil_Data/Managed/Assembly-CSharp.dll", "Colossus.md",
    "cinzel_OFL.txt", "rajdhani_OFL.txt",
)

def verify_runs(logs, all_routes=False):
    """Check the entire log, including scene teardown after the gameplay verdict."""
    pending = {0, 1, 2}
    for path in sorted(logs, key=lambda p: p.stat().st_mtime, reverse=True):
        text = path.read_text(encoding="utf-8", errors="replace")
        route = re.search(r"^QA profile .* treatment ([012]),", text, re.M)
        if route and int(route[1]) not in pending:
            continue
        faults = ("Exception:", "Non-Legacy animations cannot be sampled", "QA FAIL", "Shader error", "Missing Colossus audio",
                  "QA failed to progress", "remaining Allocations on the JobTempAlloc")
        if not re.search(r"^QA PASS after ", text, re.M) or any(fault in text for fault in faults):
            sys.exit(f"Check {path.name} before packaging.")
        if not all_routes:
            return
        if not route or "CodeReloadManager destroyed" not in text:
            sys.exit(f"Missing profile or shutdown in {path.name}.")
        if "16/16 original combat clips" not in text:
            sys.exit(f"Check audio in {path.name}.")
        pending.remove(int(route[1]))
        print(f"Verified {path.name} through player shutdown.")
        if not pending:
            return
    sys.exit(f"Missing route treatments {sorted(pending)} in this build.")


def main():
    if review in ("M3","Journey","Immune","Crimson") and (player / required[3]).is_file():
        copyfile(root.parent / "docs/Colossus.md", player / "Colossus.md")
        for source in (root.parent / "Assets/Colossus/Resources/Type").glob("*_OFL.txt"):
            copyfile(source, player / source.name)
    for name in required:
        if not (player / name).is_file():
            sys.exit(f"Incomplete Windows build: {name}")
    logs = [f for f in root.glob(f"{review}-Route-*.log" if review else "Test-*.log") if f.stat().st_mtime > (player / required[3]).stat().st_mtime]
    if not logs:
        sys.exit("Test the new player with -cvTest first.")
    if review in ("Journey","Immune","Crimson") and "--all-routes" in sys.argv:
        by_name = {f.stem: f for f in logs}
        for route in ("East", "West", "Trial", "Clean", "Vow"):
            key = f"{review}-Route-{route}"
            if key not in by_name:
                sys.exit(f"Missing new run for {route}")
            verify_runs([by_name[key]])
            data = by_name[key].read_text(encoding="utf-8", errors="replace")
            required_tags = ["QA Spine clear", "QA guardian fallen f5", "QA guardian fallen f8",
                             "QA draft 4", "CodeReloadManager destroyed"]
            if review in ("Immune","Crimson"):
                required_tags.extend(["QA evolution ", "QA clear 0 ", "QA clear 1 ", "QA clear 2 ", "QA clear 4 "])
                if route == "East":
                    required_tags.append("QA clear 3 ")
                if "Vein mist unavailable" in data:
                    sys.exit(f"Missing atmosphere in {route}")
            if not all(tag in data for tag in required_tags):
                sys.exit(f"Incomplete route {route}")
    if review in ("Immune","Crimson") and "--all-routes" in sys.argv:
        # Reject a green ending reached after a runtime fault. Check the
        # separate save process against the exact ID suspended by this build.
        probes = {}
        for probe, signature in {
            "Soak": "QA PASS 20 reconstructions",
            "Pad": "QA pad PASS",
            "Explore": "QA PASS aqueduct circuit",
            "Suspend": "QA PASS suspended",
            "Resume": "QA PASS after",
            "Brawl": "QA PASS after"
        }.items():
            path = root / f"{review}-Probe-{probe}.log"
            if not path.is_file() or path.stat().st_mtime <= (player / required[3]).stat().st_mtime:
                sys.exit(f"Missing current {probe} check")
            report = probes[probe] = path.read_text(encoding="utf-8", errors="replace")
            if signature not in report or "CodeReloadManager destroyed" not in report or any(
                    fault in report for fault in ("Exception:", "QA FAIL", "Shader error",
                    "Non-Legacy animations cannot be sampled", "QA failed to progress")):
                sys.exit(f"Check {probe} before packaging")
        match = re.search(r"QA PASS suspended ([^,]+),", probes["Suspend"])
        if not match or f"QA resumed {match[1]}," not in probes["Resume"]:
            sys.exit("Different test expeditions used for suspend and resume")
        if "QA PASS first visit, shield stagger and 72 Lung angles" not in probes["Soak"]:
            sys.exit("Check first visit and camera sweep")
        opening = by_name[f"{review}-Route-West"].read_text(encoding="utf-8", errors="replace")
        if review == "Crimson":
            for check in ("QA PASS biter commitment", "QA PASS shield counter and flank"):
                if check not in probes["Soak"]:
                    sys.exit(f"Missing combat check: {check}")
            if "QA duel Pounce" not in opening or "QA duel Butt" not in opening:
                sys.exit("Check the sentry and pounce attacks")
        sequence = ["QA first awakening", "QA sentries awaken", "QA first relic after",
                    "QA draft 1", "QA wave 0/1", "QA evolution ", "QA clear 0 "]
        start = 0
        for cue in sequence:
            pos = opening.find(cue, start)
            if pos < 0:
                sys.exit(f"Opening sequence missing {cue}")
            start = pos + len(cue)
        print("Verified first awakening, camera, combat, map circuit, controller and save checks.")
    verify_runs(logs, "--all-routes" in sys.argv)
    archive = root / (f"CyberVeil-{review}-Windows-x64.zip" if review else "CyberVeil-Windows-x64.zip")
    folder = "CyberVeil/"
    # Unity includes existing TextMesh Pro resources even in the isolated scene.
    for source in (root.parent / "Assets" / "TextMesh Pro").rglob("*.txt"):
        if not source.name.startswith("LineBreaking"):
            copyfile(source, player / source.name)
    # A reused build folder may still contain old developer notes.
    files = [p for p in player.iterdir() if p.is_file() and
             (p.name == "Colossus.md" or p.suffix.lower() in {".exe", ".dll", ".txt"})]
    for directory in ("CyberVeil_Data", "MonoBleedingEdge", "D3D12"):
        files.extend(p for p in (player / directory).rglob("*") if p.is_file() and p.suffix.lower() != ".pdb")
    with ZipFile(archive, "w", compression=ZIP_DEFLATED, compresslevel=4) as package:
        for file in sorted(files):
            package.write(file, folder + file.relative_to(player).as_posix())
    with ZipFile(archive) as package:
        assert package.testzip() is None
        for name in required:
            assert folder + name in package.namelist()
    print(f"Checked {len(files)} files, {archive.stat().st_size / 1048576:.1f} MiB in {archive}")

if __name__ == "__main__":
    main()
