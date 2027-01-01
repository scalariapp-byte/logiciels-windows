# Lance Limpide sur un vrai bureau Windows et vérifie le comportement visible. Fait pour une machine de test.
param([string]$Exe, [string]$Images)
$ErrorActionPreference = 'Stop'
$Exe = (Resolve-Path $Exe).Path; New-Item -ItemType Directory -Force $Images | Out-Null; $Images = (Resolve-Path $Images).Path
Add-Type -AssemblyName System.Windows.Forms, System.Drawing, UIAutomationClient, UIAutomationTypes
Add-Type @'
using System; using System.Runtime.InteropServices;
public static class W {
  [StructLayout(LayoutKind.Sequential)] public struct R { public int L, T, Rt, B; }
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string t);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out R r);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern void mouse_event(uint f, int x, int y, uint d, IntPtr e);
  [DllImport("user32.dll")] public static extern void keybd_event(byte k, byte s, uint f, IntPtr e);
}
'@
$script:echecs = 0
trap { "ECHEC   ligne $($_.InvocationInfo.ScriptLineNumber) : $($_.Exception.Message)"; Photo '99-arret'; if (Test-Path "$env:LOCALAPPDATA\Limpide\erreurs.log") { Get-Content "$env:LOCALAPPDATA\Limpide\erreurs.log" }; exit 1 }
function Ok($v, $quoi) { if ($v) { "ok      $quoi" } else { "ECHEC   $quoi"; $script:echecs++ } }
function Barre { [W]::IsWindowVisible([W]::FindWindow('Shell_TrayWnd', [NullString]::Value)) }
function Visible($t) { $h = [W]::FindWindow([NullString]::Value, $t); $h -ne [IntPtr]::Zero -and [W]::IsWindowVisible($h) }
function Attendre([scriptblock]$c, $s = 15) { $f = (Get-Date).AddSeconds($s); while ((Get-Date) -lt $f) { if (& $c) { return $true }; Start-Sleep -Milliseconds 250 }; return $false }
function Photo($n) { $e = [Windows.Forms.Screen]::PrimaryScreen.Bounds; $b = New-Object Drawing.Bitmap $e.Width, $e.Height; $g = [Drawing.Graphics]::FromImage($b); $g.CopyFromScreen(0, 0, 0, 0, $b.Size); $b.Save("$Images\$n.png"); $g.Dispose(); $b.Dispose() }
function Touches([byte[]]$k) { foreach ($x in $k) { [W]::keybd_event($x, 0, 0, 0) }; [array]::Reverse($k); foreach ($x in $k) { [W]::keybd_event($x, 0, 2, 0) } }
function Bouton($fenetre, $nom) {
  $r = [Windows.Automation.AutomationElement]::RootElement.FindFirst('Children', (New-Object Windows.Automation.PropertyCondition ([Windows.Automation.AutomationElement]::NameProperty), $fenetre)); if (-not $r) { return $null }
  foreach ($x in $r.FindAll('Descendants', (New-Object Windows.Automation.PropertyCondition ([Windows.Automation.AutomationElement]::NameProperty), $nom))) { if ($x.Current.ControlType -eq [Windows.Automation.ControlType]::Button -or $x.Current.ControlType -eq [Windows.Automation.ControlType]::CheckBox) { return $x } } }
function Cliquer($fenetre, $nom) { $b = Bouton $fenetre $nom; if (-not $b) { throw "bouton introuvable : $nom" }; $b.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke() }
$cfg = "$env:LOCALAPPDATA\Limpide"; $inst = "$env:LOCALAPPDATA\Programs\Limpide\Limpide.exe"; $run = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'

