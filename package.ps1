# Builds the release (non-dev) plugin, installs it into the game, and zips it for a GitHub release.
[CmdletBinding()]
param(
    [string]$GameDirectory = 'C:\Program Files (x86)\Steam\steamapps\common\Gang Beasts'
)

$ErrorActionPreference = 'Stop'

$source = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'Plugin.cs') -Raw
if ($source -notmatch 'PluginVersion\s*=\s*"([^"]+)"') { throw 'PluginVersion not found in Plugin.cs.' }
$version = $Matches[1]

& (Join-Path $PSScriptRoot 'build.ps1') -GameDirectory $GameDirectory -Publish
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }

$dll = Join-Path $GameDirectory 'BepInEx\plugins\GangBeasts8P\GangBeasts8P.dll'
$dist = Join-Path $PSScriptRoot 'dist'
New-Item -ItemType Directory -Force -Path $dist | Out-Null
Copy-Item -LiteralPath $dll -Destination $dist -Force
$zip = Join-Path $dist "GangBeasts8P-$version.zip"
Remove-Item -LiteralPath $zip -ErrorAction SilentlyContinue
Compress-Archive -LiteralPath $dll, (Join-Path $PSScriptRoot 'README.md'), (Join-Path $PSScriptRoot 'LICENSE') -DestinationPath $zip
Write-Host "Packaged $zip"
