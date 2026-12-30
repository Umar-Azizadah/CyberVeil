"""Snapshot owner-only Heart inputs, then reconstruct an isolated project from the Git index."""
import argparse
from hashlib import sha256
import json
from pathlib import Path
import subprocess
from zipfile import ZipFile, ZIP_DEFLATED

ROOT = Path(__file__).resolve().parents[2]


def git(*args):
    return subprocess.check_output(["git", *args], cwd=ROOT, encoding="utf-8").splitlines()


def inputs():
    paths = git("ls-files", "--others", "--ignored", "--exclude-standard", "--",
                "Assets/Colossus", "Assets/Scenes")
    required = ["Assets/Scenes/CyberVeil_Heart.unity", "Assets/Colossus/HeartGeometry.asset"]
    required += ["Assets/Colossus/Resources/" + p for p in (
        "Anatomy.bytes", "Bestiary/Bat.fbx", "Bestiary/Brood.bytes",
        "Bestiary/Mushroom.fbx", "Bestiary/Golem.fbx", "Knight/CyberKnight.bytes",
        "Knight/ArcaneAxe.bytes", "Effects/Combat.prefab")]
    if not set(required).issubset(paths):
        raise ValueError("Incomplete Heart source. Check private resources before backup.")
    for name in paths:
        if not name.endswith(".meta") and name + ".meta" not in paths:
            raise ValueError(f"Missing metadata for {name}")
        if name.endswith(".meta") and not (ROOT / name[:-5]).exists():
            raise ValueError(f"Orphan metadata {name}")
    return paths


def digest(path):
    return sha256(path.read_bytes()).hexdigest()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("backup", type=Path, help="new private ZIP outside the repository")
    parser.add_argument("project", type=Path, help="new restore folder inside Build")
    args = parser.parse_args()
    backup, project = args.backup.resolve(), args.project.resolve()
    if backup.is_relative_to(ROOT) or not project.is_relative_to(ROOT / "Build"):
        parser.error("Keep private backup outside source control and restore under Build/")
    if project.exists() or backup.exists() or git("diff", "--cached", "--name-only"):
        parser.error("Need new destinations and an unchanged index")
    paths = inputs()
    hashes = {name: digest(ROOT / name) for name in paths}
    revision = git("rev-parse", "HEAD")[0]
    backup.parent.mkdir(exist_ok=True, parents=True)
    with ZipFile(backup, "x", compression=ZIP_DEFLATED) as archive:
        for name in paths:
            archive.write(ROOT / name, name)
        archive.writestr("manifest.json", json.dumps({"revision": revision, "files": hashes}, indent=2))
    project.mkdir()
    git("checkout-index", "--all", "--prefix=" + project.as_posix() + "/")
    lfs = git("lfs", "ls-files", "--long")
    for line in lfs:
        oid, _, name = line.split(" ", 2)
        if digest(project / name) != oid:
            raise ValueError(f"LFS content unavailable for {name}")
    with ZipFile(backup) as archive:
        if json.loads(archive.read("manifest.json"))["files"] != hashes:
            raise ValueError("Manifest mismatch")
        for name, expected in hashes.items():
            target = project / name
            target.parent.mkdir(exist_ok=True, parents=True)
            with target.open("xb") as out:
                out.write(archive.read(name))
            if digest(target) != expected or digest(ROOT / name) != expected:
                raise ValueError(f"Changed or corrupt content {name}")
    print(f"{revision} restored {len(hashes)} private files and {len(lfs)} LFS objects")
    print(f"Backup {backup} SHA256 {digest(backup)}")


if __name__ == "__main__":
    main()
