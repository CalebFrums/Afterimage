# Builds the VBM module, then the plugin that carries it. Result: Plugin\bin\Release\Afterimage\latest.zip
# -BM: folder of the BossMod plugin, -HK: Dalamud folder; both default to the newest ones XIVLauncher installed here.
param([string]$BM, [string]$HK)
$ErrorActionPreference = 'Stop'
function Newest($dir) { Get-ChildItem $dir -Directory | Where-Object { $_.Name -as [version] } | Sort-Object { [version]$_.Name } -Descending | Select-Object -First 1 -ExpandProperty FullName }
if (-not $BM) { $BM = Newest "$env:APPDATA\XIVLauncher\installedPlugins\BossMod" }
if (-not $HK) { $HK = Newest "$env:APPDATA\XIVLauncher\addon\Hooks" }
dotnet build "$PSScriptRoot\Brain\Module\AfterimageGuard.csproj" -c Release -nologo -v q "-p:BM=$BM" "-p:HK=$HK"
if ($LASTEXITCODE -ne 0) { exit 1 }
dotnet build "$PSScriptRoot\Plugin\Afterimage.csproj" -c Release -nologo -v q
if ($LASTEXITCODE -ne 0) { exit 1 }
Write-Host "[OK] $PSScriptRoot\Plugin\bin\Release\Afterimage\latest.zip"
