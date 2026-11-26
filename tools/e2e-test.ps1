# Ende-zu-Ende-Test: Windows-Dienst (Trockenlauf, Konsolenmodus) gegen den Python-Referenzclient.
# Aendert weder die echte Firewall noch ProgramData.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$svc  = Join-Path $root 'Windows\Port2FA.Service\bin\Debug\Port2FAService.exe'
$py   = Join-Path $PSScriptRoot 'port2fa_client.py'
$data = Join-Path $env:TEMP ('p2fa_e2e_' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory $data | Out-Null
$port = 39390

# Einstellungen vorbereiten (Port) und Lease anlegen: ueber die Core-Bibliothek per PowerShell
Add-Type -Path (Join-Path $root 'Windows\Port2FA.Service\bin\Debug\Port2FA.Core.dll')
$store = New-Object Port2FA.Core.ConfigStore($data, $false)
$null = $store.MutateSettings([Func[Port2FA.Core.Port2FASettings,bool]]{ param($s) $s.ServicePort = $port; $s.PublicHost = '127.0.0.1'; return $true })
$new  = [Port2FA.Core.LeaseAdmin]::CreateLease($store, 'E2E-Python', '*')
$link = [Port2FA.Core.LeaseAdmin]::BuildLink($store.LoadSettings(), $new.Lease, $new.Secret)
Write-Host "Link: $link"

$p = Start-Process -FilePath $svc -ArgumentList "/console","/datadir","`"$data`"","/nofirewall" -PassThru -RedirectStandardOutput "$data\out.txt" -RedirectStandardError "$data\err.txt" -WindowStyle Hidden
Start-Sleep -Seconds 3
$state = Join-Path $data 'client.json'
$fail = 0
function Run($label, $expectCode, $linkArg) {
    $out = & python $py knock $linkArg --state $state 2>&1
    $code = $LASTEXITCODE
    Write-Host ("{0}: exit={1}  {2}" -f $label, $code, ($out -join ' '))
    if ($code -ne $expectCode) { $script:fail++; Write-Host "  -> ERWARTET exit=$expectCode" -ForegroundColor Red }
}
try {
    Run '1. erstes Klopfen (neuer Schluessel erwartet)' 0 $link
    Run '2. zweites Klopfen mit gespeichertem Schluessel (OK)' 0 $link
    # Gegenprobe: ohne --state mit dem alten Link muss der Server schweigen (altes Geheimnis ist nach Benutzung des neuen ungueltig)
    $out = & python $py knock $link 2>&1; $code = $LASTEXITCODE
    Write-Host ("3. alter Schluessel ohne State: exit={0}  {1}" -f $code, ($out -join ' '))
    if ($code -ne 1) { $fail++; Write-Host '  -> ERWARTET exit=1 (keine Antwort)' -ForegroundColor Red }
} finally {
    Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 500
}
Write-Host '--- Dienst-Ausgabe ---'
Get-Content "$data\out.txt" | Select-Object -Last 20
Get-Content "$data\err.txt" -ErrorAction SilentlyContinue | Select-Object -Last 5
Remove-Item $data -Recurse -Force -ErrorAction SilentlyContinue
if ($fail -eq 0) { Write-Host 'E2E: BESTANDEN' -ForegroundColor Green; exit 0 } else { Write-Host "E2E: $fail Fehler" -ForegroundColor Red; exit 1 }
