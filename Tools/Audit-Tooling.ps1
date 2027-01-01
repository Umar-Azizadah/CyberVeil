# Local inventory only. Never execute discovered commands or export MCP arguments.
$root = Split-Path $PSScriptRoot
$homeDir = if ($env:CODEX_HOME) { $env:CODEX_HOME } else { "$HOME/.codex" }
$config = Get-Content -LiteralPath "$homeDir/config.toml"
$plugins = foreach ($version in Get-ChildItem "$homeDir/plugins/cache/*/*/*" -Directory -Force) {
    $manifest = Join-Path $version.FullName '.codex-plugin/plugin.json'
    if (!(Test-Path -LiteralPath $manifest)) { $manifest = Join-Path $version.FullName 'plugin.json' }
    if (!(Test-Path -LiteralPath $manifest)) { continue }
    $id = "$($version.Parent.Name)@$($version.Parent.Parent.Name)"
    $meta = Get-Content -LiteralPath $manifest -Raw | ConvertFrom-Json
    [ordered]@{
        plugin = $id
        label = $meta.interface.displayName
        version = $version.Name
        configured = $config -contains ('[plugins."' + $id + '"]')
        remoteMarker = Test-Path -LiteralPath "$($version.Parent.FullName)/.codex-remote-plugin-install.json"
        skills = @(Get-ChildItem "$($version.FullName)/skills/*/SKILL.md" -ErrorAction SilentlyContinue |
            ForEach-Object { $_.Directory.Name })
    }
}
function Get-SkillFolders($folder) {
    Get-ChildItem "$folder/*/SKILL.md" -Force -ErrorAction SilentlyContinue |
        ForEach-Object { $_.Directory.Name }
}
$commands = Get-Command -CommandType Application,ExternalScript |
    Group-Object { Split-Path $_.Source } | ForEach-Object {
        [ordered]@{ directory = $_.Name; commands = @($_.Group.Name | Sort-Object -Unique) }
    }
[ordered]@{
    plugins = @($plugins)
    configuredMcp = @($config | ForEach-Object { if ($_ -match '^\[mcp_servers\.([^\.\]]+)\]') { $Matches[1] } })
    projectSkills = @(Get-SkillFolders "$root/.agents/skills")
    userSkills = @(Get-SkillFolders "$HOME/.agents/skills")
    codexSkills = @(Get-SkillFolders "$homeDir/skills")
    systemSkills = @(Get-SkillFolders "$homeDir/skills/.system")
    unityGuides = @(Get-ChildItem "$homeDir/plugins/cache/*/unity/*/skills/using-unity/references/*" -Directory |
        ForEach-Object { $_.Name } | Sort-Object -Unique)
    directPackages = (Get-Content "$root/Packages/manifest.json" -Raw | ConvertFrom-Json).dependencies
    resolvedPackages = (Get-Content "$root/Packages/packages-lock.json" -Raw | ConvertFrom-Json).dependencies.psobject.Properties.Name
    pathGroups = @($commands)
} | ConvertTo-Json -Depth 6
