# Lance Limpide sur un vrai bureau Windows et vérifie le comportement visible. Fait pour une machine de test.
param([string]$Exe, [string]$Images, [string]$Apps = "$PSScriptRoot\..\bin")
$ErrorActionPreference = 'Stop'
$Exe = (Resolve-Path $Exe).Path; New-Item -ItemType Directory -Force $Images | Out-Null; $Images = (Resolve-Path $Images).Path
Add-Type -AssemblyName System.Windows.Forms, System.Drawing, UIAutomationClient, UIAutomationTypes
Add-Type @'
using System; using System.Runtime.InteropServices;
public static class W {
  [StructLayout(LayoutKind.Sequential)] public struct R { public int L, T, Rt, B; }
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string t);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out R r);
  [DllImport("user32.dll")] static extern bool SystemParametersInfo(uint a, uint p, ref R r, uint f);
  public static string Zone() { var r = new R(); SystemParametersInfo(0x30, 0, ref r, 0); return r.L + "," + r.T + "," + r.Rt + "," + r.B; }   // Screen.WorkingArea est mis en cache par .NET
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h, System.Text.StringBuilder s, int n);
  public static string Classe(IntPtr h) { var s = new System.Text.StringBuilder(200); GetClassName(h, s, 200); return s.ToString(); }
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string t);
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, uint m, IntPtr w, System.Text.StringBuilder l);
  public static string Texte(IntPtr h) { var s = new System.Text.StringBuilder(2000); SendMessage(FindWindowEx(h, IntPtr.Zero, "Edit", null), 0xD, (IntPtr)2000, s); return s.ToString(); }
  [DllImport("user32.dll")] public static extern void mouse_event(uint f, int x, int y, uint d, IntPtr e);
  [DllImport("user32.dll")] public static extern void keybd_event(byte k, byte s, uint f, IntPtr e);
}
'@
$script:echecs = 0
trap { "ECHEC   ligne $($_.InvocationInfo.ScriptLineNumber) : $($_.Exception.Message)"; Photo '99-arret'; if (Test-Path "$env:LOCALAPPDATA\Limpide\erreurs.log") { Get-Content "$env:LOCALAPPDATA\Limpide\erreurs.log" }; exit 1 }
function Ok($v, $quoi) { if ($v) { "ok      $quoi" } else { "ECHEC   $quoi"; $script:echecs++ } }
function Barre { [W]::IsWindowVisible([W]::FindWindow('Shell_TrayWnd', [NullString]::Value)) }
function Visible($t) { $h = [W]::FindWindow([NullString]::Value, $t); $h -ne [IntPtr]::Zero -and [W]::IsWindowVisible($h) }
function Fenetres { $r = [Windows.Automation.AutomationElement]::RootElement; foreach ($f in $r.FindAll([Windows.Automation.TreeScope]::Children, [Windows.Automation.Condition]::TrueCondition)) { $f.Current.Name; foreach ($g in $f.FindAll([Windows.Automation.TreeScope]::Children, (New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::Window)))) { $g.Current.Name } } }
function Attendre([scriptblock]$c, $s = 15) { $f = (Get-Date).AddSeconds($s); while ((Get-Date) -lt $f) { if (& $c) { return $true }; Start-Sleep -Milliseconds 250 }; return $false }
function Photo($n) { $e = [Windows.Forms.Screen]::PrimaryScreen.Bounds; $b = New-Object Drawing.Bitmap $e.Width, $e.Height; $g = [Drawing.Graphics]::FromImage($b); $g.CopyFromScreen(0, 0, 0, 0, $b.Size); $b.Save("$Images\$n.png"); $g.Dispose(); $b.Dispose() }
# Suite d'images d'une animation, réunies en une planche
function Filmer($n, $combien, [scriptblock]$lancer) {
  $e = [Windows.Forms.Screen]::PrimaryScreen.Bounds; $v = @(); $q = [Diagnostics.Stopwatch]::StartNew(); $ms = @(); & $lancer
  for ($i = 0; $i -lt $combien; $i++) { $b = New-Object Drawing.Bitmap $e.Width, $e.Height; $g = [Drawing.Graphics]::FromImage($b); $ms += $q.ElapsedMilliseconds; $g.CopyFromScreen(0, 0, 0, 0, $b.Size); $g.Dispose(); $v += $b; Start-Sleep -Milliseconds 25 }
  $p = New-Object Drawing.Bitmap 1600, (450 * [math]::Ceiling($combien / 2)); $g = [Drawing.Graphics]::FromImage($p); for ($i = 0; $i -lt $combien; $i++) { $g.DrawImage($v[$i], ($i % 2) * 800, [math]::Floor($i / 2) * 450, 800, 450); $v[$i].Dispose() }; $g.Dispose(); $p.Save("$Images\$n.png"); $p.Dispose(); "info    film $n, images à $($ms -join ', ') ms" }
