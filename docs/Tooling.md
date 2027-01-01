# CyberVeil tool audit

Windows snapshot, 2027-01-01. Start with the task routes in [AGENTS.md](../AGENTS.md). Recheck a dependency when using it. Availability varies between the desktop, standalone Codex and restricted shells.

## What worked

| Surface | Evidence and responsibility |
| --- | --- |
| Unity CLI 1.4.0 and Pipeline 1.1.0 | Update check current. One ready main Editor matched this checkout and 6000.7.0f1. Live Console reported no compilation failure, 0 errors and 34 warnings. Use for Editor commands, tests, captures and builds. Ignore the older 6000.0.26f1 installation for this project. |
| Unity Asset Library 0.1.0-beta.1 | Resolved by `unity plugin --versions`. All eight doctor checks passed. Inspect licenses before importing. Plastic, CLI licensingClient, UGS, AI and Transform appeared as uninstalled catalog entries. |
| Blender 5.2.2 LTS | Local executable version passed. Use background Python for reproducible assets. The MCP server responded but could not reach the installed add-on on localhost port 9876. Start the add-on in the intended Blender scene only for interactive work and retry get_addon_status. |
| Unity MCP | Coplay package and configuration present. No live tool exposure and connection refused at 127.0.0.1 port 8080 outside the sandbox. Leave idle while Pipeline works. If needed, start the project's bridge and verify instance identity before control. |
| Git 2.56.0, LFS 3.8.0 and GitHub | Local versions, remote branch read and connector profile passed. Use Git for local history and transfers, GitHub for hosted reviews and issues. LFS object transfer was not exercised. |
| Figma, Google Drive, Context7 | Identity, profile and public library lookup passed respectively. Use for requested UX designs, supplied reference files and library documentation. Check the installed Unity version first. Keep proprietary snippets out of searches. |
| Sound and Meshy | History list and balance read succeeded. Generation, downloads, licensing and job completion remain untested. Prefer local assets. Never infer spending authority from available credits. |
| Node REPL | Arithmetic returned 2. Use for repeated data analysis. Prefer PowerShell or Python for reproducible project commands. |

## Quick checks

Run from the checkout in user PowerShell. The sandbox omitted the Unity app alias and blocked uv. Avoid reinstalling tools on that evidence. Use the approved user-shell path when needed.

```powershell
unity status --format json
# After matching project, role, version and ready state
unity command console status --project-path "$PWD" --format json
unity command --query 'test' --project-path "$PWD"
unity assetlibrary doctor --format json
& "$env:ProgramFiles/Blender Foundation/Blender 5.2/blender.exe" --version
```

Use the CLI guide's integration-advanced.md for targeting and diagnostics-maintenance.md for maintenance. Pass the explicit project path for Editor operations. In CLI 1.4.0 the plugin inventory command is `unity plugin --versions`. The older `unity plugin list` syntax failed.

## Inventory and overlap

The [inventory script](../Tools/Audit-Tooling.ps1) lists names and versions without executing discovered tools. To refresh the private inventory, run the following in user PowerShell. Keep the result local because it includes machine paths.

```powershell
New-Item -ItemType Directory -Force Build | Out-Null
./Tools/Audit-Tooling.ps1 | Set-Content Build/Tooling.local.json
```

The snapshot contains 28 plugin manifests across 12 configured entries and 16 remote install markers, 86 plugin skill files, 38 user Unity skills, seven system skill folders and four project skills. It also records 66 direct Unity dependencies including modules, 76 resolved packages and 874 PATH command entries including OS utilities, wrappers and aliases. Counts describe different inventories and overlap. The standalone Codex skills/list check returned 58 entries with all four project skills enabled and zero errors. Desktop tool exposure is broader. Cached files alone do not prove activation.

| Group | Selection rule |
| --- | --- |
| Unity Agent 0.1.12-beta and curated Unity 0.1.10-beta | Prefer the Agent index with 38 guides over the 33-guide copy. Its profiler and terrain guides complement the standalone skills. Use standalone light-scene and unity-assetlibrary for their gaps. Read one matching guide, skip duplicate copies. |
| Browser, Computer Use, Unified Computer Use | One UI fallback through the exposed computer-use interface. Avoid duplicate browser sessions. Codex App Tools handles desktop tasks. Plan and Superpowers are optional for complex planning, debugging or reviews. |
| Visualize 1.1.1 in two sources | Use one copy for interactive analysis. Use game captures for art decisions. Video Understanding handles supplied footage. Imagegen handles concept work. |
| Documents, PDF, Presentations, Spreadsheets, Template Creator and Default Templates | Use only for requested deliverables or analysis. Keep project decisions in versioned Markdown. Pages, Docs AI, Drive and Sites serve explicit collaboration or publishing tasks. |
| Plugin Management, system skills and Pets | Use for explicit environment maintenance or the matching host feature. Keep companion assets separate from the game. |
| Codex MCP and host services | User CLI listed blender, unityMCP, node_repl, codex_app and cua_repl. Desktop also exposes artifact sessions, document control, Space, automations and connected apps. Reserve host safety, account and scheduling tools for their designated tasks. Unprobed host services are inventory only. |

Use rg 15.2 for scoped searches, Python 3.15 with NumPy and SciPy for local tools, uv 0.13.15 for isolated dependencies, and .NET SDK 11.0.101 for auxiliary tooling. Unity owns game compilation. UnityPy was absent in default Python. Consult the audio recovery README before using it. Node 24.18, npm 11.16 and Codex CLI 0.177.4 support tooling. Use the GitHub connector when gh is unavailable. Neither gh nor ffmpeg resolved on PATH.

No global removals or configuration changes were needed. Separate Unity packages, Blender add-ons and host skills have different lifecycles. Recheck live commands after updates. A successful read establishes connectivity only. This audit did not run a build, playtest, render, import or paid job.
