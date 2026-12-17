<#
Prepare the licensed MonsterPack3D data for an owner build. Run from a
PowerShell prompt before the Unity import. The original attack and death
curves are referenced by their project GUIDs through the existing animator
controllers. Mushroom idle is absent from its controller, so load separately.
Keep the Asset Store source files local.
#>
param([string]$Recovery = (Join-Path $HOME 'Downloads/CyberVeil_Recovered_Models'))
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
$destination = Join-Path $project 'Assets/Colossus/Resources/Bestiary'
$pack = 'Assets/Art/Characters/MonsterPack3D'
$plan = [ordered]@{}
$models = @{
    'Golem.fbx.meta'    = '19b3b4d78cdbad185d8e2d5f4aaeb57c8c903032432ed334fe2d8edd49eef101'
    'Golem.fbx'         = '000e15bc509908e5ba187f36c0e04c0f21ee1b64a2fb7de322f79b3e7d53d427'
    'Mushroom.fbx.meta' = '9df6d1334fcf2d635d0bb70a82adae8ee6950b6ffdabe36b58fcfe539a74b184'
    'Mushroom.fbx'      = 'e98cf22830c6db229a262753669a9d1f926f3825594ed892a8f787f5daabd3ae'
}
foreach ($name in ($models.Keys | Sort-Object Length -Descending)) {
    $path = Join-Path $Recovery "$pack/Meshes/$name"
    if ((Get-FileHash -LiteralPath $path).Hash -ne $models[$name]) {
        throw "Recovered source differs from the verified inventory: $path"
    }
    $plan[$name] = $path
}
foreach ($rig in 'Golem','Mushroom') {
    $plan["$rig.motion.controller"] = Join-Path $project "$pack/Animations/$rig/CT_${rig}_Sample.controller"
    $plan["$rig.colour.png"] = Join-Path $project "$pack/Textures/T_${rig}_C.png"
}
$plan['Golem.signal.png'] = Join-Path $project "$pack/Textures/T_Golem_E.png"
$plan['SA_Mushroom_Idle.anim'] = Join-Path $project "$pack/Animations/Mushroom/SA_Mushroom_Idle.anim"
foreach ($name in $plan.Keys) {
    $target = Join-Path $destination $name
    $sourceHash = (Get-FileHash -LiteralPath $plan[$name]).Hash
    if ((Test-Path -LiteralPath $target) -and (Get-FileHash -LiteralPath $target).Hash -ne $sourceHash) {
        throw "Refusing to overwrite an existing asset: $target"
    }
}
$ids = @('0ccd8b17174703a45bb29e258312e4eb', 'ddb95ed53876a924694d8ce9c41edcab')
Get-ChildItem (Join-Path $project 'Assets') -File -Recurse -Filter '*.meta' |
    Where-Object { $_.DirectoryName -ne $destination } |
    Select-String -Pattern ('^guid: (' + ($ids -join '|') + ')$') |
    ForEach-Object { throw "Model is already present at $($_.Path)" }
New-Item -ItemType Directory -Path $destination -Force | Out-Null
foreach ($name in $plan.Keys) {
    $target = Join-Path $destination $name
    if (!(Test-Path -LiteralPath $target)) {
        Copy-Item -LiteralPath $plan[$name] -Destination $target
    }
}
Get-ChildItem -LiteralPath $destination | Select-Object Name,Length
