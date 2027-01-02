# Lance Limpide sur un vrai bureau Windows et vérifie le comportement visible. Fait pour une machine de test.
param([string]$Exe, [string]$Images, [string]$Apps = "$PSScriptRoot\..\bin")
$ErrorActionPreference = 'Stop'
$Exe = (Resolve-Path $Exe).Path; New-Item -ItemType Directory -Force $Images | Out-Null; $Images = (Resolve-Path $Images).Path
Add-Type -AssemblyName System.Windows.Forms, System.Drawing, UIAutomationClient, UIAutomationTypes, PresentationCore
Add-Type @'
using System; using System.Runtime.InteropServices;
public static class W {
  [StructLayout(LayoutKind.Sequential)] public struct R { public int L, T, Rt, B; }
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string t);
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h, System.Text.StringBuilder s, int n);
  public static IntPtr BarreWindows() { for (var h = FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Shell_TrayWnd", null); h != IntPtr.Zero; h = FindWindowEx(IntPtr.Zero, h, "Shell_TrayWnd", null)) { var s = new System.Text.StringBuilder(99); GetWindowText(h, s, 99); if (!s.ToString().StartsWith("Limpide")) return h; } return IntPtr.Zero; }       // Limpide en a une aussi, invisible, pour les petites icônes
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out R r);
  [DllImport("user32.dll")] static extern bool SystemParametersInfo(uint a, uint p, ref R r, uint f);
  public static string Zone() { var r = new R(); SystemParametersInfo(0x30, 0, ref r, 0); return r.L + "," + r.T + "," + r.Rt + "," + r.B; }   // Screen.WorkingArea est mis en cache par .NET
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);
  [DllImport("user32.dll")] public static extern bool MoveWindow(IntPtr h, int x, int y, int l, int c, bool p);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] static extern int GetWindowRgn(IntPtr h, IntPtr r); [DllImport("gdi32.dll")] static extern IntPtr CreateRectRgn(int a, int b, int c, int d); public static int Decoupe(IntPtr h) { return GetWindowRgn(h, CreateRectRgn(0, 0, 0, 0)); }
  [StructLayout(LayoutKind.Sequential)] struct ECLAT { public int T; public IntPtr H; public uint D, N, V; } [DllImport("user32.dll")] static extern bool FlashWindowEx(ref ECLAT e);
  public static void Appeler(IntPtr h) { var e = new ECLAT { H = h, D = 15 }; e.T = Marshal.SizeOf(e); FlashWindowEx(ref e); }
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h, System.Text.StringBuilder s, int n);
  public static string Classe(IntPtr h) { var s = new System.Text.StringBuilder(200); GetClassName(h, s, 200); return s.ToString(); }
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string t);
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, uint m, IntPtr w, System.Text.StringBuilder l);
  public static string Texte(IntPtr h) { var s = new System.Text.StringBuilder(2000); SendMessage(FindWindowEx(h, IntPtr.Zero, "Edit", null), 0xD, (IntPtr)2000, s); return s.ToString(); }
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern bool SystemParametersInfo(uint a, uint n, System.Text.StringBuilder s, uint f);
  public static string Fond() { var s = new System.Text.StringBuilder(520); SystemParametersInfo(0x73, 520, s, 0); return s.ToString(); }
  [StructLayout(LayoutKind.Sequential)] struct FREIN { public uint V, M, E; }
  [DllImport("kernel32.dll")] static extern bool GetProcessInformation(IntPtr p, int q, ref FREIN f, int t);
  public static uint Frein(IntPtr p) { var f = new FREIN { V = 1 }; return GetProcessInformation(p, 4, ref f, 12) ? f.E : 99; }
  [DllImport("user32.dll")] public static extern void mouse_event(uint f, int x, int y, uint d, IntPtr e);
  [DllImport("user32.dll")] public static extern void keybd_event(byte k, byte s, uint f, IntPtr e);
}
'@
$script:echecs = 0; $debutEssai = Get-Date; $vie = "$env:TEMP\limpide-vie.txt"; [IO.File]::WriteAllText($vie, 'début')
# Sentinelle : cinq minutes sans rien de neuf, on photographie, on dit qui ne répond plus, et on arrête tout
Set-Content "$env:TEMP\sentinelle.ps1" -Encoding UTF8 @"
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
while (Get-Process -Id $PID -ErrorAction SilentlyContinue) { Start-Sleep 10
  if (((Get-Date) - (Get-Item '$vie').LastWriteTime).TotalSeconds -lt 300) { continue }
  `$e = [Windows.Forms.Screen]::PrimaryScreen.Bounds; `$b = New-Object Drawing.Bitmap `$e.Width, `$e.Height; `$g = [Drawing.Graphics]::FromImage(`$b); `$g.CopyFromScreen(0, 0, 0, 0, `$b.Size); `$b.Save('$Images\98-blocage.png')
  `$p = New-Object Drawing.Bitmap `$b, 1000, ([int](1000 * `$e.Height / `$e.Width)); `$s = New-Object IO.MemoryStream; `$p.Save(`$s, [Drawing.Imaging.ImageFormat]::Jpeg); `$t = [Convert]::ToBase64String(`$s.ToArray()); for (`$i = 0; `$i -lt `$t.Length; `$i += 4000) { [Console]::WriteLine('PHOTO 98-blocage ' + `$t.Substring(`$i, [math]::Min(4000, `$t.Length - `$i))) }
  [Console]::WriteLine('ECHEC   essai bloqué après : ' + [IO.File]::ReadAllText('$vie')); Get-Process | Where-Object MainWindowTitle | ForEach-Object { [Console]::WriteLine('info    fenêtre ' + `$_.ProcessName + ' « ' + `$_.MainWindowTitle + ' » répond : ' + `$_.Responding) }
  [Console]::WriteLine('info    ' + [IO.File]::ReadAllText('$vie.touches')); Get-Process Limpide, LimpideTests -ErrorAction SilentlyContinue | ForEach-Object { [Console]::WriteLine('info    ' + `$_.ProcessName + ' répond : ' + `$_.Responding + ', ' + `$_.Threads.Count + ' fils, processeur ' + [int]`$_.TotalProcessorTime.TotalSeconds + ' s') }; (Get-Process -Id $PID).Threads | ForEach-Object { [Console]::WriteLine('info    essai, fil ' + `$_.ThreadState + ' ' + `$_.WaitReason) }
  Stop-Process -Id $PID -Force }
"@
Start-Process powershell "-NoProfile -ExecutionPolicy Bypass -File `"$env:TEMP\sentinelle.ps1`"" -NoNewWindow
trap { "ECHEC   ligne $($_.InvocationInfo.ScriptLineNumber) : $($_.Exception.Message)"; Photo '99-arret'; if (Test-Path "$env:LOCALAPPDATA\Limpide\erreurs.log") { Get-Content "$env:LOCALAPPDATA\Limpide\erreurs.log" }; exit 1 }
function Ok($v, $quoi) { [IO.File]::WriteAllText($vie, $quoi); if ($v) { "ok      $quoi" } else { "ECHEC   $quoi"; $script:echecs++ } }
function Barre { [W]::IsWindowVisible([W]::BarreWindows()) }
function Visible($t) { $h = [W]::FindWindow([NullString]::Value, $t); $h -ne [IntPtr]::Zero -and [W]::IsWindowVisible($h) }
function Fenetres { $r = [Windows.Automation.AutomationElement]::RootElement; foreach ($f in $r.FindAll([Windows.Automation.TreeScope]::Children, [Windows.Automation.Condition]::TrueCondition)) { $f.Current.Name; foreach ($g in $f.FindAll([Windows.Automation.TreeScope]::Children, (New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::Window)))) { $g.Current.Name } } }
function Attendre([scriptblock]$c, $s = 15) { $f = (Get-Date).AddSeconds($s); while ((Get-Date) -lt $f) { if (& $c) { return $true }; Start-Sleep -Milliseconds 250 }; return $false }
function Photo($n) { $e = [Windows.Forms.Screen]::PrimaryScreen.Bounds; $b = New-Object Drawing.Bitmap $e.Width, $e.Height; $g = [Drawing.Graphics]::FromImage($b); $g.CopyFromScreen(0, 0, 0, 0, $b.Size); $b.Save("$Images\$n.png"); $g.Dispose(); $b.Dispose() }
# Suite d'images d'une animation, réunies en une planche
function Filmer($n, $combien, [scriptblock]$lancer) {
  $e = [Windows.Forms.Screen]::PrimaryScreen.Bounds; $v = @(); $q = [Diagnostics.Stopwatch]::StartNew(); $ms = @(); & $lancer
  for ($i = 0; $i -lt $combien; $i++) { $b = New-Object Drawing.Bitmap $e.Width, $e.Height; $g = [Drawing.Graphics]::FromImage($b); $ms += $q.ElapsedMilliseconds; $g.CopyFromScreen(0, 0, 0, 0, $b.Size); $g.Dispose(); $v += $b; Start-Sleep -Milliseconds 25 }
  $p = New-Object Drawing.Bitmap 1600, (450 * [math]::Ceiling($combien / 2)); $g = [Drawing.Graphics]::FromImage($p); for ($i = 0; $i -lt $combien; $i++) { $g.DrawImage($v[$i], ($i % 2) * 800, [math]::Floor($i / 2) * 450, 800, 450); $v[$i].Dispose() }; $g.Dispose(); $p.Save("$Images\$n.png"); $p.Dispose(); "info    film $n, images à $($ms -join ', ') ms" }
function Aller($x, $y) { $z = [Windows.Forms.Screen]::PrimaryScreen.Bounds; [W]::mouse_event(0x8001, [int]($x * 65535 / ($z.Width - 1)), [int]($y * 65535 / ($z.Height - 1)), 0, 0) }
function Touches([byte[]]$k) { [IO.File]::WriteAllText("$vie.touches", "touches $k : en cours"); foreach ($x in $k) { [W]::keybd_event($x, 0, 0, 0) }; [array]::Reverse($k); foreach ($x in $k) { [W]::keybd_event($x, 0, 2, 0) }; [IO.File]::WriteAllText("$vie.touches", "touches $k : parties") }
function Bouton($fenetre, $nom) {
  $r = [Windows.Automation.AutomationElement]::RootElement.FindFirst('Children', (New-Object Windows.Automation.PropertyCondition ([Windows.Automation.AutomationElement]::NameProperty), $fenetre)); if (-not $r) { $h = [W]::FindWindow([NullString]::Value, $fenetre); if ($h -eq [IntPtr]::Zero) { return $null }; $r = [Windows.Automation.AutomationElement]::FromHandle($h) }      # les petites fenêtres sont rangées sous la grande
  foreach ($x in $r.FindAll('Descendants', (New-Object Windows.Automation.PropertyCondition ([Windows.Automation.AutomationElement]::NameProperty), $nom))) { if ($x.Current.ControlType -eq [Windows.Automation.ControlType]::Button -or $x.Current.ControlType -eq [Windows.Automation.ControlType]::CheckBox) { return $x } } }
$Parent = @{ 'Disposition' = 'Bureau'; 'Fenêtres' = 'Bureau'; 'Gestes' = 'Bureau'; 'Masquer' = 'Bureau'; 'Problèmes' = 'Entretien'; 'Nettoyage' = 'Entretien'; 'Mises à jour' = 'Entretien'; 'Pilotes' = 'Entretien'; 'Alléger' = 'Accélérer'; 'Démarrage' = 'Accélérer'; 'Windows' = 'Accélérer'; 'Avancé' = 'Accélérer' }      # ces pages sont des onglets : on ouvre d'abord leur menu
function Cliquer($fenetre, $nom) { if ($fenetre -in 'Limpide', 'Entretien' -and $Parent[$nom] -and -not (Bouton $fenetre $nom) -and ($pb = Bouton $fenetre $Parent[$nom])) { $pb.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); Start-Sleep -Milliseconds 400 }; $f = (Get-Date).AddSeconds(6); do { $b = Bouton $fenetre $nom; if (-not $b) { Start-Sleep -Milliseconds 300 } } while (-not $b -and (Get-Date) -lt $f); if (-not $b) { throw "bouton introuvable : $nom" }; $b.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke() }
$cfg = "$env:LOCALAPPDATA\Limpide"; $inst = "$env:LOCALAPPDATA\Programs\Limpide\Limpide.exe"; $run = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'

