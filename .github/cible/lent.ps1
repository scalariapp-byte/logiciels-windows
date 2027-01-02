param($Exe, $Mode)
try { Set-DisplayResolution -Width 1600 -Height 900 -Force; Start-Sleep 3 } catch { }
$cfg = "$env:LOCALAPPDATA\Limpide"; New-Item -ItemType Directory -Force $cfg | Out-Null; '{"BureauActif":true,"DockAutoPose":true}' | Set-Content "$cfg\config.json" -Encoding ascii
$env:LIMPIDE_ESSAI = '1'; $env:LIMPIDE_WIFI = '1'; $d = Split-Path (Resolve-Path $Exe); Copy-Item .github\cible\lent\bin\Release\net48\* $d -Force
& "$d\Limpide.Lent.exe" (Resolve-Path $Exe).Path $Mode; if (Test-Path "$cfg\erreurs.log") { Get-Content "$cfg\erreurs.log" -Encoding UTF8 | ForEach-Object { "suivi   $_" } }
