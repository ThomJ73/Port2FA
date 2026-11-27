# Fuehrt alle automatisierten Tests fuer Port2FA aus:
#   1. 93 Unit-/Integrationstests (Port2FA.Tests.exe)
#   2. WinForms-Designer-Check (STA-Instanziierung aller Forms & UserControls)
#   3. Ende-zu-Ende-Test (Port2FAService im Trockenlauf gegen Python-Client)
#   4. macOS-Swift-Protokollvektor-Check (mac_vector_check.py)
param([ValidateSet('Release','Debug')][string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$win  = Join-Path $root 'Windows'

Write-Host "== 1. Unit- & Integrationstests ($Configuration) ==" -ForegroundColor Cyan
$testExe = Join-Path $win "Port2FA.Tests\bin\$Configuration\Port2FA.Tests.exe"
if (-not (Test-Path $testExe)) { throw "Nicht gefunden: $testExe (zuerst tools\build.ps1 ausfuehren)" }
& $testExe
if ($LASTEXITCODE -ne 0) { throw 'Unit-Tests fehlgeschlagen' }

Write-Host '== 2. WinForms-Designer-Check (STA) ==' -ForegroundColor Cyan
$mgrDir = Join-Path $win "Port2FA.Manager\bin\$Configuration"
$trayDir = Join-Path $win "Port2FA.ServerTray\bin\$Configuration"
$cliDir = Join-Path $win "Port2FA.Client\bin\$Configuration"
powershell -NoProfile -STA -Command @"
`$ErrorActionPreference = 'Stop'
[void][Reflection.Assembly]::LoadFrom('$mgrDir\Port2FA.Core.dll')
[void][Reflection.Assembly]::LoadFrom('$mgrDir\Port2FAManager.exe')
foreach (`$t in 'Port2FA.Manager.MainForm','Port2FA.Manager.LeasesTab','Port2FA.Manager.SettingsTab','Port2FA.Manager.StatusTab','Port2FA.Manager.LeaseEditDialog','Port2FA.Manager.LinkDialog','Port2FA.Manager.DonateDialog') {
    `$o = New-Object `$t
    if (`$t -eq 'Port2FA.Manager.MainForm' -and `$o.Controls.Find('btnDonate', `$true).Count -ne 1) { throw 'btnDonate fehlt in MainForm' }
    `$o.Dispose()
}
[void][Reflection.Assembly]::LoadFrom('$trayDir\Port2FATray.exe')
`$tray = New-Object 'Port2FA.ServerTray.TrayForm'
`$tray.Dispose()
[void][Reflection.Assembly]::LoadFrom('$cliDir\Port2FAClient.exe')
foreach (`$t in 'Port2FA.Client.MainForm','Port2FA.Client.ImportDialog') {
    `$o = New-Object `$t
    `$o.Dispose()
}
Write-Host 'Alle 10 Forms/UserControls erfolgreich im Designer-Modus instanziiert.'
"@
if ($LASTEXITCODE -ne 0) { throw 'WinForms-Designer-Check fehlgeschlagen' }

Write-Host '== 3. Ende-zu-Ende-Test (Dienst Trockenlauf <-> Python) ==' -ForegroundColor Cyan
$svcDbg = Join-Path $win 'Port2FA.Service\bin\Debug\Port2FAService.exe'
if (-not (Test-Path $svcDbg)) {
    $vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
    $msbuild = & $vswhere -latest -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
    & $msbuild (Join-Path $win 'Port2FA.Service\Port2FA.Service.csproj') /t:Build /p:Configuration=Debug /nologo /v:m /clp:ErrorsOnly
}
powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'e2e-test.ps1')
if ($LASTEXITCODE -ne 0) { throw 'E2E-Test fehlgeschlagen' }

Write-Host '== 4. macOS-Swift-Vektor-Check ==' -ForegroundColor Cyan
python (Join-Path $PSScriptRoot 'mac_vector_check.py')
if ($LASTEXITCODE -ne 0) { throw 'macOS-Vektor-Check fehlgeschlagen' }

Write-Host 'ALLE TESTS BESTANDEN.' -ForegroundColor Green
