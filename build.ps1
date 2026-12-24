[CmdletBinding()]
param(
    [string]$GameDirectory = 'C:\Program Files (x86)\Steam\steamapps\common\Gang Beasts',
    # Leave out dev-only code.
    [switch]$Publish
)

$ErrorActionPreference = 'Stop'

$bepInEx = Join-Path $GameDirectory 'BepInEx'
$coreDirectory = Join-Path $bepInEx 'core'
$interopDirectory = Join-Path $bepInEx 'interop'
$pluginDirectory = Join-Path $bepInEx 'plugins\GangBeasts8P'

if (-not (Test-Path -LiteralPath (Join-Path $coreDirectory 'BepInEx.Unity.IL2CPP.dll') -PathType Leaf)) {
    throw "BepInEx 6 (IL2CPP) was not found at '$coreDirectory'."
}
if (-not (Test-Path -LiteralPath (Join-Path $interopDirectory 'Assembly-CSharp.dll') -PathType Leaf)) {
    throw "Interop assemblies were not found at '$interopDirectory'. Launch the game once with BepInEx installed to generate them."
}
if (Get-Process 'Gang Beasts' -ErrorAction SilentlyContinue) {
    throw 'Gang Beasts is running (the plugin DLL is locked). Close it and run this again.'
}

$arguments = @(
    'build',
    (Join-Path $PSScriptRoot 'GangBeasts8P.csproj'),
    '--configuration', 'Release', '--nologo', '--verbosity', 'quiet',
    "--property:BepInExCoreDir=$coreDirectory",
    "--property:InteropDir=$interopDirectory",
    "--property:GamePluginDir=$pluginDirectory"
)
if (-not $Publish) { $arguments += '--property:DevBuild=true' }

& dotnet @arguments
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Host "Plugin installed: $(Join-Path $pluginDirectory 'GangBeasts8P.dll')"
