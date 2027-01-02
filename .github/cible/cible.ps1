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
function Montrer($n) { $b = [Drawing.Image]::FromFile("$Images\$n.png"); $p = New-Object Drawing.Bitmap $b, ([int]($b.Width * .75)), ([int]($b.Height * .75)); $s = New-Object IO.MemoryStream; $c = [Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object MimeType -eq 'image/jpeg'; $q = New-Object Drawing.Imaging.EncoderParameters 1; $q.Param[0] = New-Object Drawing.Imaging.EncoderParameter ([Drawing.Imaging.Encoder]::Quality), 55L; $p.Save($s, $c, $q); $b.Dispose(); $t = [Convert]::ToBase64String($s.ToArray()); for ($i = 0; $i -lt $t.Length; $i += 6000) { "PHOTO $n " + $t.Substring($i, [math]::Min(6000, $t.Length - $i)) } }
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
New-Item -ItemType Directory -Force $cfg | Out-Null; '{"BureauActif":true}' | Set-Content "$cfg\config.json" -Encoding ascii
# Paramètres, Confidentialité, Notifications : ces machines le refusent d'avance. On l'accorde comme le ferait leur propriétaire, pour essayer la lecture ; Limpide, lui, n'y touche jamais.
foreach ($r in 'HKLM:', 'HKCU:') { $k = "$r\SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\userNotificationListener"; foreach ($s in $k, "$k\NonPackaged") { "info    accord notifications, $($s.Substring(0, 4))$(if ($s -like '*NonPackaged') { ' hors magasin' }) : $((Get-ItemProperty $s -ErrorAction SilentlyContinue).Value)"; if (-not (Test-Path $s)) { New-Item $s -Force -ErrorAction SilentlyContinue | Out-Null }; Set-ItemProperty $s Value Allow -ErrorAction SilentlyContinue } }
if (-not (Test-Path $run)) { New-Item $run | Out-Null }; $env:LIMPIDE_ESSAI = '1'; New-Item -ItemType Directory -Force $cfg | Out-Null
foreach ($x in @(,@('Recopie', 'Recopie'))) {
  $e = Join-Path $Apps "$($x[0])\Release\net48\$($x[0]).exe"; $n = "$env:TEMP\seul\$($x[0]) essai.exe"; New-Item -ItemType Directory -Force (Split-Path $n) | Out-Null; Copy-Item $e $n; $x0 = Get-Date; $avec = @{}; if ($x[0] -eq 'Apercu' -and (Test-Path "$env:TEMP\limpide-essai.pdf")) { $avec.ArgumentList = "`"$env:TEMP\limpide-essai.pdf`"" }; $q = Start-Process $n -PassThru @avec
  function Sienne { $q.Refresh(); $q.MainWindowHandle -ne [IntPtr]::Zero }; Ok (Attendre { Sienne } 25) "$($x[0]).exe s'ouvre seul"; $t1 = ((Get-Date) - $x0).TotalSeconds; Start-Sleep 3; Photo "90-$($x[0])"; Montrer "90-$($x[0])"; Ok ((Barre) -and -not (Test-Path $inst) -and -not (Get-ItemProperty $run).Limpide -and -not (Visible 'Limpide')) "$($x[0]).exe n'installe rien et laisse le bureau de Windows"; $q.Refresh(); "info    $($x[0]).exe : $([math]::Round((Get-Item $n).Length / 1MB, 1)) Mo, $([math]::Round($q.PrivateMemorySize64 / 1MB)) Mo de mémoire"
  try { switch ($x[0]) {
    'Recopie' {
      $b = Bouton 'Recopie' 'Téléphone Android'; $b.GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern).Toggle(); $code = $null; $null = Attendre { $script:ligne = Get-Content "$cfg\aspiration.txt" -Encoding UTF8 -ErrorAction SilentlyContinue | Select-String 'limpide://' | Select-Object -Last 1; $script:ligne } 15; $code = [regex]::Match("$script:ligne", 'limpide://\S+').Value; Ok ($code.Length -gt 100) "téléphone : le code s'affiche"; Start-Sleep 1; Photo '95-code'; Montrer '95-code'
      $te = Join-Path $Apps '..\tests\bin\Release\net48'; $sor = "$env:TEMP\telephone.txt"; $fa = Start-Process "$te\LimpideTests.exe" "--telephone $code `"$te\film.bin`" 14" -RedirectStandardOutput $sor -NoNewWindow -PassThru; Ok (Attendre { Visible 'Écran de Essai Mobile' } 10) "téléphone : son écran s'ouvre dans une fenêtre"; Start-Sleep 4; Photo '95-telephone'; Montrer '95-telephone'
      function Couleurs { $i = [Drawing.Bitmap]::FromFile("$Images\$args.png"); $h = [W]::FindWindow([NullString]::Value, 'Écran de Essai Mobile'); $r = New-Object W+R; $null = [W]::GetWindowRect($h, [ref]$r); $y = [int]($r.T + ($r.B - $r.T) * .8); $g = $i.GetPixel([int]($r.L + ($r.Rt - $r.L) * .3), $y); $d = $i.GetPixel([int]($r.L + ($r.Rt - $r.L) * .7), $y); $i.Dispose(); "$($g.R -gt 180 -and $g.B -lt 80 -and $d.B -gt 180 -and $d.R -lt 80) ($($g.Name), $($d.Name))" }
      $co = Couleurs '95-telephone'; Ok ($co -like 'True*') "téléphone : l'image est la bonne $co"; $q.Refresh(); $c0 = $q.TotalProcessorTime.TotalSeconds; Start-Sleep 3; $q.Refresh(); "info    téléphone : processeur $([math]::Round(($q.TotalProcessorTime.TotalSeconds - $c0) / 3 * 100)) % d'un cœur, $([math]::Round($q.PrivateMemorySize64 / 1MB)) Mo"
      [W]::SetForegroundWindow([W]::FindWindow([NullString]::Value, 'Écran de Essai Mobile')) | Out-Null; Start-Sleep -Milliseconds 500; Touches 0x7A; Start-Sleep 2; Photo '95-plein'; Montrer '95-plein'; $co = Couleurs '95-plein'; $r = New-Object W+R; $null = [W]::GetWindowRect([W]::FindWindow([NullString]::Value, 'Écran de Essai Mobile'), [ref]$r); $z = [Windows.Forms.Screen]::PrimaryScreen.Bounds; Ok ($r.L -le 0 -and $r.T -le 0 -and $r.Rt -ge $z.Width -and $r.B -ge $z.Height) "téléphone : plein écran ($($r.L),$($r.T),$($r.Rt),$($r.B))"; Touches 0x1B
      $null = $fa.WaitForExit(20000); "info    téléphone : $(Get-Content $sor)"; Ok (Attendre { -not (Visible 'Écran de Essai Mobile') } 12) "téléphone : terminé, la fenêtre se ferme toute seule"
      $fa = Start-Process "$te\LimpideTests.exe" "--telephone $code `"$te\film.bin`" 20" -RedirectStandardOutput $sor -NoNewWindow -PassThru; $null = Attendre { Visible 'Écran de Essai Mobile' } 10; Start-Sleep 2; Cliquer 'Écran de Essai Mobile' 'Fermer'; Ok ($fa.WaitForExit(8000) -and "$(Get-Content $sor)" -like '*par le PC*') 'téléphone : fermer la fenêtre arrête le téléphone'
      # L'iPhone : un faux récepteur, dont l'image change dix fois par seconde
      New-Item -ItemType Directory -Force "$env:TEMP\faux-iphone" | Out-Null; Copy-Item "$te\*" "$env:TEMP\faux-iphone" -Recurse -Force; Move-Item "$env:TEMP\faux-iphone\LimpideTests.exe" "$env:TEMP\faux-iphone\uxplay-essai.exe" -Force
      $ip = Start-Process "$env:TEMP\faux-iphone\uxplay-essai.exe" '--iphone 90' -PassThru -NoNewWindow; $dir = "Écran de l'iPhone"; $fig = "Écran de l'iPhone, figé"; Ok (Attendre { Visible $dir } 15) "iphone : la fenêtre du récepteur prend son nom"
      function Milieu($t, $k = .7) { $h = [W]::FindWindow([NullString]::Value, $t); $r = New-Object W+R; $null = [W]::GetWindowRect($h, [ref]$r); @([int]($r.L + ($r.Rt - $r.L) * $k), [int](($r.T + $r.B) / 2)) }
      function Point($t, $k = .7) { $m = Milieu $t $k; $b = New-Object Drawing.Bitmap 1, 1; $g = [Drawing.Graphics]::FromImage($b); $g.CopyFromScreen($m[0], $m[1], 0, 0, $b.Size); $g.Dispose(); $c = $b.GetPixel(0, 0); $b.Dispose(); $c }
      [W]::SetForegroundWindow([W]::FindWindow([NullString]::Value, $dir)) | Out-Null; $m = Milieu $dir; Aller $m[0] $m[1]; Ok (Attendre { Visible "Figer l'iPhone" } 6) "iphone : le bouton Figer apparaît sous la souris"; Photo '95-iphone'; Montrer '95-iphone'
      Aller 20 450; Start-Sleep 9; Ok (-not (Visible "Figer l'iPhone")) 'iphone : il s''en va avec la souris'; $m = Milieu $dir; Aller $m[0] $m[1]; $null = Attendre { Visible "Figer l'iPhone" } 6; Cliquer "Figer l'iPhone" 'Figer'
      Ok (Attendre { (Visible $fig) -and -not (Visible $dir) } 8) "iphone : l'image figée prend la place du direct"; Start-Sleep 1; $a = Point $fig; $rouge = Point $fig .25; Start-Sleep 2; $b = Point $fig; Ok ($a.B -gt 150 -and $a.R -lt 60 -and $a.ToArgb() -eq $b.ToArgb() -and $rouge.R -gt 180 -and $rouge.B -lt 60) "iphone : la bonne image, et elle ne bouge plus ($($a.Name), $($b.Name), $($rouge.Name))"; Photo '95-fige'; Montrer '95-fige'
      Cliquer $fig 'Revoir l''iPhone en direct'; Ok (Attendre { (Visible $dir) -and -not (Visible $fig) } 8) 'iphone : reprendre rend le direct'; $a = Point $dir; Start-Sleep -Milliseconds 700; $b = Point $dir; Ok ($a.ToArgb() -ne $b.ToArgb()) 'iphone : et il bouge de nouveau'
      Cliquer 'Recopie' 'Figer'; Ok (Attendre { Visible $fig } 8) 'iphone : figé aussi depuis la page'; Stop-Process -Id $ip.Id -Force; Start-Sleep 2; Ok (Visible $fig) "iphone : l'image reste quand l'iPhone part"; Cliquer $fig 'Revoir l''iPhone en direct'; Ok (Attendre { -not (Visible $fig) } 5) 'iphone : plus rien à reprendre, elle se ferme'
      if (Test-Path "$cfg\erreurs.log") { Get-Content "$cfg\erreurs.log"; Ok $false 'téléphone : aucune erreur notée' } }
  } } catch { Ok $false "recopie : $_"; Photo '99'; Montrer '99' }; Stop-Process -Id $q.Id -Force }
Get-Content "$cfg\aspiration.txt" -Encoding UTF8 | Select-String "téléphone" | ForEach-Object { "suivi   $_" }; "Échecs : $script:echecs"; if ($script:echecs) { exit 1 }