try { Set-DisplayResolution -Width 1600 -Height 900 -Force; Start-Sleep 3 } catch { "info    résolution inchangée" }
(New-Object -ComObject Shell.Application).MinimizeAll(); Start-Sleep 1
"Écran : $([Windows.Forms.Screen]::PrimaryScreen.Bounds)   Windows $([Environment]::OSVersion.Version)"
Ok (Barre) 'au départ, la barre des tâches est là'
# Un programme avec une petite icône, lancé avant Limpide : on doit la retrouver quand même
Set-Content "$env:TEMP\icone.ps1" -Encoding UTF8 @'
Add-Type -AssemblyName System.Windows.Forms, System.Drawing; $i = New-Object Windows.Forms.NotifyIcon; $i.Icon = [Drawing.SystemIcons]::Shield; $i.Text = 'Essai petite icone'; $i.Visible = $true
$n = { param($s, $e) Add-Content "$env:TEMP\icone.txt" "$($e.Button) $($e.Clicks)" }; $i.add_MouseClick($n); $i.add_MouseDoubleClick({ Add-Content "$env:TEMP\icone.txt" 'double' })
$t = New-Object Windows.Forms.Timer; $t.Interval = 500; $t.add_Tick({ if (Test-Path "$env:TEMP\icone-change") { $i.Text = 'Essai change' } }); $t.Start(); [Windows.Forms.Application]::Run()
'@
Remove-Item "$env:TEMP\icone.txt", "$env:TEMP\icone-change" -ErrorAction SilentlyContinue; $pi = Start-Process powershell "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$env:TEMP\icone.ps1`"" -PassThru; Start-Sleep 5
$zoneAvant = [W]::Zone()
New-Item -ItemType Directory -Force $cfg | Out-Null; '{"BureauActif":true}' | Set-Content "$cfg\config.json" -Encoding ascii       # Dock toujours visible : son masquage est essayé plus loin
# Paramètres, Confidentialité, Notifications : ces machines le refusent d'avance. On l'accorde comme le ferait leur propriétaire, pour essayer la lecture ; Limpide, lui, n'y touche jamais.
foreach ($r in 'HKLM:', 'HKCU:') { $k = "$r\SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\userNotificationListener"; foreach ($s in $k, "$k\NonPackaged") { "info    accord notifications, $($s.Substring(0, 4))$(if ($s -like '*NonPackaged') { ' hors magasin' }) : $((Get-ItemProperty $s -ErrorAction SilentlyContinue).Value)"; if (-not (Test-Path $s)) { New-Item $s -Force -ErrorAction SilentlyContinue | Out-Null }; Set-ItemProperty $s Value Allow -ErrorAction SilentlyContinue } }
$env:LIMPIDE_ESSAI = '1'; $env:LIMPIDE_REPOS = '15'; $env:LIMPIDE_WIFI = '1'; $env:LIMPIDE_CLAVIER = '1'; $p = Start-Process $Exe '--portable --discret' -PassThru
Ok (Attendre { (Visible 'Limpide, Dock') -and (Visible 'Limpide, barre des menus') }) 'barre des menus et Dock affichés'
Ok (Attendre { -not (Barre) } 5) 'barre des tâches cachée'; Start-Sleep 3; Ok (-not (Barre)) 'et elle le reste'
function Coupe($n, $y, $h, $m) { $b = [Drawing.Image]::FromFile("$Images\$n.png"); $p = New-Object Drawing.Bitmap ($b.Width * $m), ($h * $m); $g = [Drawing.Graphics]::FromImage($p); $g.InterpolationMode = 'HighQualityBicubic'; $g.DrawImage($b, (New-Object Drawing.Rectangle 0, 0, $p.Width, $p.Height), (New-Object Drawing.Rectangle 0, $y, $b.Width, $h), 'Pixel'); $s = New-Object IO.MemoryStream; $p.Save($s, [Drawing.Imaging.ImageFormat]::Png); $b.Dispose(); $t = [Convert]::ToBase64String($s.ToArray()); for ($i = 0; $i -lt $t.Length; $i += 6000) { "PHOTO $n-$y " + $t.Substring($i, [math]::Min(6000, $t.Length - $i)) } }
function Trace($m) { @(Get-Content "$cfg\aspiration.txt" -Encoding UTF8 -ErrorAction SilentlyContinue | Select-String -SimpleMatch $m).Count }
$e = [Windows.Forms.Screen]::PrimaryScreen.Bounds; [W]::SetCursorPos(500, 300) | Out-Null
Set-Content "$env:TEMP\plus.ps1" -Encoding UTF8 'Add-Type -AssemblyName System.Windows.Forms, System.Drawing; $l = foreach ($x in "Shield", "Warning", "Error", "Information") { $i = New-Object Windows.Forms.NotifyIcon; $i.Icon = [Drawing.SystemIcons]::$x; $i.Text = "Essai $x"; $i.Visible = $true; $i }; [Windows.Forms.Application]::Run()'
$plus = Start-Process powershell "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$env:TEMP\plus.ps1`"" -PassThru
Ok (Attendre { (Trace 'Limpide, Dock : rentré') -gt 0 } 12) 'au départ : le Dock se range tout seul'; Ok ([int][W]::Zone().Split(',')[3] -eq $e.Height) "les fenêtres ont toute la hauteur ($([W]::Zone()))"
$bloc = Start-Process notepad -WindowStyle Maximized -PassThru; Start-Sleep 5; Photo 'a-range'; Coupe 'a-range' 0 60 2; Coupe 'a-range' ($e.Height - 110) 110 1
$c0 = Trace 'Limpide, Dock : sorti'; $r0 = Trace 'Limpide, Dock : rentré'; [W]::SetCursorPos([int]($e.Width / 2), $e.Height - 1) | Out-Null; $q = [Diagnostics.Stopwatch]::StartNew(); Ok (Attendre { (Trace 'Limpide, Dock : sorti') -gt $c0 } 4) "souris en bas : le Dock sort ($($q.ElapsedMilliseconds) ms)"; Start-Sleep 1; Photo 'b-sorti'; Coupe 'b-sorti' ($e.Height - 130) 130 1
[W]::SetCursorPos([int]($e.Width / 2), 200) | Out-Null; Ok (Attendre { (Trace 'Limpide, Dock : rentré') -gt $r0 } 4) 'souris ailleurs : il se range'; Start-Sleep 1; Photo 'c-encore'; Coupe 'c-encore' ($e.Height - 110) 110 1
$haut = 'Limpide, barre des menus'; $null = Attendre { $null -ne (Bouton $haut 'Essai Warning') } 10; Get-Content "$cfg\aspiration.txt" -Encoding UTF8 | Select-String 'petites' | ForEach-Object { "suivi   $_" }; $ic = Bouton $haut 'Essai Warning'; Ok ($null -ne $ic) 'petite icône dans la barre'; Ok (@('Shield', 'Warning', 'Error', 'Information' | Where-Object { $null -eq (Bouton $haut "Essai $_") }).Count -eq 0) 'les quatre arrivées ensemble sont là'; if ($ic) { $z = $ic.Current.BoundingRectangle; [W]::SetCursorPos([int]($z.X + $z.Width / 2), 16) | Out-Null; Start-Sleep 1; Photo 'd-survol'; Coupe 'd-survol' 0 60 2 }
function Panneau($n) { Photo $n; $b = [Drawing.Image]::FromFile("$Images\$n.png"); $p = New-Object Drawing.Bitmap 560, 640; $g = [Drawing.Graphics]::FromImage($p); $g.DrawImage($b, (New-Object Drawing.Rectangle 0, 0, 560, 640), (New-Object Drawing.Rectangle ($b.Width - 560), 0, 560, 640), 'Pixel'); $s = New-Object IO.MemoryStream; $p.Save($s, [Drawing.Imaging.ImageFormat]::Png); $b.Dispose(); $t = [Convert]::ToBase64String($s.ToArray()); for ($i = 0; $i -lt $t.Length; $i += 6000) { "PHOTO $n " + $t.Substring($i, [math]::Min(6000, $t.Length - $i)) } }
$pr = 'Panneau réseau'; Stop-Process -Id $bloc.Id -Force; (New-Object -ComObject Shell.Application).MinimizeAll(); Start-Sleep 2
function Redemarrer($ch) { Get-Process Limpide -ErrorAction SilentlyContinue | Stop-Process -Force; Start-Sleep 4; Get-Process Limpide -ErrorAction SilentlyContinue | Stop-Process -Force; $j = Get-Content "$cfg\config.json" -Raw | ConvertFrom-Json; foreach ($k in $ch.Keys) { $j | Add-Member -Force $k $ch[$k] }; $j | ConvertTo-Json -Depth 5 | Set-Content "$cfg\config.json" -Encoding utf8; $script:p = Start-Process $Exe '--portable --discret' -PassThru; $null = Attendre { Visible $haut }; Start-Sleep 8 }
function Mag($n) { Photo $n; $b = [Drawing.Image]::FromFile("$Images\$n.png"); $p = New-Object Drawing.Bitmap 1000, 562; $g = [Drawing.Graphics]::FromImage($p); $g.InterpolationMode = 'HighQualityBicubic'; $g.DrawImage($b, 0, 0, 1000, 562); $s = New-Object IO.MemoryStream; $p.Save($s, [Drawing.Imaging.ImageFormat]::Png); $b.Dispose(); $t = [Convert]::ToBase64String($s.ToArray()); "PHOTO $n $t" }
New-Item -ItemType File -Force "$env:USERPROFILE\Downloads\essai.epub", "$env:USERPROFILE\Downloads\essai.torrent" | Out-Null
foreach ($t in 'toile', 'sakura', 'dunes') {
  Redemarrer @{ Theme = $t; Relief = ($t -eq 'dunes') }; Start-Process $Exe '--appli Magasin'; Ok (Attendre { Visible 'Magasin' } 8) "$t : magasin ouvert"; Start-Sleep 4; Mag "$t-decouvrir"
  foreach ($b in 'Découvrir', 'MyBlackWhite', 'Vidéo et musique', 'Travailler', 'Jouer', 'Mises à jour') { Ok ($null -ne (Bouton 'Magasin' $b)) "$t : rayon $b" }
  Cliquer 'Magasin' 'MyBlackWhite'; Start-Sleep 2; Mag "$t-maison"; Ok ($null -ne (Bouton 'Magasin' 'Ouvrir Agenda')) "$t : Agenda à ouvrir"; Ok ($null -ne (Bouton 'Magasin' 'Voir Assistant IA')) "$t : Assistant IA"
  if ($t -eq 'toile') { Cliquer 'Magasin' 'Jouer'; Start-Sleep 2; Mag 'rayon-jeux'; Cliquer 'Magasin' 'MyBlackWhite'; Start-Sleep 1; Cliquer 'Magasin' 'Voir Galerie'; Start-Sleep 2; Mag 'fiche-galerie'; Cliquer 'Magasin' 'MyBlackWhite'; Start-Sleep 1; Cliquer 'Magasin' 'Ouvrir Agenda'; Ok (Attendre { Visible 'Agenda' } 6) 'Agenda ouvert depuis le magasin' }
}
Start-Process $Exe '--appli Parametres'; Ok (Attendre { Visible 'Paramètres' } 8) 'paramètres ouverts'; Cliquer 'Paramètres' 'Clavier magnétique'; Ok (Attendre { $null -ne (Bouton 'Paramètres' 'Touche Q') } 8) 'clavier lu'; Start-Sleep 1; Mag 'clavier-1'
Cliquer 'Paramètres' 'Touche Z'; Start-Sleep 1; Cliquer 'Paramètres' 'Selon la profondeur'; Ok (Attendre { $null -ne (Bouton 'Paramètres' 'Appui léger : Z') } 6) 'Z selon la profondeur'; Ok ($null -ne (Bouton 'Paramètres' 'Appui à fond : Rien')) 'appui à fond à choisir'; Start-Sleep 1; Mag 'clavier-2'
Ok (Test-Path "$cfg\clavier-origine.bin") 'réglages du clavier copiés avant'; Cliquer 'Paramètres' 'Appui à fond : Rien'; Start-Sleep 1; Mag 'clavier-menu'; [Windows.Forms.SendKeys]::SendWait('{ESC}'); Start-Sleep 1; Cliquer 'Paramètres' 'Normale'; Ok (Attendre { $null -eq (Bouton 'Paramètres' 'Appui léger : Z') } 6) 'Z redevenue normale'
(New-Object -ComObject Shell.Application).MinimizeAll(); Start-Sleep 2; $d = Bouton 'Limpide, Dock' 'Applications'; if (-not $d) { [W]::SetCursorPos([int]($e.Width / 2), $e.Height - 1) | Out-Null; Start-Sleep 2 }; Cliquer 'Limpide, Dock' 'Applications'; Ok (Attendre { Visible 'Toutes les applications' } 5) 'grille des applis'; Start-Sleep 3; Mag 'grille'
Ok (Attendre { $null -ne (Bouton 'Toutes les applications' 'Obtenir calibre') } 6) 'la grille propose calibre pour le livre téléchargé'
if (Test-Path "$cfg\erreurs.log") { Get-Content "$cfg\erreurs.log" | ForEach-Object { "suivi   $_" } }; Ok (-not (Test-Path "$cfg\erreurs.log")) 'aucune erreur notée'
Stop-Process -Id $plus.Id -Force -ErrorAction SilentlyContinue; "Échecs : $script:echecs"; if ($script:echecs) { exit 1 }