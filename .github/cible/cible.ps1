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
function Touches([byte[]]$k) { foreach ($x in $k) { [W]::keybd_event($x, 0, 0, 0) }; [array]::Reverse($k); foreach ($x in $k) { [W]::keybd_event($x, 0, 2, 0) } }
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
"--- Windows n'entend pas"; $env:LIMPIDE_ESSAI = 'sourd'; $z0 = [W]::Zone(); $q = Start-Process $Exe '--portable --discret' -PassThru
$null = Attendre { (Visible 'Limpide, Dock') -and (Visible 'Limpide, barre des menus') }; $null = Attendre { $z = [W]::Zone().Split(','); [int]$z[1] -eq 34 -and [int]$z[3] -lt 860 } 20; $z = [W]::Zone().Split(','); Ok ([int]$z[1] -eq 34 -and [int]$z[3] -lt 860) "sourd : la place est fixée quand même ($([W]::Zone()))"
Start-Sleep 6; Get-Content "$cfg\aspiration.txt" -Encoding UTF8 | Select-String 'place ' | ForEach-Object { "suivi   $_" }; Stop-Process -Id $q.Id -Force; $null = Attendre { [W]::Zone() -eq $z0 } 15; Ok ([W]::Zone() -eq $z0) "sourd, puis arrêté net : zone d'origine ($([W]::Zone()), avant $z0)"; Ok (Barre) 'et la barre de Windows est là'; $null = Attendre { -not (Get-Process Limpide -ErrorAction SilentlyContinue) } 20; Remove-Item $cfg -Recurse -Force -ErrorAction SilentlyContinue; New-Item -ItemType Directory -Force $cfg | Out-Null; '{"BureauActif":true}' | Set-Content "$cfg\config.json" -Encoding ascii
$env:LIMPIDE_ESSAI = '1'; $env:LIMPIDE_REPOS = '15'; $p = Start-Process $Exe '--portable --discret' -PassThru
Ok (Attendre { (Visible 'Limpide, Dock') -and (Visible 'Limpide, barre des menus') }) 'barre des menus et Dock affichés'
Start-Sleep 8; $n = Start-Process notepad -PassThru; Start-Sleep 2
Touches 0x12, 0x20; Attendre { Visible 'Recherche Limpide' } 4 | Out-Null; Start-Sleep 1; $q = (Bouton 'Limpide, barre des menus' 'Menu du PC').Current.BoundingRectangle; [W]::SetCursorPos([int]($q.X + $q.Width / 2), [int]($q.Y + $q.Height / 2)) | Out-Null; Start-Sleep -Milliseconds 300; [W]::mouse_event(2, 0, 0, 0, 0); [W]::mouse_event(4, 0, 0, 0, 0); Start-Sleep 1; Photo '39-goutte'; Ok (-not (Visible 'Recherche Limpide')) 'clic sur la goutte : la recherche se ferme'; [Windows.Forms.SendKeys]::SendWait('{DOWN}{DOWN}{DOWN}{DOWN}{ENTER}'); Ok (Attendre { Visible 'Toutes les applications' } 4) 'et son menu marche du premier clic'; $mm = @([regex]::Matches((Get-Content "$cfg\aspiration.txt" -Raw -Encoding UTF8), '(menu de la barre|barre) : .*') | Select-Object -Last 8); $mm | ForEach-Object { "info    $($_.Value)" }; Ok ($mm.Count -gt 0 -and "$($mm | ForEach-Object Value)" -match 'ouvert en (\d+) ms' -and [int]$Matches[1] -lt 500) 'menu ouvert sans attendre'; [Windows.Forms.SendKeys]::SendWait('{ESC}'); Attendre { -not (Visible 'Toutes les applications') } 3 | Out-Null
Get-Content "$cfg\aspiration.txt" -Encoding UTF8 | Select-String "barre" | ForEach-Object { "suivi   $_" }; [Windows.Forms.SendKeys]::SendWait("{ESC}{ESC}")
"--- PC libre"; Touches 0x11, 0x10, 0x1B; Start-Sleep 2; Ok (Visible 'Tâches') 'PC libre : Tâches ouverte'; Get-Process taskmgr -ErrorAction SilentlyContinue | Stop-Process -Force; [Windows.Forms.SendKeys]::SendWait('{ESC}{ESC}')
Start-Sleep 1; Get-Content "$cfg\taches-suivi.txt" -Encoding UTF8 -ErrorAction SilentlyContinue | ForEach-Object { "suivi   $_" }; Remove-Item "$cfg\taches-suivi.txt" -ErrorAction SilentlyContinue
"--- PC saturé"
try {
  Add-Type -AssemblyName Microsoft.VisualBasic; function Libre { [int]((New-Object Microsoft.VisualBasic.Devices.ComputerInfo).AvailablePhysicalMemory / 1MB) }       # sans passer par un service : le PC saturé le ferait attendre, et nous avec
  $ou = "$env:USERPROFILE\essai-limpide"; New-Item -ItemType Directory -Force $ou, "$env:TEMP\essai-suspect" | Out-Null
  Add-Type -TypeDefinition 'using System; using System.Threading; using System.Collections.Generic; class L { static void Main(string[] a) { System.Diagnostics.Process.GetCurrentProcess().PriorityClass = System.Diagnostics.ProcessPriorityClass.AboveNormal; var l = new List<byte[]>(); try { for (int i = 0; i < int.Parse(a[0]); i++) { var b = new byte[1 << 20]; for (int j = 0; j < b.Length; j += 64) b[j] = (byte)(j * 7 + i); l.Add(b); } } catch { } for (int i = 0; i < Environment.ProcessorCount * 4; i++) new Thread(() => { double x = 1; while (true) x = Math.Sqrt(x + 1); }) { IsBackground = true }.Start(); Thread.Sleep(150000); GC.KeepAlive(l); } }' -OutputAssembly "$ou\essai-lourd.exe" -OutputType ConsoleApplication
  Add-Type -TypeDefinition 'using System.Windows.Forms; using System.Threading; class G { static void Main() { var f = new Form { Text = "Essai figé", Width = 300, Height = 200 }; f.Shown += (s, e) => { Application.DoEvents(); Thread.Sleep(120000); }; Application.Run(f); } }' -ReferencedAssemblies System.Windows.Forms, System.Drawing -OutputAssembly "$ou\essai-fige.exe" -OutputType WindowsApplication
  $nt = Start-Process notepad -PassThru; $fi = Start-Process "$ou\essai-fige.exe" -PassThru; Start-Sleep 1; $libre = (Libre); $lo = Start-Process "$ou\essai-lourd.exe" "$([math]::Max(200, $libre - 900))" -WindowStyle Hidden -PassThru
  $moi = Get-Process -Id $PID; $moi.PriorityClass = 'High'; $null = Attendre { (Libre) -lt 1500 } 60; Start-Sleep 12; "info    libre : $libre Mo avant, $(Libre) Mo pendant"; Remove-Item "$cfg\taches.txt" -ErrorAction SilentlyContinue
  # Rien ne s'écrit pendant ce temps : ce qui lit notre sortie est étouffé aussi, et nous ferait attendre
  $tas = . {
  $r = [Diagnostics.Stopwatch]::StartNew(); Touches 0x11, 0x10, 0x1B; while (-not (Visible 'Tâches') -and $r.ElapsedMilliseconds -lt 15000) { Start-Sleep -Milliseconds 20 }; $ms = $r.ElapsedMilliseconds; $lo.Refresh(); Ok (-not $lo.HasExited) 'le PC était bien saturé à ce moment-là'; Ok ($ms -lt 1500) "PC saturé : Ctrl+Maj+Échap ouvre Tâches ($ms ms)"; Ok (-not (Get-Process taskmgr -ErrorAction SilentlyContinue)) 'pas celui de Windows en plus'
  Start-Sleep 3; Ok ([W]::GetForegroundWindow() -eq [W]::FindWindow([NullString]::Value, 'Tâches')) 'Tâches est devant, prête pour le clavier'; "suivi   lourd fini : $($lo.HasExited)"; Photo '97-taches'; "info    $(Get-Content "$cfg\taches.txt" -ErrorAction SilentlyContinue)"; Start-Sleep 1; Get-Content "$cfg\taches-suivi.txt" -Encoding UTF8 -ErrorAction SilentlyContinue | Where-Object { $_ -notlike '*brut, touche [2-9]*' } | Select-Object -Last 45 | ForEach-Object { "suivi   $_" }
  [Windows.Forms.SendKeys]::SendWait('essai-lourd'); Start-Sleep 1; [Windows.Forms.SendKeys]::SendWait('{DEL}'); Start-Sleep 1; $lo.Refresh(); Ok (-not $lo.HasExited) 'forcer demande une confirmation'; Photo '97-forcer'; [Windows.Forms.SendKeys]::SendWait('{DEL}'); Ok ($lo.WaitForExit(8000)) 'le programme trop lourd est arrêté'; $moi.PriorityClass = 'Normal'
  }; $tas; Montrer '97-taches'; Montrer '97-forcer'
  [Windows.Forms.SendKeys]::SendWait('{ESC}essai-fige'); Start-Sleep 2; Photo '97-fige'; Montrer '97-fige'; [Windows.Forms.SendKeys]::SendWait('{DEL}{DEL}'); Ok ($fi.WaitForExit(8000)) 'le programme figé est arrêté'
  [Windows.Forms.SendKeys]::SendWait('{ESC}notepad'); Start-Sleep 1; function Pauser { $v = [Windows.Automation.AutomationElement]::FromHandle([W]::FindWindow([NullString]::Value, 'Tâches')).Current.BoundingRectangle; [W]::SetCursorPos([int]($v.Right - 16 - 148 - 8 - 52), [int]($v.Bottom - 29)) | Out-Null; Start-Sleep -Milliseconds 300; [W]::mouse_event(2, 0, 0, 0, 0); Start-Sleep -Milliseconds 60; [W]::mouse_event(4, 0, 0, 0, 0); Start-Sleep 1; $nt.Refresh() }
  function Dort { @($nt.Threads | Where-Object { $_.ThreadState -eq 'Wait' -and $_.WaitReason -eq 'Suspended' }).Count -gt 0 }
  Pauser; Ok (Dort) 'pause : le programme ne travaille plus'; Pauser; Ok (-not (Dort)) 'et il reprend'; [Windows.Forms.SendKeys]::SendWait('{ESC}{ESC}'); Ok (Attendre { -not (Visible 'Tâches') } 4) 'Échap la ferme'
  # un faux programme de Windows, dans un dossier de passage et qui s'ouvre avec Windows
  $fx = "$env:TEMP\essai-suspect\svchost.exe"; Add-Type -TypeDefinition 'class S { static void Main() { System.Threading.Thread.Sleep(120000); } }' -OutputAssembly $fx -OutputType ConsoleApplication; if (-not (Test-Path $run)) { New-Item $run -Force | Out-Null }; Set-ItemProperty $run 'Essai suspect' "`"$fx`""; $su = Start-Process $fx -WindowStyle Hidden -PassThru; Start-Sleep 1; Remove-Item "$cfg\taches.txt" -ErrorAction SilentlyContinue
  Touches 0x11, 0x10, 0x1B; Ok (Attendre { (Get-Content "$cfg\taches.txt" -Raw -Encoding UTF8 -ErrorAction SilentlyContinue) -like '*suspect : *essai-suspect\svchost.exe*' } 25) 'le faux svchost est repéré'; Start-Sleep 2; Photo '97-suspect'; Montrer '97-suspect'; Get-Content "$cfg\taches.txt" -Encoding UTF8 | ForEach-Object { "info    $_" }; Ok (-not (Get-Content "$cfg\taches.txt" -Raw -Encoding UTF8 | Select-String 'suspect : .:\\Windows\\|suspect : .:\\Program')) 'et aucun vrai programme accusé'
  [Windows.Forms.SendKeys]::SendWait('suspect'); Start-Sleep 1; [Windows.Forms.SendKeys]::SendWait('{DEL}'); Start-Sleep 1; Ok ((Test-Path $fx) -and -not $su.HasExited) 'supprimer demande une confirmation'; [Windows.Forms.SendKeys]::SendWait('{DEL}'); Ok (Attendre { -not (Test-Path $fx) } 12) 'le suspect est arrêté et supprimé'; Ok ($su.HasExited) 'plus rien ne tourne'
  Ok (@((New-Object -ComObject Shell.Application).Namespace(10).Items() | Where-Object Name -like 'svchost*').Count -gt 0) 'il est dans la Corbeille'; Ok (((Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run' -ErrorAction SilentlyContinue).'Essai suspect')[0] -band 1) 'et ne s''ouvre plus avec Windows'; Ok (@(Get-Process svchost -ErrorAction SilentlyContinue).Count -gt 5) 'les vrais svchost sont intacts'; Start-Sleep 1; Photo '97-supprime'; Montrer '97-supprime'; [Windows.Forms.SendKeys]::SendWait('{ESC}{ESC}'); Remove-ItemProperty $run 'Essai suspect' -ErrorAction SilentlyContinue
  $ga = Get-Process Limpide | Where-Object Id -ne $p.Id | Select-Object -First 1; "info    gardien après Tâches : $([math]::Round($ga.PrivateMemorySize64 / 1MB, 1)) Mo réservés, $([math]::Round($ga.WorkingSet64 / 1MB, 1)) en mémoire vive"; if (Test-Path "$cfg\taches-erreur.txt") { Ok $false "tâches : $(Get-Content "$cfg\taches-erreur.txt" -Raw)" }
} catch { Ok $false "tâches : $($_.Exception.Message)" }
foreach ($x in $lo, $fi, $nt, $su) { if ($x -and -not $x.HasExited) { $x.Kill() } }; (Get-Process -Id $PID).PriorityClass = 'Normal'
Start-Sleep 1; Get-Content "$cfg\taches-suivi.txt" -Encoding UTF8 -ErrorAction SilentlyContinue | ForEach-Object { "suivi   $_" }; Remove-Item "$cfg\taches-suivi.txt" -ErrorAction SilentlyContinue
if ($lo) { "suivi   lourd : fini $($lo.HasExited), code $($lo.ExitCode)" }; Get-Content "$cfg\taches-erreur.txt", "$cfg\erreurs.log" -ErrorAction SilentlyContinue
"--- PC libre"; Touches 0x11, 0x10, 0x1B; Start-Sleep 2; Ok (Visible 'Tâches') 'PC libre : Tâches ouverte'; Get-Process taskmgr -ErrorAction SilentlyContinue | Stop-Process -Force; [Windows.Forms.SendKeys]::SendWait('{ESC}{ESC}')
Start-Sleep 1; Get-Content "$cfg\taches-suivi.txt" -Encoding UTF8 -ErrorAction SilentlyContinue | ForEach-Object { "suivi   $_" }; Remove-Item "$cfg\taches-suivi.txt" -ErrorAction SilentlyContinue
"Échecs : $script:echecs"; Stop-Process -Name Limpide -Force; if ($script:echecs) { exit 1 }