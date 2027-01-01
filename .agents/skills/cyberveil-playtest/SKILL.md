---
name: cyberveil-playtest
description: Package or verify the CyberVeil Windows guild player, run automated campaign and save regression cases or reproduce a player probe failure.
---

# Exercise the two-scene build

Check README.md for local prerequisites and verify required scenes and imports. For fresh builds use CyberVeil.Colossus.Editor.ColossusBuild.GuildWindows in the matched idle Edit Mode session. The Heart-only Windows method recreates its scene. Check build success, output freshness and Console. Skip packaging for an identified unpacked target.

Run from the repository root with fresh destinations. Confirm the player directory in ColossusBuild.cs if changed.

```powershell
$run = "Build/QA-$([guid]::NewGuid())"
python Tools/Colossus/package_guild.py --player Build/Guild-Review --zip "$run/player.zip" --unpack "$run/unpacked"
if ($LASTEXITCODE) { throw 'Packaging failed' }
$exe = "$run/unpacked/CyberVeil/CyberVeil.exe"
python Tools/Colossus/check_campaign.py --exe $exe --out "$run/smoke" --jobs 1 --only travel opening chain
if ($LASTEXITCODE) { throw 'Inspect scenario logs' }
```

Choose cases with --help. For release review omit --only and its values and use a new --out directory. Include both wing orders, risk, checkpoints, succession, extinction and Vesper loss. Keep disposable slots across cold restarts.

Inspect summary.json, exits and first failing log. Trace markers in GuildProbe*.cs and rerun failures alone. Report build, case outcomes, evidence paths and gaps. Check visual quality, controller feel and pacing separately on fresh and returning profiles.