"Écran : $([Windows.Forms.Screen]::PrimaryScreen.Bounds)   Windows $([Environment]::OSVersion.Version)"
Ok (Barre) 'au départ, la barre des tâches est là'
$avant = [Windows.Forms.Screen]::PrimaryScreen.WorkingArea
New-Item -ItemType Directory -Force $cfg | Out-Null; '{"BureauActif":true}' | Set-Content "$cfg\config.json" -Encoding ascii
$p = Start-Process $Exe '--portable --discret' -PassThru
Ok (Attendre { (Visible 'Limpide, Dock') -and (Visible 'Limpide, barre des menus') }) 'barre des menus et Dock affichés'
Ok (Attendre { -not (Barre) } 5) 'barre des tâches cachée'; Start-Sleep 3; Ok (-not (Barre)) 'et elle le reste'
Start-Sleep 5; Photo '1-bureau'
$c = Get-Content "$cfg\config.json" -Raw | ConvertFrom-Json
Ok ($c.Dock.Count -ge 3) "Dock de départ rempli : $($c.Dock -join ', ')"
$n = Start-Process notepad -PassThru; Attendre { $n.Refresh(); $n.MainWindowHandle -ne 0 } | Out-Null
[W]::ShowWindow($n.MainWindowHandle, 3) | Out-Null; Start-Sleep 2
$r = New-Object W+R; [W]::GetWindowRect($n.MainWindowHandle, [ref]$r) | Out-Null; $e = [Windows.Forms.Screen]::PrimaryScreen.Bounds
Ok ($r.T -ge 20 -and $r.B -le $e.Height - 60) "une fenêtre agrandie s'arrête entre la barre et le Dock (haut $($r.T), bas $($r.B) sur $($e.Height))"
[W]::SetCursorPos($e.Width / 2 - 30, $e.Height - 45) | Out-Null; Start-Sleep -Milliseconds 300; [W]::mouse_event(1, 2, 0, 0, 0); Start-Sleep 1; Photo '2-loupe'
[W]::SetCursorPos(200, 300) | Out-Null
Touches 0x12, 0x20; Ok (Attendre { Visible 'Recherche Limpide' } 4) 'Alt + Espace ouvre la recherche'
[Windows.Forms.SendKeys]::SendWait('pow'); Start-Sleep 2; Photo '3-recherche'
[Windows.Forms.SendKeys]::SendWait('{ESC}'); [Windows.Forms.SendKeys]::SendWait('12,5x8'); Start-Sleep 1; Photo '4-calcul'; [Windows.Forms.SendKeys]::SendWait('{ESC}'); [Windows.Forms.SendKeys]::SendWait('{ESC}')
Ok (Attendre { -not (Visible 'Recherche Limpide') } 3) 'Échap la referme'
Cliquer 'Limpide, barre des menus' 'Centre de contrôle'; Ok (Attendre { Visible 'Centre de contrôle' } 4) 'centre de contrôle'; Start-Sleep 1; Photo '5-centre'
Cliquer 'Limpide, barre des menus' 'Menu du PC'; Start-Sleep 1; Photo '6-menu'; [Windows.Forms.SendKeys]::SendWait('{ESC}')
$p2 = Start-Process $Exe '--portable' -PassThru; Ok ($p2.WaitForExit(8000)) 'une seule instance à la fois'
Ok (Attendre { Bouton 'Limpide' 'Nettoyage' } 8) 'le second lancement ouvre la fenêtre'
$i = 7; foreach ($x in 'Accueil', 'Bureau', 'Nettoyage', 'Démarrage', 'Windows', 'Revenir en arrière') { Cliquer 'Limpide' $x; Start-Sleep 3; Photo "$i-page"; $i++ }
Cliquer 'Limpide' 'Bureau'; Start-Sleep 1; (Bouton 'Limpide' 'Mode sombre').GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern).Toggle(); Start-Sleep 2; Photo '13-sombre'
(Bouton 'Limpide' 'Mode sombre').GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern).Toggle(); Cliquer 'Limpide' 'Fermer'
Cliquer 'Limpide, barre des menus' 'Icônes de la barre Windows'; Ok (Attendre { Barre } 3) 'la barre Windows revient un instant'; [W]::SetCursorPos(300, 300) | Out-Null; [W]::SetForegroundWindow($n.MainWindowHandle) | Out-Null; Ok (Attendre { -not (Barre) } 15) 'puis se recache'
Start-Sleep 2; $p.Refresh(); $cpu = $p.TotalProcessorTime.TotalSeconds; Start-Sleep 10; $p.Refresh()
"info    au repos : $([math]::Round(($p.TotalProcessorTime.TotalSeconds - $cpu) * 10, 1)) % d'un cœur, $([math]::Round($p.PrivateMemorySize64 / 1MB)) Mo"
# Plantage : on tue Limpide, le gardien doit rendre la barre
Stop-Process -Id $p.Id -Force; Ok (Attendre { Barre } 8) 'Limpide tué : la barre des tâches revient toute seule'
Start-Sleep 2; $ap = [Windows.Forms.Screen]::PrimaryScreen.WorkingArea; Ok ($ap.Equals($avant)) "zone de travail d'origine retrouvée ($ap)"; Photo '14-rendu'
# Installation puis désinstallation
Remove-Item "$cfg\*" -Recurse -Force; $p = Start-Process $Exe -PassThru
Ok (Attendre { Bouton 'Limpide' 'Activer le bureau' } 15) 'premier lancement : rien ne change sans accord'; Ok (Barre) 'la barre des tâches est encore là'; Photo '15-accueil'
Cliquer 'Limpide' 'Activer le bureau'
Ok (Attendre { (Test-Path $inst) -and (Visible 'Limpide, Dock') } 20) 'activé et installé pour ce compte'
Ok ((Get-Process Limpide | Where-Object Path -eq $inst).Count -ge 1) 'tourne depuis le dossier installé'; Ok ((Get-ItemProperty $run).Limpide -like '*--discret') "s'ouvre avec Windows"
Start-Process $inst '--desinstaller --oui' -Wait
Ok (Attendre { -not (Test-Path $inst) } 20) 'désinstallé : programme supprimé'; Ok (Barre) 'désinstallé : barre des tâches de retour'
Ok (-not (Get-ItemProperty $run).Limpide -and -not (Test-Path $cfg)) 'désinstallé : plus aucune trace'
if (Test-Path "$cfg\erreurs.log") { Get-Content "$cfg\erreurs.log" }
"Échecs : $script:echecs"; if ($script:echecs) { exit 1 }
