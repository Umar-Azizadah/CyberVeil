"""Restore the owner's combat recordings from the original Windows player.

Usage: python recover_combat.py PATH_TO_CyberVeil_Data [--check]
Requires UnityPy 1.25.2. No scene writes or automatic package installation.
"""
from io import BytesIO
from pathlib import Path
from struct import unpack_from
import argparse
import hashlib
import wave

import UnityPy

OUTPUT = Path(__file__).resolve().parents[3] / "Assets/Colossus/Resources/OriginalAudio"
# Original SoundManager keys, sharedassets0 object IDs and exact source labels.
ROLES = {
    "WALK": [(327, "hero_run_footsteps_stone (1)")],
    "ATTACK": [(340, "transitional-swipe-211688 (1)")],
    "SLASH": [(339, "sword-slash-02-266315")],
    "PLAYERDAMAGE": [(314, "damage2")],
    "ENEMYDAMAGE": [(319, "495117__nebulasnails__wet-splat-2"),
                    (310, "495118__nebulasnails__wet-splat-1"),
                    (333, "wet-squelchy-impact-352302 (1)")],
    "DASH": [(313, "dashNoise")],
    "GROUNDSLAM1": [(325, "groundSlam22")],
    "WINDUP": [(341, "chargeUp2")],
    "WHOOSH": [(338, "whoosh")],
    "CHARGEUP": [(321, "veymarchargeuo")],
    "MUSHROOMWHOOSH": [(324, "mushroomWhoosh")],
    "ENEMYDEATH": [(336, "enemyDeath")],
    "VEILSURGEACTIVATION": [(309, "veilSurgeActivation")],
    "VEILSURGEACTIVE": [(316, "veilSurgeActive")],
}


def sound_table(scene):
    """Read only the serialized SoundList[] on the legacy SoundManager."""
    env = UnityPy.load(str(scene))
    for obj in env.objects:
        if obj.type.name != "MonoBehaviour":
            continue
        raw = obj.get_raw_data()
        if b"ATTACKLOCK" not in raw or b"VEILSURGEACTIVE" not in raw:
            continue
        cursor = raw.index(b"WALK") - 8
        size, = unpack_from("<i", raw, cursor)
        cursor += 4
        table = {}
        for _ in range(size):
            length, = unpack_from("<i", raw, cursor)
            cursor += 4
            role = raw[cursor:cursor + length].decode("utf-8")
            cursor = (cursor + length + 3) & ~3
            count, = unpack_from("<i", raw, cursor)
            cursor += 4
            table[role] = []
            for _ in range(count):
                index, path_id = unpack_from("<iq", raw, cursor)
                cursor += 12
                if index and obj.assets_file.externals[index - 1].path == "sharedassets0.assets":
                    table[role].append(path_id)
        return table
    raise ValueError(f"Missing SoundManager in {scene.name}")


def recover(root, check):
    for level in ("level1", "level2"):
        table = sound_table(root / level)
        for role, entries in ROLES.items():
            if table.get(role) != [i for i, _ in entries]:
                raise ValueError(f"{level} differs at {role}. Check the source build.")
    env = UnityPy.load(str(root / "sharedassets0.assets"))
    bank = {obj.path_id: obj for obj in env.objects if obj.type.name == "AudioClip"}
    files = {}
    for entries in ROLES.values():
        for number, label in entries:
            clip = bank[number].read()
            if clip.m_Name != label:
                raise ValueError(f"Clip {number} has unexpected name {clip.m_Name}")
            data, = clip.samples.values()
            with wave.open(BytesIO(data)) as wav:
                if wav.getsampwidth() != 2 or not wav.getnframes() or abs(
                        wav.getnframes() / wav.getframerate() - clip.m_Length) > .001:
                    raise ValueError(f"Invalid decode for {label}")
            target = OUTPUT / (label + ".wav")
            if target.exists():
                if target.read_bytes() != data:
                    raise ValueError(f"Existing local recording differs. Preserved {target}")
            elif check or target.with_suffix(".wav.meta").exists():
                raise ValueError(f"Missing local recording {target}")
            files[target] = data
    for path, content in files.items():
        if not check and not path.exists():
            OUTPUT.mkdir(parents=True, exist_ok=True)
            with path.open("xb") as f:
                f.write(content)
        print(hashlib.sha256(content).hexdigest()[:16], path.name)
    print(f"Verified {len(files)} original clips against both scene tables.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("player_data", type=Path)
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()
    recover(args.player_data, args.check)
