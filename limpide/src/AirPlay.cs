using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace Limpide {
  /// <summary>
  /// Reçoit l'écran et le son d'un iPhone, d'un iPad ou d'un Mac. Le travail est fait par UxPlay, un logiciel libre séparé (licence GPL) que l'utilisateur installe d'un clic ;
  /// Limpide le lance et l'arrête, sans son icône ni ses réglages. Arrêté, il n'occupe aucune mémoire.
  /// </summary>
  static class AirPlay {
    public const string Paquet = "leapbtw.uxplay"; static Process p; static string trouve;
    public static event Action Change;
    public static bool Actif => p != null;
    /// <summary>Le nom que l'iPhone affiche : celui du PC, sauf si l'utilisateur en a choisi un autre dans les réglages d'UxPlay.</summary>
    public static string Nom { get { var n = Regle(); int i = n == null ? -1 : Array.IndexOf(n, "-n"); return i >= 0 && i + 1 < n.Length ? n[i + 1].Trim('"') : DuPc; } }
    static string DuPc { get { var n = new string(Environment.MachineName.Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_').ToArray()); return n == "" ? "Limpide" : n; } }

    // Depuis sa version 2, UxPlay pour Windows est un seul programme, qui démarre caché et lit ses options dans ce fichier.
    const string Origine = "-n uxplay-windows -nh"; static bool EnUn(string e) => Path.GetFileName(e).Equals("uxplay-windows.exe", StringComparison.OrdinalIgnoreCase);
    static string Commun => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"uxplay-windows\arguments.txt");
    static string Mien => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"leapbtw\uxplay-windows\arguments.txt");
    static string[] Regle() { try { var e = Chemin(); if (e == null || !EnUn(e)) return null; var f = File.Exists(Commun) ? Commun : Mien; if (!File.Exists(f)) return null; var t = File.ReadAllText(f).Trim(); return t == Origine ? null : t.Split(' '); } catch { return null; } }

    /// <summary>Le programme, où que son installateur l'ait mis.</summary>
    public static string Chemin() {
      if (trouve != null && File.Exists(trouve)) return trouve;
      var l = new List<string>();
      foreach (var r in new[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser }) foreach (var v in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        try { using (var b = RegistryKey.OpenBaseKey(r, v)) using (var k = b.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall")) if (k != null) foreach (var n in k.GetSubKeyNames()) using (var u = k.OpenSubKey(n)) if ((u?.GetValue("DisplayName") as string ?? "").IndexOf("uxplay", StringComparison.OrdinalIgnoreCase) >= 0) { l.Add(u.GetValue("InstallLocation") as string); l.Add(Path.GetDirectoryName((u.GetValue("DisplayIcon") as string ?? "").Trim('"').Split(',')[0])); } } catch { }
      foreach (var f in new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.LocalApplicationData }) foreach (var n in new[] { "uxplay-windows", @"Programs\uxplay-windows" }) l.Add(Path.Combine(Environment.GetFolderPath(f), n));
      foreach (var d in l.Where(d => !string.IsNullOrEmpty(d) && Directory.Exists(d)).Distinct()) try { var e = Directory.EnumerateFiles(d, "uxplay.exe", SearchOption.AllDirectories).Concat(Directory.EnumerateFiles(d, "uxplay-windows.exe", SearchOption.AllDirectories)).FirstOrDefault(); if (e != null) return trouve = e; } catch { }
      return null;
    }
    /// <summary>UxPlay s'annonce aux appareils Apple par Bonjour, un service d'Apple.</summary>
    public static bool Bonjour { get { try { using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\Bonjour Service")) return k != null; } catch { return false; } } }
    public static async Task<bool> Installer() {
      if (Chemin() == null && !await MisesAJour.Ajouter(Paquet) && Chemin() == null) return false;
      if (!Bonjour) await MisesAJour.Ajouter("Apple.Bonjour"); await Task.Run(() => Ranger()); return Chemin() != null;
    }

    /// <summary>Intégré à Limpide, le récepteur n'a pas besoin de son icône sur le bureau.</summary>
    static void Ranger() { foreach (var d in new[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.CommonDesktopDirectory }) try { foreach (var f in Directory.GetFiles(Environment.GetFolderPath(d), "uxplay*.lnk")) File.Delete(f); } catch { } }

    public static async Task<bool> Demarrer() {
      if (p != null) return true; var e = await Task.Run(() => Chemin()); if (e == null || p != null) return p != null;
      try {
        var options = "-n " + DuPc + " -nh"; if (EnUn(e)) { if (Regle() == null && !File.Exists(Commun)) { Directory.CreateDirectory(Path.GetDirectoryName(Mien)); File.WriteAllText(Mien, options); } options = ""; }
        // Déjà lancé par l'utilisateur : on le reprend, un second refuserait de démarrer
        int moi; using (var ici = Process.GetCurrentProcess()) moi = ici.SessionId; var la = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(e)).FirstOrDefault(x => x.SessionId == moi); if (la != null) { aNous = false; p = la; try { la.EnableRaisingEvents = true; la.Exited += Fini; } catch { } Change?.Invoke(); return true; }
        var q = new Process { StartInfo = new ProcessStartInfo(e, options) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetDirectoryName(e) }, EnableRaisingEvents = true };
        q.Exited += Fini; q.Start(); Lier(q); p = q; aNous = true; Change?.Invoke(); await Task.Delay(2500); return p == q;       // s'il manque quelque chose, il s'arrête aussitôt
      } catch (Exception x) { Journal.Note("recopie", x); p = null; Change?.Invoke(); return false; }
    }
    static bool aNous;
    static void Fini(object s, EventArgs x) => System.Windows.Application.Current?.Dispatcher.BeginInvoke(new Action(() => { if (p != s) return; p.Dispose(); p = null; Change?.Invoke(); }));
    /// <summary>En quittant Limpide : on n'arrête que ce qu'on a lancé.</summary>
    public static void Quitter() { Figeur.Quitter(); if (aNous) Arreter(); }
    public static void Arreter() { var q = p; if (q == null) return; p = null; try { q.Kill(); } catch { } q.Dispose(); Change?.Invoke(); }

    // Attaché à Limpide : si Limpide s'arrête, même brutalement, le récepteur aussi.
    [StructLayout(LayoutKind.Sequential)] struct LIMITES { public long a, b; public uint drapeaux; public UIntPtr c, d; public uint e; public UIntPtr f; public uint g, h; public ulong i1, i2, i3, i4, i5, i6; public UIntPtr j, k, l, m; }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateJobObject(IntPtr s, string n);
    [DllImport("kernel32.dll")] static extern bool SetInformationJobObject(IntPtr j, int c, ref LIMITES l, int t);
    [DllImport("kernel32.dll")] static extern bool AssignProcessToJobObject(IntPtr j, IntPtr p);
    static IntPtr lien;
    static void Lier(Process q) { if (lien == IntPtr.Zero) { lien = CreateJobObject(IntPtr.Zero, null); var l = new LIMITES { drapeaux = 0x2000 }; SetInformationJobObject(lien, 9, ref l, Marshal.SizeOf(typeof(LIMITES))); } AssignProcessToJobObject(lien, q.Handle); }
  }
}
