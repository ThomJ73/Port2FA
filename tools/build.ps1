# Baut alle Windows-Projekte (Release via MSBuild), fuehrt die Tests aus, baut beide WiX-MSI-Installer
# und legt die Auslieferung unter dist\ ab.
#   .\tools\build.ps1
#   .\tools\build.ps1 -SkipTests
#   .\tools\build.ps1 -SkipMsi
param([switch]$SkipTests, [switch]$SkipMsi)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$win  = Join-Path $root 'Windows'
$dist = Join-Path $root 'dist'

$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$msbuild = $null
if (Test-Path $vswhere) {
    $msbuild = & $vswhere -latest -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
}
if (-not $msbuild) { throw 'MSBuild (Visual Studio) nicht gefunden.' }

Write-Host "== Bauen (Release, MSBuild) ==" -ForegroundColor Cyan
& $msbuild (Join-Path $win 'Port2FA.sln') /t:Rebuild /p:Configuration=Release /nologo /v:m /clp:ErrorsOnly
if ($LASTEXITCODE -ne 0) { throw 'Build fehlgeschlagen' }

if (-not $SkipTests) {
    Write-Host '== Tests ==' -ForegroundColor Cyan
    & (Join-Path $win 'Port2FA.Tests\bin\Release\Port2FA.Tests.exe')
    if ($LASTEXITCODE -ne 0) { throw 'Tests fehlgeschlagen' }
}

if (-not $SkipMsi) {
    Write-Host '== WiX MSI-Installer ==' -ForegroundColor Cyan
    dotnet build (Join-Path $win 'Setup\Port2FA.Setup.Server\Port2FA.Setup.Server.wixproj') -c Release -nologo -v q
    if ($LASTEXITCODE -ne 0) { throw 'WiX Server-MSI fehlgeschlagen' }
    dotnet build (Join-Path $win 'Setup\Port2FA.Setup.Client\Port2FA.Setup.Client.wixproj') -c Release -nologo -v q
    if ($LASTEXITCODE -ne 0) { throw 'WiX Client-MSI fehlgeschlagen' }
}

Write-Host '== Auslieferung ==' -ForegroundColor Cyan
if (Test-Path $dist) { Remove-Item $dist -Recurse -Force }
$srv = Join-Path $dist 'Server'; $cli = Join-Path $dist 'Client'
New-Item -ItemType Directory $srv, $cli | Out-Null
foreach ($f in 'Port2FAService.exe','Port2FAService.exe.config','Port2FA.Core.dll') {
    $p = Join-Path $win "Port2FA.Service\bin\Release\$f"; if (Test-Path $p) { Copy-Item $p $srv }
}
foreach ($f in 'Port2FAManager.exe','Port2FAManager.exe.config','Port2FA.Core.dll') {
    $p = Join-Path $win "Port2FA.Manager\bin\Release\$f"; if (Test-Path $p) { Copy-Item $p $srv -Force }
}
foreach ($f in 'Port2FATray.exe','Port2FATray.exe.config') {
    $p = Join-Path $win "Port2FA.ServerTray\bin\Release\$f"; if (Test-Path $p) { Copy-Item $p $srv -Force }
}
foreach ($f in 'Port2FAClient.exe','Port2FAClient.exe.config','Port2FA.Core.dll') {
    $p = Join-Path $win "Port2FA.Client\bin\Release\$f"; if (Test-Path $p) { Copy-Item $p $cli }
}
Copy-Item (Join-Path $root 'LICENSE.txt') $srv
Copy-Item (Join-Path $root 'LICENSE.txt') $cli
Copy-Item (Join-Path $root 'tools\port2fa_client.py') $cli
if (-not $SkipMsi) {
    $srvMsi = Get-ChildItem (Join-Path $win 'Setup\Port2FA.Setup.Server\bin') -Recurse -Filter 'Port2FAServer.msi' | Select-Object -First 1
    $cliMsi = Get-ChildItem (Join-Path $win 'Setup\Port2FA.Setup.Client\bin') -Recurse -Filter 'Port2FAClient.msi' | Select-Object -First 1
    if (-not $srvMsi -or -not $cliMsi) { throw 'Gebaute MSI-Dateien nicht gefunden.' }
    Copy-Item $srvMsi.FullName $dist
    Copy-Item $cliMsi.FullName $dist
}
Get-ChildItem $dist -Recurse -File | ForEach-Object { '{0,-60} {1,8:N0} KB' -f $_.FullName.Substring($dist.Length + 1), ($_.Length / 1KB) }
Write-Host "Fertig: $dist" -ForegroundColor Green
