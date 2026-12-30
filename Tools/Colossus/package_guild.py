"""Pack and verify a two-scene Windows guild player without modifying the build."""
import argparse
import hashlib
from pathlib import Path
import re
from zipfile import BadZipFile, ZIP_DEFLATED, ZipFile


ASSETS = Path(__file__).resolve().parents[2] / "Assets"
ROOT = "CyberVeil/"
DATA = "CyberVeil_Data/"
GAME = DATA + "Managed/Assembly-CSharp.dll"

# Unity 6000.7 Mono release inventory. Use an explicit list because the output
# directory can contain older builds, symbols and local test files. Unity lists
# stripped DLLs in ScriptingAssemblies.json, so it is not a shipping manifest.
NATIVE = """
CyberVeil.exe UnityCrashHandler64.exe UnityPlayer.dll D3D12/D3D12Core.dll
concrt140.dll dstorage.dll dstoragecore.dll msvcp140.dll msvcp140_1.dll
msvcp140_2.dll msvcp140_atomic_wait.dll msvcp140_codecvt_ids.dll
vcruntime140.dll vcruntime140_1.dll vcruntime140_threads.dll
MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll
MonoBleedingEdge/EmbedRuntime/MonoPosixHelper.dll
CyberVeil_Data/Plugins/x86_64/lib_burst_generated.dll
""".split()
MANAGED = """
Assembly-CSharp Mono.Security mscorlib System.Configuration System.Core System
System.Numerics System.Runtime.CompilerServices.Unsafe System.Xml
Unity.InputSystem Unity.InputSystem.ForUI Unity.InternalAPIEngineBridge.004
Unity.InternalAPIEngineBridge.ObjectDispatcher.Runtime
Unity.InternalAPIEngineBridge.RenderPipelines.Core.Runtime Unity.PathTracing.Runtime
Unity.RenderPipeline.Universal.ShaderLibrary Unity.RenderPipelines.Core.Runtime
Unity.RenderPipelines.Core.Runtime.Shared Unity.RenderPipelines.GPUDriven.Runtime
Unity.RenderPipelines.Universal.2D.Runtime Unity.RenderPipelines.Universal.Runtime
Unity.Scripting Unity.SurfaceCache.Runtime Unity.TextMeshPro Unity.Timeline
Unity.UnifiedRayTracing.Runtime Unity.VisualEffectGraph.Runtime UnityEngine UnityEngine.UI
""".split()
MODULES = """
Accessibility AdaptivePerformance AI AndroidJNI Animation AssetBundle Audio Burst
ContentLoad Core Director Grid HierarchyCore ImageConversion IMGUI InputForUI InputLegacy
Input JSONSerialize ManagedKernel Marshalling Mathematics ParticleSystem Physics2D
PhysicsCore2D Physics Properties ScreenCapture Scripting SpriteShape Subsystems Terrain
TextCoreFontEngine TextCoreTextEngine TextRendering Tilemap U2DRuntime UICommon UIElements
UI UnityAnalyticsCommon UnityAnalytics UnityConsent UnityWebRequest VFX Video XR
""".split()


def required():
    yield from NATIVE
    yield from ("cinzel_OFL.txt", "rajdhani_OFL.txt")
    yield from (DATA + "Managed/" + name + ".dll" for name in MANAGED)
    yield from (DATA + f"Managed/UnityEngine.{name}Module.dll" for name in MODULES)
    yield from (DATA + name for name in (
        "app.info", "boot.config", "RuntimeInitializeOnLoads.json", "ScriptingAssemblies.json",
        "globalgamemanagers", "globalgamemanagers.assets", "globalgamemanagers.assets.resS",
        "resources.assets", "resources.assets.resS", "resources.resource",
        "Resources/unity default resources", "Resources/unity_builtin_extra",
    ))
    for i in (0, 1):
        yield DATA + f"level{i}"
        yield DATA + f"sharedassets{i}.assets"
        yield DATA + f"sharedassets{i}.assets.resS"
    mono = "MonoBleedingEdge/etc/mono/"
    yield from (mono + name for name in ("config", "browscap.ini", "mconfig/config.xml"))
    for release in ("2.0", "4.0", "4.5"):
        for name in ("Browsers/Compat.browser", "DefaultWsdlHelpGenerator.aspx",
                     "machine.config", "settings.map", "web.config"):
            yield mono + release + "/" + name


