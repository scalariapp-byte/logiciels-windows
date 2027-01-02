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
Add-Type -TypeDefinition 'using System; using System.Runtime.InteropServices; public static class Vif { [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, IntPtr l, uint f, uint t, out IntPtr r); public static bool Repond(IntPtr h, uint ms) { IntPtr r; return SendMessageTimeout(h, 0, IntPtr.Zero, IntPtr.Zero, 2, ms, out r) != IntPtr.Zero; } }'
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
function Panneau($n) { Photo $n; $b = [Drawing.Image]::FromFile("$Images\$n.png"); $p = New-Object Drawing.Bitmap 560, 640; $g = [Drawing.Graphics]::FromImage($p); $g.DrawImage($b, (New-Object Drawing.Rectangle 0, 0, 560, 640), (New-Object Drawing.Rectangle ($b.Width - 560), 0, 560, 640), 'Pixel'); $s = New-Object IO.MemoryStream; $p.Save($s, [Drawing.Imaging.ImageFormat]::Png); $b.Dispose(); $t = [Convert]::ToBase64String($s.ToArray()); for ($i = 0; $i -lt $t.Length; $i += 6000) { "PHOTO $n " + $t.Substring($i, [math]::Min(6000, $t.Length - $i)) } }
function Redemarrer($ch) { Get-Process Limpide -ErrorAction SilentlyContinue | Stop-Process -Force; Start-Sleep 4; Get-Process Limpide -ErrorAction SilentlyContinue | Stop-Process -Force; $j = Get-Content "$cfg\config.json" -Raw | ConvertFrom-Json; foreach ($k in $ch.Keys) { $j | Add-Member -Force $k $ch[$k] }; $j | ConvertTo-Json -Depth 5 | Set-Content "$cfg\config.json" -Encoding utf8; $script:p = Start-Process $Exe '--portable --discret' -PassThru; $null = Attendre { Visible $haut }; Start-Sleep 8 }
function Mag($n) { Photo $n; $b = [Drawing.Image]::FromFile("$Images\$n.png"); $p = New-Object Drawing.Bitmap 1000, 562; $g = [Drawing.Graphics]::FromImage($p); $g.InterpolationMode = 'HighQualityBicubic'; $g.DrawImage($b, 0, 0, 1000, 562); $s = New-Object IO.MemoryStream; $p.Save($s, [Drawing.Imaging.ImageFormat]::Png); $b.Dispose(); $t = [Convert]::ToBase64String($s.ToArray()); "PHOTO $n $t" }
$haut = 'Limpide, barre des menus'; Stop-Process -Id $bloc.Id -Force; (New-Object -ComObject Shell.Application).MinimizeAll(); Start-Sleep 2
$G = @{ 'Bureau' = 'Barre, Dock et fenêtres'; 'Disposition' = 'Barre, Dock et fenêtres'; 'Problèmes' = 'Entretien'; 'Faire de la place' = 'Entretien'; 'Mises à jour' = 'Entretien'; 'Pilotes' = 'Entretien'; 'Améliorer Windows' = 'Accélérer'; 'Ce qui consomme' = 'Accélérer'; 'Thèmes' = 'Thèmes et couleurs'; 'Apparence' = 'Thèmes et couleurs'; 'Clavier magnétique' = 'Souris et clavier' }
function Page($n) { if ($G[$n]) { Cliquer 'Paramètres' $G[$n]; Start-Sleep 1 }; if (Bouton 'Paramètres' $n) { Cliquer 'Paramètres' $n }; Start-Sleep 2 }
Ok ((Get-Content "$cfg\config.json" -Raw -Encoding UTF8 | ConvertFrom-Json).Theme -in $null, 'confetti') 'le thème Confetti au départ'; Mag 'bureau'
if ($env:PARTIE -ne 'reseau') {
Touches 0x5B, 0x49; Ok (Attendre { Visible 'Paramètres' } 8) 'Windows + I ouvre nos Paramètres'; Start-Sleep 2; Ok (-not (Get-Process SystemSettings -ErrorAction SilentlyContinue | Where-Object MainWindowHandle -ne 0)) 'et pas ceux de Windows'; Mag 'p-accueil'
foreach ($x in 'Réseau et Bluetooth', 'Écran et son', 'Souris et clavier', 'Imprimantes', 'Date et heure', 'Accessibilité', 'Confidentialité', 'Thèmes', 'Apparence', 'Bureau', 'Disposition', 'Fonctionnalités', 'Recopie', 'Problèmes', 'Faire de la place', 'Améliorer Windows', 'Ce qui consomme', 'Ce PC', 'Réglages rares') { try { Page $x; Ok ($null -ne (Bouton 'Paramètres' 'Accueil')) "page $x"; if ($x -in 'Écran et son', 'Thèmes', 'Imprimantes', 'Date et heure', 'Accessibilité', 'Réglages rares', 'Améliorer Windows') { Mag ('p-' + ($x -replace '[^a-zA-Z]', '')) } } catch { Ok $false "page $x : $_" } }
[Windows.Forms.SendKeys]::SendWait('^f'); Start-Sleep 1; [Windows.Forms.SendKeys]::SendWait('mon pc est lent'); Start-Sleep 2; Mag 'p-recherche'; Cliquer 'Paramètres' 'Fermer'; Start-Sleep 1
Cliquer $haut 'Centre de contrôle'; Ok (Attendre { Visible 'Centre de contrôle' } 4) 'centre de contrôle'; Start-Sleep 2; Panneau 'centre'; foreach ($b in 'Réseau', 'Mode sombre', 'Éteindre', 'Paramètres') { Ok ($null -ne (Bouton 'Centre de contrôle' $b)) "centre : $b" }; [Windows.Forms.SendKeys]::SendWait('{ESC}'); Start-Sleep 1
Cliquer $haut 'Menu du PC'; Start-Sleep 1; [Windows.Forms.SendKeys]::SendWait('{DOWN}{DOWN}{DOWN}{ENTER}'); Ok (Attendre { Visible 'Toutes les applications' } 5) 'grille des applis'; Start-Sleep 4; Mag 'grille'
Aller 800 500; Start-Sleep 1; $b0 = Bouton 'Toutes les applications' '7-Zip File Manager'; if (-not $b0) { $b0 = Bouton 'Toutes les applications' 'Calculator' }; $y0 = $b0.Current.BoundingRectangle.Y; [W]::mouse_event(0x800, 0, 0, [uint32]4294967056, 0); $q = [Diagnostics.Stopwatch]::StartNew(); Ok (Attendre { $b0.Current.BoundingRectangle.Y -lt $y0 - 200 } 4) "la molette fait défiler la grille ($($q.ElapsedMilliseconds) ms, $([int]($y0 - $b0.Current.BoundingRectangle.Y)) points)"; Start-Sleep 1; Mag 'grille-bas'; [Windows.Forms.SendKeys]::SendWait('{ESC}'); Start-Sleep 1; Ok (-not (Visible 'Toutes les applications')) 'la grille se ferme'
Cliquer $haut 'Centre de contrôle'; $null = Attendre { Visible 'Centre de contrôle' } 4; Start-Sleep 1; Cliquer 'Centre de contrôle' 'Éteindre'; Start-Sleep 1; Panneau 'eteindre'; $tr = { @(Get-Content "$cfg\aspiration.txt" -Encoding UTF8 -ErrorAction SilentlyContinue | Select-String 'arrêt demandé').Count }; Ok ((& $tr) -eq 0) 'un seul appui n''éteint pas'; Ok ($null -ne (Bouton 'Centre de contrôle' 'Redémarrer')) 'les autres choix apparaissent'; Cliquer 'Centre de contrôle' 'Éteindre'; Ok (Attendre { (& $tr) -eq 1 } 4) 'le second appui éteint'; Start-Sleep 1
Touches 0x5B, 0x49; $null = Attendre { Visible 'Paramètres' } 8; Page 'Recopie'; Mag 'telephone'; Cliquer 'Paramètres' 'Android'; Start-Sleep 1; Ok ($null -ne (Bouton 'Paramètres' 'Téléphone Android')) 'téléphone : Android à part'; Page 'Bureau'; Cliquer 'Paramètres' 'Revoir'; Ok (Attendre { Visible 'Bienvenue dans Limpide' } 6) 'premiers choix'; Start-Sleep 1; Mag 'depart-1'
foreach ($k in 2..4) { Cliquer 'Bienvenue dans Limpide' 'Continuer'; Start-Sleep 1; if ($k -eq 3) { $cu = [Windows.Automation.AutomationElement]::FromHandle([W]::FindWindow([NullString]::Value, 'Bienvenue dans Limpide')).FindFirst('Descendants', (New-Object Windows.Automation.AndCondition (New-Object Windows.Automation.PropertyCondition ([Windows.Automation.AutomationElement]::NameProperty), 'Transparence de la barre'), (New-Object Windows.Automation.PropertyCondition ([Windows.Automation.AutomationElement]::ControlTypeProperty), ([Windows.Automation.ControlType]::Slider)))); try { $cu.GetCurrentPattern([Windows.Automation.RangeValuePattern]::Pattern).SetValue(100) } catch { Ok $false "curseur de transparence : $_" }; Start-Sleep 1; Ok ((Get-Content "$cfg\config.json" -Raw | ConvertFrom-Json).BarreClaire -eq 100) 'barre transparente' }; Mag "depart-$k" }; Cliquer 'Bienvenue dans Limpide' 'Terminé'; Ok (Attendre { -not (Visible 'Bienvenue dans Limpide') } 4) 'premiers choix terminés'; Cliquer 'Paramètres' 'Fermer'; Start-Sleep 1
Touches 0x5B, 0x49; $null = Attendre { Visible 'Paramètres' } 8; Page 'Pilotes'; Cliquer 'Paramètres' 'Chercher'; Start-Sleep 1; $null = Attendre { (Bouton 'Paramètres' 'Chercher').Current.IsEnabled } 150; Start-Sleep 1; Mag 'pilotes'; Page 'Mises à jour'; Mag 'majwindows'; $ok = $null -ne (Bouton 'Paramètres' 'Chercher pour Windows'); Ok $ok 'mises à jour de Windows, après une recherche de pilotes'
if ($ok) { Cliquer 'Paramètres' 'Chercher pour Windows'; Start-Sleep 1; Ok (Attendre { (Bouton 'Paramètres' 'Chercher pour Windows').Current.IsEnabled } 200) 'recherche des mises à jour de Windows terminée'; Mag 'majwindows-2' } else { [Windows.Automation.AutomationElement]::FromHandle([W]::FindWindow([NullString]::Value, 'Paramètres')).FindAll('Descendants', [Windows.Automation.Condition]::TrueCondition) | ForEach-Object { "info    $($_.Current.ControlType.ProgrammaticName) $($_.Current.Name)" } }
Cliquer 'Paramètres' 'Fermer'; Start-Sleep 1
} else {
# les disques d'un autre appareil
try {
  $dp = 'C:\partage-essai'; New-Item -ItemType Directory -Force "$dp\films" | Out-Null; 'bonjour' | Set-Content "$dp\lettre.txt"; New-SmbShare -Name essai -Path $dp -FullAccess (whoami) | Out-Null; net use Z: \\localhost\essai /persistent:yes | Out-Null
  $mp = 'Fruit-' + [guid]::NewGuid().ToString('N').Substring(0, 6) + '!'; net user petitpi $mp /add | Out-Null; $null = icacls $dp /grant 'petitpi:(OI)(CI)F'; New-SmbShare -Name coffre -Path $dp -FullAccess petitpi | Out-Null
  $rk = 'HKCU:\Network\Y'; New-Item $rk -Force | Out-Null; Set-ItemProperty $rk RemotePath '\\192.0.2.1\disque'; Set-ItemProperty $rk ProviderName 'Microsoft Windows Network'; Set-ItemProperty $rk UserName 0; Set-ItemProperty $rk ProviderType 0x20000 -Type DWord; Set-ItemProperty $rk ConnectionType 1 -Type DWord
  Start-Process $Exe '--fichiers C:\Windows'; $null = Attendre { @(Fenetres) -like '*Fichiers' } 10; Start-Sleep 3
  function Titre { @(Fenetres) -like '*Fichiers' | Select-Object -First 1 }
  function Clic($n) { $t = [Diagnostics.Stopwatch]::StartNew(); Cliquer (Titre) $n; $script:duree = $t.ElapsedMilliseconds }
  Ok ($null -ne (Bouton (Titre) 'essai (Z:)')) 'fichiers : le disque réseau a son nom'; Ok ($null -ne (Bouton (Titre) 'disque (Y:)')) 'fichiers : celui d''un appareil éteint reste dans la liste'
  Clic 'essai (Z:)'; Start-Sleep 3; Mag 'reseau-ouvert'; $li = [Windows.Automation.AutomationElement]::FromHandle([W]::FindWindow([NullString]::Value, (Titre))).FindAll('Descendants', (New-Object Windows.Automation.PropertyCondition ([Windows.Automation.AutomationElement]::ControlTypeProperty), ([Windows.Automation.ControlType]::ListItem))); Ok ($li.Count -eq 2) "fichiers : le disque réseau s'ouvre ($($li.Count) éléments, $duree ms)"
  Clic 'disque (Y:)'; Start-Sleep 1; Mag 'reseau-attente'; $hf = [W]::FindWindow([NullString]::Value, (Titre)); $vif = $true; 1..12 | ForEach-Object { if (-not [Vif]::Repond($hf, 400)) { $vif = $false }; Start-Sleep -Milliseconds 250 }; Ok $vif 'fichiers : la fenêtre ne se fige pas devant un appareil éteint'; Clic 'Chez moi'; Ok (Attendre { (Titre) -notlike 'Y:*' } 3) "fichiers : on peut partir ailleurs sans attendre ($duree ms)"
  Clic 'disque (Y:)'; $null = Attendre { Bouton (Titre) 'Réessayer' } 90; Ok ($null -ne (Bouton (Titre) 'Réessayer')) 'fichiers : il explique que l''appareil ne répond pas'; Mag 'reseau-eteint'
  Start-Process $Exe '--fichiers \\127.0.0.1\coffre'; Ok (Attendre { Visible 'Se connecter' } 40) 'fichiers : notre fenêtre demande le compte'; Start-Sleep 1; Mag 'reseau-compte'; [Windows.Forms.SendKeys]::SendWait('petitpi{TAB}'); [Windows.Forms.SendKeys]::SendWait('faux{ENTER}'); Start-Sleep 5; Ok (Visible 'Se connecter') 'fichiers : un mauvais mot de passe est refusé'; Mag 'reseau-refus'; [Windows.Forms.SendKeys]::SendWait($mp + '{ENTER}'); Ok (Attendre { -not (Visible 'Se connecter') } 20) 'fichiers : connecté avec le bon'; Start-Sleep 3; Mag 'reseau-coffre'
} catch { Ok $false "réseau : $_" } finally { foreach ($t in @(Fenetres) -like '*Fichiers') { try { Cliquer $t 'Fermer' } catch { } }; net use Z: /delete /y 2>$null | Out-Null; cmdkey /delete:127.0.0.1 | Out-Null; Remove-Item 'HKCU:\Network\Y' -Recurse -ErrorAction SilentlyContinue }
}
if ($env:PARTIE -ne 'reseau') {
Start-Sleep 1; (New-Object -ComObject Shell.Application).MinimizeAll(); Start-Sleep 1; [W]::SetCursorPos(560, 14) | Out-Null; Start-Sleep 1
Start-Process $Exe '--appli Navigateur'; Ok (Attendre { Visible 'Navigateur' } 12) 'navigateur ouvert'; Start-Sleep 2; Mag 'nav-accueil'
[Windows.Forms.SendKeys]::SendWait('github.com{ENTER}'); Ok (Attendre { @(Fenetres) -like 'GitHub*Navigateur' } 45) 'une vraie page s''ouvre'; Start-Sleep 3; Mag 'nav-page'; [Windows.Forms.SendKeys]::SendWait('%{F4}'); Start-Sleep 2
if (Test-Path "$cfg\erreurs.log") { Get-Content "$cfg\erreurs.log" | ForEach-Object { "suivi   $_" } }; Ok (-not (Test-Path "$cfg\erreurs.log")) 'aucune erreur notée'
# le tout premier lancement, sur un PC qui ne connaît pas Limpide
Get-Process Limpide -ErrorAction SilentlyContinue | Stop-Process -Force; Start-Sleep 3; Rename-Item $cfg "$cfg.avant"; Remove-Item Env:LIMPIDE_ESSAI; $null = Start-Process $Exe '--portable' -PassThru; Ok (Attendre { Visible 'Bienvenue dans Limpide' } 20) 'premier lancement : le menu de réglage s''ouvre'; Start-Sleep 2; Mag 'premier'
try { foreach ($k in 2..4) { Cliquer 'Bienvenue dans Limpide' 'Continuer'; Start-Sleep 1 }; Cliquer 'Bienvenue dans Limpide' "C'est parti"; Ok (Attendre { Visible 'Limpide, barre des menus' } 30) 'premier lancement : le bureau s''installe'; Start-Sleep 4; Mag 'premier-bureau'; Ok ((Get-Content "$cfg\config.json" -Raw | ConvertFrom-Json).Accueilli) 'premier lancement : ne sera plus demandé'; if (Test-Path "$cfg\erreurs.log") { Get-Content "$cfg\erreurs.log" | ForEach-Object { "suivi   $_" }; Ok $false 'premier lancement : sans erreur' } } catch { Ok $false "premier lancement : $_" }
}
Stop-Process -Id $plus.Id -Force -ErrorAction SilentlyContinue; "Échecs : $script:echecs"; if ($script:echecs) { exit 1 }