function Montrer($n) { $b = [Drawing.Image]::FromFile("$Images\$n.png"); $p = New-Object Drawing.Bitmap $b, ([int]($b.Width * .75)), ([int]($b.Height * .75)); $s = New-Object IO.MemoryStream; $c = [Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object MimeType -eq 'image/jpeg'; $q = New-Object Drawing.Imaging.EncoderParameters 1; $q.Param[0] = New-Object Drawing.Imaging.EncoderParameter ([Drawing.Imaging.Encoder]::Quality), 55L; $p.Save($s, $c, $q); $b.Dispose(); $t = [Convert]::ToBase64String($s.ToArray()); for ($i = 0; $i -lt $t.Length; $i += 6000) { "PHOTO $n " + $t.Substring($i, [math]::Min(6000, $t.Length - $i)) } }
function Aller($x, $y) { $z = [Windows.Forms.Screen]::PrimaryScreen.Bounds; [W]::mouse_event(0x8001, [int]($x * 65535 / ($z.Width - 1)), [int]($y * 65535 / ($z.Height - 1)), 0, 0) }
function Touches([byte[]]$k) { foreach ($x in $k) { [W]::keybd_event($x, 0, 0, 0) }; [array]::Reverse($k); foreach ($x in $k) { [W]::keybd_event($x, 0, 2, 0) } }
function Bouton($fenetre, $nom) {
  $r = [Windows.Automation.AutomationElement]::RootElement.FindFirst('Children', (New-Object Windows.Automation.PropertyCondition ([Windows.Automation.AutomationElement]::NameProperty), $fenetre)); if (-not $r) { $h = [W]::FindWindow([NullString]::Value, $fenetre); if ($h -eq [IntPtr]::Zero) { return $null }; $r = [Windows.Automation.AutomationElement]::FromHandle($h) }      # les petites fenêtres sont rangées sous la grande
  foreach ($x in $r.FindAll('Descendants', (New-Object Windows.Automation.PropertyCondition ([Windows.Automation.AutomationElement]::NameProperty), $nom))) { if ($x.Current.ControlType -eq [Windows.Automation.ControlType]::Button -or $x.Current.ControlType -eq [Windows.Automation.ControlType]::CheckBox) { return $x } } }
function Cliquer($fenetre, $nom) { $f = (Get-Date).AddSeconds(6); do { $b = Bouton $fenetre $nom; if (-not $b) { Start-Sleep -Milliseconds 300 } } while (-not $b -and (Get-Date) -lt $f); if (-not $b) { throw "bouton introuvable : $nom" }; $b.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke() }
$cfg = "$env:LOCALAPPDATA\Limpide"; $inst = "$env:LOCALAPPDATA\Programs\Limpide\Limpide.exe"; $run = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'

try { Set-DisplayResolution -Width 1600 -Height 900 -Force; Start-Sleep 3 } catch { "info    résolution inchangée" }
(New-Object -ComObject Shell.Application).MinimizeAll(); Start-Sleep 1
"Écran : $([Windows.Forms.Screen]::PrimaryScreen.Bounds)   Windows $([Environment]::OSVersion.Version)"
Ok (Barre) 'au départ, la barre des tâches est là'
$avant = [W]::Zone()
New-Item -ItemType Directory -Force $cfg | Out-Null; '{"BureauActif":true}' | Set-Content "$cfg\config.json" -Encoding ascii
$env:LIMPIDE_ESSAI = '1'; $p = Start-Process $Exe '--portable --discret' -PassThru
Ok (Attendre { (Visible 'Limpide, Dock') -and (Visible 'Limpide, barre des menus') }) 'barre des menus et Dock affichés'
Ok (Attendre { -not (Barre) } 5) 'barre des tâches cachée'; Start-Sleep 3; Ok (-not (Barre)) 'et elle le reste'
Start-Sleep 5; Photo '1-bureau'
$c = Get-Content "$cfg\config.json" -Raw | ConvertFrom-Json
Ok ($c.Dock.Count -ge 3) "Dock de départ rempli : $($c.Dock -join ', ')"
function Peser($quoi) { Start-Sleep 5; $p.Refresh(); $g = Get-Process Limpide | Where-Object Id -ne $p.Id; $m = [math]::Round($p.PrivateMemorySize64 / 1MB); "info    mémoire, $quoi : $m Mo réservés, $([math]::Round($p.WorkingSet64 / 1MB)) Mo en RAM ; gardien $([math]::Round(($g | Measure-Object PrivateMemorySize64 -Sum).Sum / 1MB)) Mo" }
Peser 'bureau seul'
# ---- System32 dans l'explorateur de Windows, puis dans le nôtre, sans rien avoir ouvert avant ----
function Poids($q) { [math]::Round((Get-Process $q -ErrorAction SilentlyContinue | Measure-Object PrivateMemorySize64 -Sum).Sum / 1MB, 1) }
$sys = "$env:WINDIR\System32"; $w0 = Poids explorer; Start-Process explorer "`"$sys`""; Start-Sleep 9; $w1 = Poids explorer; (New-Object -ComObject Shell.Application).Windows() | Where-Object { $_.LocationURL -like '*System32*' } | ForEach-Object { $_.Quit() }; Start-Sleep 2
# La machine d'essai ouvre parfois ses propres boîtes de dialogue, qui prendraient les touches
function Devant($t) { foreach ($x in 'System Properties', 'Performance Options', 'Virtual Memory') { $h = [W]::FindWindow([NullString]::Value, $x); if ($h -ne [IntPtr]::Zero) { [W]::PostMessage($h, 0x10, 0, 0) | Out-Null; Start-Sleep 1 } }; $h = [W]::FindWindow([NullString]::Value, $t); [W]::SetForegroundWindow($h) | Out-Null; Start-Sleep -Milliseconds 400; if ([W]::GetForegroundWindow() -ne $h) { "info    $t n'est pas devant : $([W]::Classe([W]::GetForegroundWindow()))" } }
function Vers($d) { Touches 0x11, 0x4C; Start-Sleep -Milliseconds 400; [Windows.Forms.Clipboard]::SetText($d); Touches 0x11, 0x56; Start-Sleep -Milliseconds 300; Touches 0x0D }
function Limpides { [math]::Round((Get-Process -Id $p.Id).PrivateMemorySize64 / 1MB, 1) }
$l0 = Limpides; Touches 0x5B, 0x45; if (Attendre { Visible "$env:USERNAME – Fichiers" } 8) { Devant "$env:USERNAME – Fichiers"; Vers $sys; $la = Attendre { Visible 'System32 – Fichiers' } 6; Start-Sleep 7; $l1 = Limpides; Touches 0x11, 0x57; Start-Sleep 7 } else { $la = $false }; Ok $la 'Fichiers ouvert en premier, à froid'
"info    System32 ouvert à froid : Explorateur de Windows $w0 > $w1 Mo (+$([math]::Round($w1 - $w0, 1))) ; Fichiers $l0 > $l1 Mo (+$([math]::Round($l1 - $l0, 1))), refermé $(Limpides) Mo"
$n = Start-Process notepad -PassThru; Attendre { $n.Refresh(); $n.MainWindowHandle -ne 0 } | Out-Null
[W]::ShowWindow($n.MainWindowHandle, 3) | Out-Null; Start-Sleep 2
$r = New-Object W+R; [W]::GetWindowRect($n.MainWindowHandle, [ref]$r) | Out-Null; $e = [Windows.Forms.Screen]::PrimaryScreen.Bounds
Ok ($r.T -ge 20 -and $r.B -le $e.Height - 60) "une fenêtre agrandie s'arrête entre la barre et le Dock (haut $($r.T), bas $($r.B) sur $($e.Height))"
# Fenêtre aspirée par le Dock, puis rappelée par sa touche
$note = $n.MainWindowHandle; [W]::ShowWindow($note, 9) | Out-Null; Start-Sleep 4
foreach ($k in 1, 2) {
  Filmer "20-aspire-$k" 8 { [W]::ShowWindow($note, 6) | Out-Null }; Start-Sleep 1
  if ((Get-Content "$cfg\aspiration.txt" -Raw) -match '(?s).*cible (\d+),(\d+),(\d+),(\d+)') { $x = ([int]$Matches[1] + [int]$Matches[3]) / 2; [W]::SetCursorPos($x, $e.Height - 40) | Out-Null; Start-Sleep 1; Filmer "21-sortie-$k" 8 { [W]::mouse_event(2, 0, 0, 0, 0); Start-Sleep -Milliseconds 40; [W]::mouse_event(4, 0, 0, 0, 0) } }
  Start-Sleep 1; Ok (-not [W]::IsIconic($n.MainWindowHandle)) 'la touche du Dock rappelle la fenêtre'; [W]::SetCursorPos(200, 300) | Out-Null; Start-Sleep 4
}
Get-Content "$cfg\aspiration.txt" -Encoding utf8 | ForEach-Object { "info    aspiration : $_" }; if (Test-Path "$cfg\erreurs.log") { Get-Content "$cfg\erreurs.log" }
[W]::ShowWindow($n.MainWindowHandle, 3) | Out-Null; Start-Sleep 1
[W]::SetCursorPos($e.Width / 2 - 30, $e.Height - 45) | Out-Null; Start-Sleep -Milliseconds 300; [W]::mouse_event(1, 2, 0, 0, 0); Start-Sleep 1; Photo '2-loupe'
[W]::SetCursorPos(200, 300) | Out-Null
Touches 0x12, 0x20; Ok (Attendre { Visible 'Recherche Limpide' } 4) 'Alt + Espace ouvre la recherche'
[Windows.Forms.SendKeys]::SendWait('pow'); Start-Sleep 2; Photo '3-recherche'
[Windows.Forms.SendKeys]::SendWait('{ESC}'); [Windows.Forms.SendKeys]::SendWait('12,5x8'); Start-Sleep 1; Photo '4-calcul'; [Windows.Forms.SendKeys]::SendWait('{ESC}'); [Windows.Forms.SendKeys]::SendWait('{ESC}')
Ok (Attendre { -not (Visible 'Recherche Limpide') } 3) 'Échap la referme'
Cliquer 'Limpide, barre des menus' 'Centre de contrôle'; Ok (Attendre { Visible 'Centre de contrôle' } 4) 'centre de contrôle'; Start-Sleep 1; Photo '5-centre'
[W]::SetCursorPos(900, 600) | Out-Null; Cliquer 'Limpide, barre des menus' 'Menu du PC'; Start-Sleep 1; Photo '6-menu'; [Windows.Forms.SendKeys]::SendWait('{DOWN}{DOWN}{DOWN}{DOWN}{ENTER}'); Ok (Attendre { Visible 'Toutes les applications' } 4) 'grille des applications'; Start-Sleep 3; Photo '12-applis'; Peser 'grille ouverte'; [Windows.Forms.SendKeys]::SendWait('{ESC}'); Ok (Attendre { -not (Visible 'Toutes les applications') } 4) 'la grille se ferme'; Peser 'grille refermée'
$nb = @(Get-Process notepad -ErrorAction SilentlyContinue).Count; Cliquer 'Limpide, barre des menus' 'Menu du PC'; Start-Sleep 1; [Windows.Forms.SendKeys]::SendWait('{DOWN}{DOWN}{DOWN}{DOWN}{ENTER}'); Attendre { Visible 'Toutes les applications' } 4 | Out-Null; Start-Sleep 1
Cliquer 'Toutes les applications' 'Notepad'; Ok (Attendre { @(Get-Process notepad -ErrorAction SilentlyContinue).Count -gt $nb } 10) "la grille lance l'appli après avoir enfoncé sa touche"; Ok (-not (Visible 'Toutes les applications')) 'et se ferme'; Get-Process notepad | Where-Object Id -ne $n.Id | Stop-Process; Start-Sleep 1
# ---- Gestes ----
[W]::ShowWindow($n.MainWindowHandle, 9) | Out-Null; [W]::SetForegroundWindow($n.MainWindowHandle) | Out-Null; Start-Sleep 1
Touches 0x45; Start-Sleep -Milliseconds 80; Touches 0x45; Start-Sleep 1; Ok ([W]::Texte($note) -eq 'ee') "frappe normale intacte : « $([W]::Texte($note)) »"
[W]::keybd_event(0x45, 0, 0, 0); Start-Sleep -Milliseconds 500; 1..6 | ForEach-Object { [W]::keybd_event(0x45, 0, 0, 0); Start-Sleep -Milliseconds 40 }
Ok (Attendre { Visible 'Accents' } 4) 'accents : proposés en gardant E enfoncé'; [W]::keybd_event(0x45, 0, 2, 0); Start-Sleep -Milliseconds 500; Photo '22-accents'
Touches 0x32; Start-Sleep 1; Ok ([W]::Texte($note) -eq "ee$([char]0xE8)") "accents : è remplace la lettre : « $([W]::Texte($note)) »"; Ok (-not (Visible 'Accents')) 'accents : refermés'
# Alt + glisser
[W]::GetWindowRect($note, [ref]$r) | Out-Null; $x0 = $r.L; $y0 = $r.T; Aller ($r.L + 300) ($r.T + 200); Start-Sleep -Milliseconds 200; [W]::keybd_event(0x12, 0, 0, 0); [W]::mouse_event(2, 0, 0, 0, 0); 1..8 | ForEach-Object { Aller ($x0 + 300 + 20 * $_) ($y0 + 200 + 10 * $_); Start-Sleep -Milliseconds 30 }; [W]::mouse_event(4, 0, 0, 0, 0); [W]::keybd_event(0x12, 0, 2, 0); Start-Sleep 1
[W]::GetWindowRect($note, [ref]$r) | Out-Null; Ok ([math]::Abs($r.L - $x0 - 160) -lt 4 -and [math]::Abs($r.T - $y0 - 80) -lt 4) "Alt + glisser déplace la fenêtre ($($r.L - $x0), $($r.T - $y0))"
# Toujours devant
[W]::SetForegroundWindow($note) | Out-Null; Start-Sleep 1; $nomT = ((Get-Content "$cfg\aspiration.txt" -Encoding utf8 | Select-String 'toujours devant : (.+)').Matches[0].Groups[1].Value); $k3 = [byte[]](@(0x5B) + $(if ($nomT -match 'Ctrl') { 0x11 }) + $(if ($nomT -match 'Alt') { 0x12 }) + 0x54); Touches $k3.Clone(); Ok (Attendre { ([W]::GetWindowLong($note, -20) -band 8) -ne 0 } 3) "$nomT : toujours devant"; Start-Sleep 1; Photo '23-devant'; Touches $k3.Clone(); Ok (Attendre { ([W]::GetWindowLong($note, -20) -band 8) -eq 0 } 3) 'et de nouveau normale'
# Fenêtres d'une même appli
$n2 = Start-Process notepad -PassThru; Attendre { $n2.Refresh(); $n2.MainWindowHandle -ne 0 } | Out-Null; Start-Sleep 2; $a1 = [W]::GetForegroundWindow(); Touches 0x12, 0xC0; Start-Sleep 1; $a2 = [W]::GetForegroundWindow(); Ok ($a1 -ne $a2 -and $a2 -in $note, $n2.MainWindowHandle) "Alt + ² passe à l'autre fenêtre de l'appli"
# Miniatures
[W]::ShowWindow($note, 6) | Out-Null; [W]::ShowWindow($n2.MainWindowHandle, 6) | Out-Null; Start-Sleep 3; Photo '24-miniatures'; Stop-Process -Id $n2.Id; [W]::ShowWindow($note, 9) | Out-Null; Start-Sleep 2
# Coins
Aller ($e.Width - 1) ($e.Height - 1); Ok (Attendre { [W]::Classe([W]::GetForegroundWindow()) -in 'WorkerW', 'Progman' } 4) "coin bas droit : le bureau ($([W]::Classe([W]::GetForegroundWindow())))"; Aller 500 400; Start-Sleep 1
Aller 0 ($e.Height - 1); Start-Sleep 2; "info    coin bas gauche : $([W]::Classe([W]::GetForegroundWindow()))"; Photo '25-coin'; Aller 500 400; [Windows.Forms.SendKeys]::SendWait('{ESC}'); Start-Sleep 1
# Aperçu
$d = "$env:TEMP\apercu-limpide"; New-Item -ItemType Directory -Force $d | Out-Null; Copy-Item "$Images\1-bureau.png" "$d\1 photo.png"; 'Bonjour, ceci est un essai.' | Set-Content "$d\2 note.txt"; New-Item -ItemType Directory -Force "$d\0 dossier" | Out-Null; Copy-Item (Get-ChildItem "$env:WINDIR\Media\*.wav" | Select-Object -First 1).FullName "$d\4 son.wav"
$o = @('<</Type/Catalog/Pages 2 0 R>>', '<</Type/Pages/Kids[3 0 R 3 0 R]/Count 2>>', '<</Type/Page/Parent 2 0 R/MediaBox[0 0 595 842]/Resources<</Font<</F 4 0 R>>>>/Contents 5 0 R>>', '<</Type/Font/Subtype/Type1/BaseFont/Helvetica>>', "<</Length 47>>stream`nBT /F 40 Tf 60 700 Td (Essai du PDF Limpide) Tj ET`nendstream"); $t = "%PDF-1.4`n"; $pos = @(); $i = 1; foreach ($x in $o) { $pos += $t.Length; $t += "$i 0 obj$x`nendobj`n"; $i++ }; $xr = $t.Length; $t += "xref`n0 6`n0000000000 65535 f `n"; foreach ($x in $pos) { $t += $x.ToString('0000000000') + " 00000 n `n" }; $t += "trailer<</Size 6/Root 1 0 R>>`nstartxref`n$xr`n%%EOF"; [IO.File]::WriteAllText("$d\3 papier.pdf", $t, [Text.Encoding]::ASCII)
Start-Process explorer "`"$d`""; Ok (Attendre { [W]::Classe([W]::GetForegroundWindow()) -eq 'CabinetWClass' } 15) "Explorateur ouvert"; Start-Sleep 4; [Windows.Forms.SendKeys]::SendWait('1'); Start-Sleep 2
Touches 0x20; Ok (Attendre { Visible 'Aperçu' } 5) 'Espace montre la photo'; Start-Sleep 1; Photo '26-photo'
Touches 0x28; Start-Sleep 2; Photo '27-texte'; Touches 0x28; Start-Sleep 3; Photo '28-pdf'; Touches 0x28; Start-Sleep 3; Photo '30-son'; Ok (Visible 'Aperçu') 'les flèches changent de fichier'; Ok ([W]::Classe([W]::GetForegroundWindow()) -eq 'CabinetWClass') "l'Explorateur garde la main"
Touches 0x20; Ok (Attendre { -not (Visible 'Aperçu') } 3) 'Espace referme'; (New-Object -ComObject Shell.Application).Windows() | Where-Object { $_.LocationURL -like '*apercu-limpide*' } | ForEach-Object { $_.Quit() }; Start-Sleep 1
# ---- Explorateur de fichiers : d'abord celui de Windows, puis le nôtre, sur le même dossier ----
Touches 0x5B, 0x45; Ok (Attendre { Visible "$env:USERNAME – Fichiers" } 6) 'Win + E ouvre Fichiers'; Start-Sleep 2; Photo '40-fichiers'
Devant "$env:USERNAME – Fichiers"; Vers $sys; Ok (Attendre { Visible 'System32 – Fichiers' } 5) 'un chemin tapé y mène'; Start-Sleep 2; Photo '41-system32'
Devant 'System32 – Fichiers'; Vers $d; if (-not (Attendre { Visible 'apercu-limpide – Fichiers' } 6)) { Photo '42-essai'; throw 'dossier d essai non ouvert' }; Ok $true "dossier d'essai"; Start-Sleep 2; Touches 0x23; Start-Sleep 1; Touches 0x24; Touches 0x28; Start-Sleep 1; Photo '42-essai'
Touches 0x20; Ok (Attendre { Visible 'Aperçu' } 5) 'Fichiers : Espace montre'; Start-Sleep 1; Photo '43-apercu'; Touches 0x28; Start-Sleep 1; Ok (Visible 'Aperçu') 'Fichiers : les flèches suivent'; Touches 0x20; Ok (Attendre { -not (Visible 'Aperçu') } 3) 'Fichiers : Espace referme'
Touches 0x11, 0x43; Start-Sleep 1; Touches 0x11, 0x56; Ok (Attendre { (Get-ChildItem "$d\2 note*").Count -eq 2 } 8) "Fichiers : copier, coller ($((Get-ChildItem $d).Name -join ', '))"; Start-Sleep 2
Touches 0x71; Start-Sleep 1; Photo '44-renommer'; [Windows.Forms.SendKeys]::SendWait('renommee{ENTER}'); Ok (Attendre { Test-Path "$d\renommee.txt" } 8) "Fichiers : renommer garde l'extension"; Start-Sleep 2
Touches 0x2E; Ok (Attendre { -not (Test-Path "$d\renommee.txt") } 8) 'Fichiers : Suppr met à la corbeille'; Start-Sleep 1; Photo '45-apres'; 'dehors' | Set-Content "$d\9 arrive.txt"; Start-Sleep 2; Ok ($null -ne [Windows.Automation.AutomationElement]::RootElement.FindFirst('Children', (New-Object Windows.Automation.PropertyCondition ([Windows.Automation.AutomationElement]::NameProperty), 'apercu-limpide – Fichiers')).FindFirst('Descendants', (New-Object Windows.Automation.PropertyCondition ([Windows.Automation.AutomationElement]::NameProperty), '9 arrive.txt'))) 'Fichiers : un nouveau fichier apparaît tout seul'
Touches 0x11, 0x57; Ok (Attendre { -not (Visible 'apercu-limpide – Fichiers') } 4) 'Fichiers : fermé'; Start-Sleep 6; "info    Fichiers refermé : $([math]::Round((Get-Process -Id $p.Id).PrivateMemorySize64 / 1MB, 1)) Mo"
# ---- Navigateur : vraies pages, pub coupée, onglet endormi puis rangé ----
function Pages { $q = @{}; Get-CimInstance Win32_Process -Filter "Name='msedgewebview2.exe'" | Where-Object { $_.CommandLine -like '*Limpide*Navigateur*' } | ForEach-Object { $q[[int]$_.ProcessId] = $_.CommandLine }; $q }
function PoidsWeb { $i = (Pages).Keys; if ($i) { [math]::Round((Get-Process -Id @($i) -ErrorAction SilentlyContinue | Measure-Object PrivateMemorySize64 -Sum).Sum / 1MB) } else { 0 } }
function Rendus { @((Pages).Values | Where-Object { $_ -like '*--type=renderer*' }).Count }
'<title>attente</title><h1>Essai</h1><script src="https://www.googletagmanager.com/gtag/js?id=G-X" onerror="document.title=''pub coupee''" onload="document.title=''pub chargee''"></script>' | Set-Content "$d\pub.html"
$n0 = Limpides; Touches 0x12, 0x20; Start-Sleep 2; [Windows.Forms.SendKeys]::SendWait('navigateur'); Start-Sleep 2; Touches 0x0D; Ok (Attendre { Visible 'Navigateur' } 8) 'navigateur ouvert'; Start-Sleep 2; Ok ((Pages).Count -eq 0) 'page d''accueil : le moteur ne tourne pas'; Photo '50-accueil'; Montrer '50-accueil'
Devant 'Navigateur'; Vers 'https://example.com/'; Ok (Attendre { Visible 'Example Domain – Navigateur' } 30) 'une vraie page s''affiche'; Start-Sleep 6; Photo '51-page'; Montrer '51-page'; "info    une page simple : moteur $(PoidsWeb) Mo, Limpide $n0 > $(Limpides) Mo"
Touches 0x11, 0x54; Start-Sleep 1; Vers ('file:///' + "$d\pub.html".Replace('\', '/')); Ok (Attendre { Visible 'pub coupee – Navigateur' } 15) 'le pistage est coupé'; Photo '52-pub'; Montrer '52-pub'; $pages = Rendus; $m0 = PoidsWeb
Ok (Attendre { (Rendus) -lt $pages } 60) "onglet oublié rangé : $pages > $(Rendus) pages en mémoire, moteur $m0 > $(PoidsWeb) Mo"; Touches 0x11, 0x31; Ok (Attendre { Visible 'Example Domain – Navigateur' } 20) 'et il revient quand on le rappelle'
'<title>question</title><div><p>Nous utilisons des cookies.</p><button onclick="document.title=''accepte''">Tout accepter</button><button onclick="document.title=''refuse''">Tout refuser</button></div>' | Set-Content "$d\cookies.html"; $srv = Start-Process python "-m http.server 8765 --bind 127.0.0.1 --directory `"$d`"" -PassThru -WindowStyle Hidden -RedirectStandardError "$d\..\serveur.log"; Start-Sleep 3
Touches 0x11, 0x54; Start-Sleep 1; Vers 'http://127.0.0.1:8765/cookies.html'; Ok (Attendre { Visible 'refuse – Navigateur' } 15) 'les cookies sont refusés tout seuls'; Photo '55-cookies'; Montrer '55-cookies'; '<title>un</title><script>setTimeout(()=>{history.pushState(0,"","/deux.html?v=2");document.title="Page deux"},1500)</script>' | Set-Content "$d\un.html"
Vers 'http://127.0.0.1:8765/un.html'; Ok (Attendre { Visible 'Page deux – Navigateur' } 10) 'page qui change sans recharger'; Start-Sleep 3; Vers 'http://127.0.0.1:8765/absente'; Start-Sleep 3; Vers 'recette crepes'; Start-Sleep 8; Photo '57-recherche'; Montrer '57-recherche'
foreach ($m in @(@('google', 'https://www.google.com/search?q=recette+crepes&hl=fr&udm=14'), @('bing', 'https://www.bing.com/search?q=recette+crepes&setlang=fr'), @('qwant', 'https://www.qwant.com/?q=recette+crepes'))) { Vers $m[1]; Start-Sleep 8; Photo "57-$($m[0])"; Montrer "57-$($m[0])" }
$car = (Attendre { (Get-Content "$cfg\Navigateur\carnet.json" -Raw -ErrorAction SilentlyContinue) -match 'recette crepes' } 15); $txt = Get-Content "$cfg\Navigateur\carnet.json" -Raw; Ok $car 'une recherche est retenue'; Ok ($txt -match 'deux.html' -and $txt -match 'Page deux') 'une page changée sans recharger aussi'; Ok ($txt -match 'absente') 'un site qui répond par une erreur aussi'
Touches 0x11, 0x48; Ok (Attendre { Visible 'Historique – Navigateur' } 5) 'historique'; Start-Sleep 1; Photo '58-historique'; Montrer '58-historique'; Touches 0x11, 0x57; Start-Sleep 1
# ---- Mots de passe, groupes, grille, NordPass, profils ----
'<form onsubmit="event.preventDefault();document.title=''parti''"><input name=user autofocus><input type=password oninput="document.title=''mot '' + this.value"><button>Entrer</button></form><script>document.title = "connexion " + location.search</script>' | Set-Content "$d\connexion.html"
Vers 'http://127.0.0.1:8765/connexion.html?utm_source=x&a=1&gclid=2'; Ok (Attendre { Visible 'connexion ?a=1 – Navigateur' } 10) 'adresse nettoyée de ses marques'; Start-Sleep 1; [Windows.Forms.SendKeys]::SendWait('julie{TAB}'); [Windows.Forms.SendKeys]::SendWait('secret42{ENTER}'); Ok (Attendre { Visible 'parti – Navigateur' } 5) 'connexion envoyée'; Start-Sleep 2; Photo '60-garder'; Montrer '60-garder'
try { Cliquer 'parti – Navigateur' 'Garder'; Start-Sleep 1; Vers 'http://127.0.0.1:8765/connexion.html?b=1'; Ok (Attendre { Visible 'connexion ?b=1 – Navigateur' } 10) 'page de connexion rouverte'; Start-Sleep 2; Ok (-not (Visible 'mot secret42 – Navigateur')) 'rien de rempli sans un clic'; Photo '61-remplir'; Montrer '61-remplir'; Cliquer 'connexion ?b=1 – Navigateur' 'julie'; Ok (Attendre { Visible 'mot secret42 – Navigateur' } 5) 'mot de passe gardé, puis rempli' } catch { Ok $false "mots de passe : $_" }
Ok ((Test-Path "$cfg\Navigateur\coffre.dat") -and -not ([IO.File]::ReadAllText("$cfg\Navigateur\coffre.dat") -match 'secret42|julie')) 'coffre chiffré sur le disque'
Touches 0x11, 0x47; Ok (Attendre { Visible 'Nouveau groupe' } 5) 'nouveau groupe'; Start-Sleep 1; [Windows.Forms.SendKeys]::SendWait('Essai{ENTER}'); Start-Sleep 1; Touches 0x11, 0x10, 0x41; Start-Sleep 2; Photo '62-grille'; Montrer '62-grille'; Touches 0x11, 0x10, 0x41; Start-Sleep 1
Touches 0x11, 0x10, 0x50; Ok (Attendre { Visible 'Mots de passe – Navigateur' } 5) 'page des mots de passe'; Start-Sleep 1; Photo '63-mots'; Montrer '63-mots'
try { Cliquer 'Mots de passe – Navigateur' 'Relier NordPass'; $q = Attendre { @(Fenetres | Where-Object { $_ -like 'Ajouter « NordPass*' }).Count -gt 0 } 40; Ok $q 'NordPass : la vraie extension, signature vérifiée'; Photo '64-nordpass'; Montrer '64-nordpass'; Touches 0x1B; Start-Sleep 1 } catch { Ok $false "nordpass : $_" }
Touches 0x11, 0x54; Start-Sleep 1; Vers 'https://chromewebstore.google.com/detail/ublock-origin-lite/ddkjiahejlhfcafbddmgiahcphecmpfh'; Start-Sleep 9; Photo '80-boutique'; Montrer '80-boutique'; $bou = @(Fenetres | Where-Object { $_ -like '*– Navigateur' })[0]; "info    boutique : $bou"
try { Cliquer $bou 'Ajouter à Limpide'; Ok (Attendre { Visible 'Ajouter « uBlock Origin Lite » ?' } 40) 'extension téléchargée et vérifiée'; Start-Sleep 1; Photo '81-droits'; Montrer '81-droits'; Cliquer 'Ajouter « uBlock Origin Lite » ?' 'Ajouter'; Ok (Attendre { (Test-Path "$cfg\Navigateur\profils.json") -and [IO.File]::ReadAllText("$cfg\Navigateur\profils.json") -like '*ddkjiahejlhfcafbddmgiahcphecmpfh*' } 15) 'extension ajoutée au profil'; Start-Sleep 4; Cliquer $bou 'Extensions'; Start-Sleep 1; Touches 0x28; Start-Sleep -Milliseconds 300; Touches 0x0D; Ok (Attendre { Visible 'uBlock Origin Lite' } 10) 'la fenêtre de l''extension s''ouvre'; Start-Sleep 4; Photo '82-bulle'; Montrer '82-bulle'; Touches 0x1B; Start-Sleep 1 } catch { Ok $false "extension : $_" }
Touches 0x11, 0x57; Start-Sleep 1
Touches 0x11, 0x10, 0x50; Start-Sleep 1; Touches 0x11, 0x57; Start-Sleep 1
Touches 0x11, 0x10, 0x4D; Start-Sleep 1; Photo '65-profils'; Montrer '65-profils'; Touches 0x26; Start-Sleep -Milliseconds 400; Touches 0x0D; Ok (Attendre { Visible 'Ajouter un profil' } 5) 'ajouter un profil'; Start-Sleep 1; [Windows.Forms.SendKeys]::SendWait('Travail{TAB}'); [Windows.Forms.SendKeys]::SendWait('a{@}outlook.fr{ENTER}')
if (Attendre { Visible 'Navigateur' } 8) { Start-Sleep 2; Photo '66-travail'; Montrer '66-travail'; Vers 'http://127.0.0.1:8765/connexion.html?p=2'; Ok (Attendre { Visible 'connexion ?p=2 – Navigateur' } 20) 'second profil ouvert'; Start-Sleep 2; Ok (@(Get-ChildItem "$cfg\Navigateur\Donnees\EBWebView" -Directory | Where-Object Name -like '*p????????' | Where-Object Name -match 'p[0-9a-f]{8}$').Count -eq 1) 'second profil rangé à part'; $b = $null; try { $b = Bouton 'connexion ?p=2 – Navigateur' 'julie' } catch { }; Ok (-not $b) 'les mots de passe d''un profil ne passent pas à l''autre'
Touches 0x11, 0x54; Start-Sleep 1; Vers 'http://127.0.0.1:8765/cookies.html'; Start-Sleep 3; Touches 0x11, 0x10, 0x57; Ok (Attendre { Visible 'Navigateur' } 5) 'tous les onglets fermés'; Start-Sleep 1; Photo '67-fermes'; Montrer '67-fermes'; Touches 0x11, 0x10, 0x54; Ok (Attendre { Visible 'refuse – Navigateur' } 10) 'tous les onglets rouverts'; Touches 0x11, 0x57; Start-Sleep 1; Touches 0x11, 0x57; Start-Sleep 2 } else { Ok $false 'second profil ouvert' }
# ---- Traduction, lecture, vidéo dans un coin ----
('<html lang=en><title>story</title><body><article><h1>The storm</h1><p id=p>The <a href=/x>red car</a> was parked behind the house, but nobody had seen it.</p>' + ('<p>The next morning, the village was covered with snow and everybody stayed at home with their family.</p>' * 6) + '</article><script>setInterval(() => { if (document.getElementById("p").textContent.includes("voiture")) document.title = "traduit"; else if (document.title == "traduit") document.title = "original" }, 200); setInterval(() => { if (document.getElementById("limpide-lecture")) document.title = "lecture" }, 200)</script>') | Set-Content "$d\story.html"
Vers 'http://127.0.0.1:8765/story.html'; Ok (Attendre { Visible 'story – Navigateur' } 10) 'page anglaise ouverte'; Start-Sleep 4; $x0 = PoidsWeb; $x1 = Get-Date; Touches 0x11, 0x10, 0x4C; Ok (Attendre { Visible 'traduit – Navigateur' } 90) 'page traduite sur le PC'; "info    première traduction : $([math]::Round(((Get-Date) - $x1).TotalSeconds, 1)) s avec le téléchargement, moteur $x0 > $(PoidsWeb) Mo"; Start-Sleep 1; Photo '70-traduit'; Montrer '70-traduit'; Touches 0x11, 0x10, 0x4C; Ok (Attendre { Visible 'original – Navigateur' } 8) 'retour à l''original'; Ok (Attendre { (PoidsWeb) -lt $x0 + 90 } 40) "traducteur refermé, mémoire rendue : $(PoidsWeb) Mo"
Touches 0x78; Ok (Attendre { Visible 'lecture – Navigateur' } 8) 'mode lecture'; Start-Sleep 1; Photo '71-lecture'; Montrer '71-lecture'; Touches 0x1B; Start-Sleep 1
# Le serveur note les images vraiment montrées : une fenêtre ouverte ne prouve pas que la vidéo avance
function Images { $x = @(Get-Content "$d\..\serveur.log" -ErrorAction SilentlyContinue | Select-String '/bat\?(\d+)-(\w+)'); if ($x.Count) { [int]$x[-1].Matches[0].Groups[1].Value } else { 0 } }
function Avance($quoi) { $a = Images; Start-Sleep 4; $b = Images; $p = @(Get-Content "$d\..\serveur.log" | Select-String '/bat\?')[-1]; Ok ($b -gt $a + 5) "$quoi ($a > $b images)"; if ($b -le $a + 5) { "info    $p" } }
'<title>video</title><body style="background:#333"><video id=v controls muted width=640></video><script>const c = document.createElement("canvas"); c.width = 640; c.height = 360; const g = c.getContext("2d"); let n = 0, k = 0; setInterval(() => { g.fillStyle = "hsl(" + (n++ * 5 % 360) + ",70%,50%)"; g.fillRect(0, 0, 640, 360); g.fillStyle = "#fff"; g.font = "60px sans-serif"; g.fillText("image " + n, 180, 200) }, 50); setInterval(() => fetch("/bat?" + k + "-" + (document.fullscreenElement ? "plein" : "page") + "-" + document.visibilityState + "-" + (v.paused ? "pause" : "joue") + "-" + innerWidth + "x" + innerHeight), 1000); const f = () => { k++; v.requestVideoFrameCallback(f) }; v.requestVideoFrameCallback(f); v.srcObject = c.captureStream(); v.play().catch(() => 0); onkeydown = e => { if (e.key == "p") v.play() }; document.title = "video prete"</script>' | Set-Content "$d\video.html"
function Jouer { Ok (Attendre { Visible 'video prete – Navigateur' } 12) 'page vidéo ouverte'; Start-Sleep 2; [Windows.Forms.SendKeys]::SendWait('p'); Start-Sleep 1; Avance 'la vidéo joue dans son onglet'; Touches 0x11, 0x10, 0x56; Ok (Attendre { Visible 'Vidéo' } 8) 'vidéo dans un coin'; Start-Sleep 2; Avance 'elle joue dans le coin' }
Touches 0x11, 0x4E; Start-Sleep 3; Vers 'http://127.0.0.1:8765/video.html'; Jouer; Photo '72-video'; Montrer '72-video'
Touches 0x11, 0x57; Start-Sleep 2; Avance 'fenêtre d''origine fermée, la vidéo joue encore'; Photo '74-origine'; Montrer '74-origine'; try { Cliquer 'Vidéo' 'Remettre dans un onglet'; Ok (Attendre { -not (Visible 'Vidéo') } 12) 'vidéo remise dans un onglet'; Jouer; Photo '75-encore'; Montrer '75-encore' } catch { Ok $false "vidéo : $_" }
Touches 0x11, 0x57; Start-Sleep 1; Touches 0x11, 0xBC; Ok (Attendre { Visible 'Réglages – Navigateur' } 5) 'réglages du navigateur'; Start-Sleep 1; Photo '56-reglages'; Montrer '56-reglages'; Touches 0x11, 0x57; Start-Sleep 1; Touches 0x11, 0x31; Start-Sleep 2
Touches 0x11, 0x57; Ok (Attendre { Visible 'pub coupee – Navigateur' } 6) 'Ctrl + W ferme l''onglet, même depuis la page'; Touches 0x11, 0x57; Start-Sleep 3; Ok ((Visible 'Vidéo') -and -not (Visible 'pub coupee – Navigateur')) 'navigateur fermé, la vidéo reste'; Avance 'navigateur fermé, la vidéo joue encore'; $srv.Kill(); Photo '73-seule'; Montrer '73-seule'; try { Cliquer 'Vidéo' 'Fermer la vidéo' } catch { Ok $false "fermer la vidéo : $_" }; Ok (Attendre { (Pages).Count -eq 0 } 20) 'fermé, plus rien ne tourne'; "info    navigateur refermé : Limpide $(Limpides) Mo"
Touches 0x12, 0x20; Start-Sleep 2; [Windows.Forms.SendKeys]::SendWait('meteo'); Start-Sleep 2; Touches 0x0D; Ok (Attendre { Visible 'Météo' } 8) 'météo ouverte'; $w = Limpides; [Windows.Forms.SendKeys]::SendWait('marseille'); Start-Sleep 5; Photo '53-villes'; Montrer '53-villes'; Ok ($null -ne (Bouton 'Météo' 'Marseille, Région Provence-Alpes-Côte d''Azur, France')) 'une ville trouvée'; Cliquer 'Météo' 'Marseille, Région Provence-Alpes-Côte d''Azur, France'; Start-Sleep 6; Photo '54-meteo'; Montrer '54-meteo'; "info    météo : Limpide $(Limpides) Mo"; Touches 0x11, 0x57
if (Test-Path "$cfg\erreurs.log") { Get-Content "$cfg\erreurs.log"; Ok $false 'aucune erreur pendant les gestes' }; Peser 'après les gestes'; [W]::SetForegroundWindow($note) | Out-Null
# Plein écran (jeu, vidéo) : les barres s'effacent
$f = Start-Process powershell '-NoProfile -WindowStyle Hidden -Command "Add-Type -AssemblyName System.Windows.Forms; $f = New-Object Windows.Forms.Form; $f.Text = ''PleinEcranEssai''; $f.FormBorderStyle = ''None''; $f.WindowState = ''Maximized''; $f.TopMost = $true; $f.Add_Shown({ $f.Bounds = [Windows.Forms.Screen]::PrimaryScreen.Bounds; $f.Activate() }); [Windows.Forms.Application]::Run($f)"' -PassThru
if (Attendre { Visible 'PleinEcranEssai' } 15) { [W]::SetForegroundWindow([W]::FindWindow([NullString]::Value, 'PleinEcranEssai')) | Out-Null }
Ok (Attendre { -not (Visible 'Limpide, Dock') -and -not (Visible 'Limpide, barre des menus') } 8) 'plein écran : barre et Dock effacés'
Stop-Process -Id $f.Id -Force; [W]::SetForegroundWindow($n.MainWindowHandle) | Out-Null; Ok (Attendre { (Visible 'Limpide, Dock') -and (Visible 'Limpide, barre des menus') } 8) 'plein écran fini : ils reviennent'
# L'Explorateur plante et redémarre
Get-Process explorer | Stop-Process -Force; Ok (Attendre { [W]::FindWindow('Shell_TrayWnd', [NullString]::Value) -ne [IntPtr]::Zero } 20) "l'Explorateur redémarre"; Start-Sleep 7
$wa = [W]::Zone(); Ok (-not (Barre) -and (Visible 'Limpide, Dock') -and [int]$wa.Split(',')[1] -ge 25) "après son redémarrage, le bureau Limpide est toujours en place ($wa)"
$p2 = Start-Process $Exe '--portable' -PassThru; Ok ($p2.WaitForExit(8000)) 'une seule instance à la fois'
Ok (Attendre { Bouton 'Limpide' 'Nettoyage' } 8) 'le second lancement ouvre la fenêtre'
$i = 7; foreach ($x in 'Accueil', 'Bureau', 'Gestes', 'Thèmes', 'AirPlay', 'Mises à jour', 'Nettoyage', 'Démarrage', 'Windows', 'Avancé', 'Revenir en arrière') { Cliquer 'Limpide' $x; Start-Sleep 3; Photo "page-$i"; $i++ }
Cliquer 'Limpide' 'Gestes'; Start-Sleep 1; (Bouton 'Limpide' 'Empêcher la veille').GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern).Toggle(); Start-Sleep 1; Ok ((powercfg /requests | Out-String) -match 'Limpide') 'veille empêchée, vu par Windows'; (Bouton 'Limpide' 'Empêcher la veille').GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern).Toggle(); Start-Sleep 1; Ok ((powercfg /requests | Out-String) -notmatch 'Limpide') 'veille de nouveau permise'
Cliquer 'Limpide' 'Mises à jour'; Start-Sleep 1; if (Bouton 'Limpide' 'Chercher') { Cliquer 'Limpide' 'Chercher'; Start-Sleep 2; Attendre { (Bouton 'Limpide' 'Chercher').Current.IsEnabled } 120 | Out-Null; Photo '29-maj'
  # AirPlay : installation, démarrage, arrêt
  Cliquer 'Limpide' 'AirPlay'; Start-Sleep 1; Photo '46-airplay'; Cliquer 'Limpide' 'Installer'; Ok (Attendre { Get-Process uxplay, uxplay-windows -ErrorAction SilentlyContinue } 240) 'AirPlay installé et démarré'; Start-Sleep 12; Photo '47-airplay'
  # Bonjour dit-il aux appareils Apple que ce PC est là ?
  $sd = Start-Process dns-sd.exe '-B _airplay._tcp' -PassThru -NoNewWindow -RedirectStandardOutput "$env:TEMP\sd.txt" -ErrorAction SilentlyContinue; Start-Sleep 5; if ($sd) { $sd.Kill() }; $dit = Get-Content "$env:TEMP\sd.txt" -Raw -ErrorAction SilentlyContinue; "$dit"; Ok ("$dit" -match $env:COMPUTERNAME) 'AirPlay : le PC est annoncé aux appareils Apple'
  $ux = Get-Process uxplay* ; $ux | ForEach-Object { "info    $($_.Name) $($_.Path), $([math]::Round($_.PrivateMemorySize64 / 1MB)) Mo, ports $((Get-NetTCPConnection -OwningProcess $_.Id -State Listen -ErrorAction SilentlyContinue).LocalPort -join ' ')" }; "info    Bonjour : $((Get-Service 'Bonjour Service' -ErrorAction SilentlyContinue).Status)"; Get-ChildItem "$env:APPDATA\uxplay*", "$env:APPDATA\leapbtw" -Recurse -ErrorAction SilentlyContinue | ForEach-Object { "info    $($_.FullName)" }
  if (Test-Path "$cfg\erreurs.log") { Get-Content "$cfg\erreurs.log" }
  if (Get-Process uxplay, uxplay-windows -ErrorAction SilentlyContinue) { (Bouton 'Limpide' 'Recevoir en AirPlay').GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern).Toggle(); Ok (Attendre { -not (Get-Process uxplay, uxplay-windows -ErrorAction SilentlyContinue) } 5) 'AirPlay arrêté' }; Cliquer 'Limpide' 'Mises à jour'; Start-Sleep 1
  # Une vraie mise à jour : la première de la liste
  Cliquer 'Limpide' 'Mettre à jour'; Start-Sleep 2; Attendre { (Bouton 'Limpide' 'Chercher').Current.IsEnabled } 150 | Out-Null; Photo '31-maj-faite'; $v = [Windows.Automation.AutomationElement]::RootElement.FindFirst('Descendants', (New-Object Windows.Automation.PropertyCondition ([Windows.Automation.AutomationElement]::NameProperty), "C'est à jour")); Ok ($null -ne $v) 'un logiciel vraiment mis à jour' } else { 'info    pas de winget sur ce Windows' }
$ids = [ordered]@{ 'Trou noir' = 'trou'; 'Café renversé' = 'cafe'; 'Blocs' = 'blocs'; 'Maille' = 'maille'; 'Jean noir' = 'jean'; 'Pluie' = 'pluie'; 'Automne' = 'automne'; 'Planche-contact' = 'planche'; 'Redless' = 'redless'; 'Toile' = 'toile' }
foreach ($x in $ids.Keys) { Cliquer 'Limpide' 'Thèmes'; Start-Sleep -Milliseconds 500; Cliquer 'Limpide' "Thème $x"; Start-Sleep 1; Cliquer 'Limpide' 'Accueil'; Start-Sleep 1; Photo "theme-$($ids[$x])"; Ok ((Get-Content "$cfg\config.json" -Raw | ConvertFrom-Json).Theme -eq $ids[$x]) "thème $x" }
Ok (-not (Test-Path "$cfg\erreurs.log")) 'aucune erreur pendant les changements de thème'; Peser 'après les dix thèmes, fenêtre ouverte'
Cliquer 'Limpide' 'Bureau'; Start-Sleep 1; (Bouton 'Limpide' 'Mode sombre').GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern).Toggle(); Start-Sleep 2; Ok ((Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize').AppsUseLightTheme -eq 0) 'mode sombre activé'; Photo '13-sombre'
(Bouton 'Limpide' 'Mode sombre').GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern).Toggle(); Start-Sleep 1
Cliquer 'Limpide' 'Windows'; Start-Sleep 1; (Bouton 'Limpide' 'Menus instantanés').GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern).Toggle(); Start-Sleep 1
Ok ((Get-ItemProperty 'HKCU:\Control Panel\Desktop').MenuShowDelay -eq '40') 'un réglage Windows activé depuis la fenêtre'
Cliquer 'Limpide' 'Accueil'; Start-Sleep 2; Cliquer 'Limpide' 'Voir tous les programmes, même cachés'; Start-Sleep 3; 1..14 | ForEach-Object { [Windows.Forms.SendKeys]::SendWait('{TAB}') }; Start-Sleep 1; Photo '19-tout'; Ok ($null -ne (Bouton 'Limpide' 'Voir seulement les plus gourmands')) 'liste de tous les programmes'
$edge = 'HKLM:\SOFTWARE\Policies\Microsoft\Edge'; Cliquer 'Limpide' 'Avancé'; Start-Sleep 1; (Bouton 'Limpide' 'Empêcher Edge de rester ouvert').GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern).Toggle(); Start-Sleep 1; Photo '17-avance'; Ok ((Get-ItemProperty $edge -ErrorAction SilentlyContinue).StartupBoostEnabled -eq $null) 'réglage avancé : rien ne change avant « Appliquer »'
Cliquer 'Limpide' 'Appliquer'; Ok (Attendre { (Get-ItemProperty $edge -ErrorAction SilentlyContinue).StartupBoostEnabled -eq 0 } 15) 'réglage avancé appliqué en administrateur'; Start-Sleep 2; Photo '18-avance-fait'; [Windows.Forms.SendKeys]::SendWait('{ENTER}'); Start-Sleep 1
Cliquer 'Limpide' 'Accueil'; [W]::ShowWindow($n.MainWindowHandle, 6) | Out-Null; Start-Sleep 3; Photo '16-vitrine'; Cliquer 'Limpide' 'Fermer'; Peser 'fenêtre fermée'
Cliquer 'Limpide, barre des menus' 'Icônes de la barre Windows'; Ok (Attendre { Barre } 3) 'la barre Windows revient un instant'; [W]::SetCursorPos(300, 300) | Out-Null; [W]::SetForegroundWindow($n.MainWindowHandle) | Out-Null; Ok (Attendre { -not (Barre) } 15) 'puis se recache'
Start-Sleep 2; $p.Refresh(); $cpu = $p.TotalProcessorTime.TotalSeconds; Start-Sleep 10; $p.Refresh()
"info    au repos : $([math]::Round(($p.TotalProcessorTime.TotalSeconds - $cpu) * 10, 1)) % d'un cœur, $([math]::Round($p.PrivateMemorySize64 / 1MB)) Mo"
Ok ($p.PrivateMemorySize64 -lt 200MB) 'mémoire raisonnable au repos'
# Plantage : on tue Limpide, le gardien doit rendre la barre
"info    zone avant l'arrêt : $([W]::Zone())"; Stop-Process -Id $p.Id -Force; Ok (Attendre { Barre } 8) 'Limpide tué : la barre des tâches revient toute seule'
$t0 = Get-Date; $suite = @(); while (((Get-Date) - $t0).TotalSeconds -lt 5) { $z = [W]::Zone(); if ($z -ne $suite[-1]) { $suite += $z }; Start-Sleep -Milliseconds 50 }; "info    zone après l'arrêt : $($suite -join ' > ')"; Ok ([W]::Zone() -eq $avant) "zone de travail d'origine retrouvée ($([W]::Zone()), avant $avant)"; Photo '14-rendu'
# Installation puis désinstallation
$c = Get-Content "$cfg\config.json" -Raw | ConvertFrom-Json; $c.BureauActif = $false; $c | ConvertTo-Json | Set-Content "$cfg\config.json" -Encoding utf8; $p = Start-Process $Exe -PassThru
Ok (Attendre { Bouton 'Limpide' 'Activer le bureau' } 15) 'premier lancement : rien ne change sans accord'; Ok (Barre) 'la barre des tâches est encore là'; Photo '15-accueil'
Cliquer 'Limpide' 'Activer le bureau'
Ok (Attendre { (Test-Path $inst) -and (Visible 'Limpide, Dock') } 20) 'activé et installé pour ce compte'
Ok ((Get-Process Limpide | Where-Object Path -eq $inst).Count -ge 1) 'tourne depuis le dossier installé'; Ok ((Get-ItemProperty $run).Limpide -like '*--discret') "s'ouvre avec Windows"
Start-Process $inst '--desinstaller --oui' -Wait
Ok (Attendre { -not (Test-Path $inst) } 20) 'désinstallé : programme supprimé'; Ok (Barre) 'désinstallé : barre des tâches de retour'; Ok ((Get-ItemProperty 'HKCU:\Control Panel\Desktop').MenuShowDelay -ne '40') "désinstallé : réglage Windows d'origine remis"
Ok ((Get-ItemProperty $edge -ErrorAction SilentlyContinue).StartupBoostEnabled -eq $null -and -not (Test-Path 'HKLM:\SOFTWARE\Limpide')) 'désinstallé : réglage avancé remis'
Ok (-not (Get-ItemProperty $run).Limpide -and -not (Test-Path $cfg)) 'désinstallé : plus aucune trace'
if (Test-Path "$cfg\erreurs.log") { Get-Content "$cfg\erreurs.log" }

# ---- Chaque appli seule, sans Limpide ----
foreach ($x in @(@('Meteo', 'Météo'), @('Fichiers', 'Fichiers'), @('Navigateur', 'Navigateur'))) {
  $e = Join-Path $Apps "$($x[0])\Release\net48\$($x[0]).exe"; $n = "$env:TEMP\seul\$($x[0]) essai.exe"; New-Item -ItemType Directory -Force (Split-Path $n) | Out-Null; Copy-Item $e $n; $x0 = Get-Date; $q = Start-Process $n -PassThru
  function Sienne { $q.Refresh(); $q.MainWindowHandle -ne [IntPtr]::Zero }; Ok (Attendre { Sienne } 25) "$($x[0]).exe s'ouvre seul"; $t1 = ((Get-Date) - $x0).TotalSeconds; Start-Sleep 3; Photo "90-$($x[0])"; Montrer "90-$($x[0])"; Ok ((Barre) -and -not (Test-Path $inst) -and -not (Get-ItemProperty $run).Limpide -and -not (Visible 'Limpide')) "$($x[0]).exe n'installe rien et laisse le bureau de Windows"; $q.Refresh(); "info    $($x[0]).exe : $([math]::Round((Get-Item $n).Length / 1MB, 1)) Mo, $([math]::Round($q.PrivateMemorySize64 / 1MB)) Mo de mémoire"
  $r = Start-Process $n -PassThru; Ok ($r.WaitForExit(8000) -and -not $q.HasExited) "$($x[0]).exe : un seul programme à la fois"; Start-Sleep 2; for ($k = 0; $k -lt 4 -and -not $q.HasExited; $k++) { $q.Refresh(); $h = $q.MainWindowHandle; if ($h -ne [IntPtr]::Zero) { [W]::PostMessage($h, 0x10, 0, 0) | Out-Null }; Start-Sleep 2 }; Ok ($q.WaitForExit(6000)) "$($x[0]).exe : fermé, plus rien ne tourne"; if (-not $q.HasExited) { $q.Kill() }; Start-Sleep 1; $x0 = Get-Date; $q = Start-Process $n -PassThru; $null = Attendre { Sienne } 25; "info    $($x[0]).exe : ouvert en $([math]::Round($t1, 1)) s la première fois, $([math]::Round(((Get-Date) - $x0).TotalSeconds, 1)) s ensuite"; $q.Kill(); $q.WaitForExit()
}
if (Test-Path "$cfg\erreurs.log") { Get-Content "$cfg\erreurs.log"; Ok $false 'aucune erreur dans les applis seules' }
"Échecs : $script:echecs"; if ($script:echecs) { exit 1 }