def digest(path):
    result = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            result.update(chunk)
    return result.hexdigest()


def inventory(player):
    files = {name: player / name for name in required()}
    for name, path in files.items():
        if not path.is_file() or path.resolve() != path or not path.stat().st_size:
            raise ValueError(f"Missing, linked or empty player file: {name}")
    for name in NATIVE:
        with files[name].open("rb") as stream:
            header = stream.read(64)
            stream.seek(int.from_bytes(header[60:64], "little"))
            if header[:2] != b"MZ" or stream.read(6) != b"PE\0\0\x64\x86":
                raise ValueError(f"Expected a Windows x64 binary: {name}")
    for name in ("cinzel_OFL.txt", "rajdhani_OFL.txt"):
        original = ASSETS / "Colossus/Resources/Type" / name
        if files[name].read_text("utf-8") != original.read_text("utf-8"):
            raise ValueError(f"Font notice differs from its original: {name}")
    # Include the notices for legacy TextMesh Pro resources, never the source assets.
    for name in ("Fonts/LiberationSans - OFL.txt", "Sprites/EmojiOne Attribution.txt",
                 "Examples & Extras/Fonts/Anton OFL.txt", "Examples & Extras/Fonts/Bangers - OFL.txt",
                 "Examples & Extras/Fonts/Oswald-Bold - OFL.txt", "Examples & Extras/Fonts/Roboto-Bold - AFL.txt",
                 "Examples & Extras/Fonts/Roboto-Bold - License.txt", "Examples & Extras/Fonts/Unity - OFL.txt"):
        notice = ASSETS / "TextMesh Pro" / name
        if notice.resolve() != notice or not notice.stat().st_size:
            raise ValueError(f"Invalid notice: {notice}")
        files["Notices/" + notice.name] = notice
    return files


def guide(files, assembly_hash):
    if files[DATA + "app.info"].read_text("utf-8").splitlines() != ["DefaultCompany", "CyberVeil"]:
        raise ValueError("The player identity differs from the documented save location.")
    managers = files[DATA + "globalgamemanagers"].read_bytes()
    nave = managers.find(b"Assets/Scenes/CyberVeil_HollowNave.unity")
    heart = managers.find(b"Assets/Scenes/CyberVeil_Heart.unity")
    if not 0 <= nave < heart or (files[DATA + "level0"].parent / "level2").exists():
        raise ValueError("Expected just the Hollow Nave and Heart scenes, in that order.")
    version = re.search(rb"6000\.7\.\d+f\d+", managers[:128])
    build = re.search(r"^build-guid=([0-9a-fA-F]{32})$", files[DATA + "boot.config"].read_text("utf-8"), re.M)
    if not version or not build:
        raise ValueError("Missing Unity 6000.7 version or Windows build ID.")
    return f"""CYBERVEIL    /    HOLLOW NAVE
Windows x64   |   Unity {version[0].decode()}   |   Mono   |   Private playtest
Build ID  {build[1]}
Gameplay assembly SHA-256  {assembly_hash}

Extract the entire CyberVeil folder, then launch CyberVeil.exe.
The city is going dark. Lead the first CyberKnight into Veymar.

AT HEADQUARTERS
Click the gold portal and confirm Deploy. You can also cycle facilities
with the arrow keys or D-pad and confirm with Enter or controller A.
Esc or B closes a panel. Open Order to quit.

IN THE FIELD                         KEYBOARD / MOUSE      XBOX-STYLE PAD
Move and look                        WASD and mouse        Left / right sticks
Sprint                               Shift                 Left trigger
Chain axe cuts                       Hold left mouse       X
Charge and release a heavy           Right mouse           Right trigger
Blink, then slash to riposte         Space                 A
Target lock                          F or middle mouse     Press right stick
Recover a memory or use a shrine     E                     Y
Phantom / Gravity when learned       Q / R                 LB / RB
Veil Surge when full                 X                     B
Map / pause                          Tab / Esc             View / Start
Cycle camera shake while paused      F2                    RB
Choose an upgrade                    A or D                LB or RB
Take / awaken a relic                Enter / X             A / Y
Return with fragments                Enter                 A
Explore further                      X                     X

Return with 3 fragments or risk them for 5 more in the Orchard or Red
Lung. The first deployment leads to the Orchard. Later expeditions can
also offer a Glass Crown hunt worth 6 more. Claim the shrine, then use
Phantom at the blue seal or Gravity at the Lung seal to start the fight.
Death costs unsecured fragments. Reconstruct for free at the left chamber.

Awakening a relic darkens one circuit and increases pressure. Look for a
matching evolution. Heavy hits break shields. Blink through a charge or
an erupting vent, then slash. Camera shake cycles Full / Reduced / Off.

SAVES
Before playing, back up your existing Heart folder with the game closed.
%USERPROFILE%\\AppData\\LocalLow\\DefaultCompany\\CyberVeil\\Heart\\expedition.json
An active older pilgrimage can resume at the portal. To start the guild
route instead, select Abandon expedition and confirm. This forfeits the
active run. Keep the backup if you intend to return to an older build.
When available, suspend from pause with S or Y. Resume at the portal.

For an isolated playtest, launch from the extracted folder with
CyberVeil.exe -cvGuildTest -cvGuildSlot YourUniqueName
Use a new name of 1 to 64 letters or digits. Repeat the same command
to resume. This temporary test slot is separate from normal progress.

CREDITS
Cinzel and Rajdhani font licenses accompany the player. See Notices
for additional font and sprite credits.
Blocky Rocks by DJMaesen / bumstrum, separated, resized and rematerialed
https://sketchfab.com/3d-models/blocky-rocks-cea1b61f14e34588b33196de72af8983
https://creativecommons.org/licenses/by/4.0/
Rock Wall 03 by Poly Haven, CC0    https://polyhaven.com/a/rock_wall_03
""".replace("\n", "\r\n").encode("utf-8")


def package(player, archive, unpack):
    player = player.resolve(strict=True)
    archive, unpack = archive.resolve(), unpack.resolve()
    if archive.suffix.lower() != ".zip" or archive.exists() or unpack.exists():
        raise ValueError("Specify a new .zip and a new extraction directory.")
    if player in archive.parents or player in unpack.parents or unpack in archive.parents or archive in unpack.parents:
        raise ValueError("Use separate destinations outside the player.")
    files = inventory(player)
    hashes = {ROOT + name: digest(source) for name, source in files.items()}
    readme = guide(files, hashes[ROOT + GAME])
    hashes[ROOT + "PLAY.txt"] = hashlib.sha256(readme).hexdigest()

    archive.parent.mkdir(parents=True, exist_ok=True)
    with ZipFile(archive, "x", compression=ZIP_DEFLATED, compresslevel=4) as output:
        for name, source in sorted(files.items()):
            output.write(source, ROOT + name)
        output.writestr(ROOT + "PLAY.txt", readme)
    checksum = digest(archive)
    with ZipFile(archive) as package_file:
        if sorted(package_file.namelist()) != sorted(hashes):
            raise ValueError("ZIP inventory mismatch.")
        unpack.mkdir(parents=True)
        package_file.extractall(unpack)  # Reads and checks each entry's CRC.
    actual = {file.relative_to(unpack).as_posix(): digest(file)
              for file in unpack.rglob("*") if file.is_file()}
    if actual != hashes or digest(archive) != checksum:
        raise ValueError("The extracted files or archive changed during verification.")
    print(f"Verified {len(hashes)} files, {archive.stat().st_size / 1048576:.1f} MiB in {archive}")
    print(f"SHA-256  {checksum}")
    print(unpack / ROOT / "CyberVeil.exe")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    for argument in ("--player", "--zip", "--unpack"):
        parser.add_argument(argument, type=Path, required=True)
    args = parser.parse_args()
    try:
        package(args.player, args.zip, args.unpack)
    except (OSError, ValueError, BadZipFile) as exc:
        parser.error(str(exc))
