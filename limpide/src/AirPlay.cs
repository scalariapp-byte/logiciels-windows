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
    public static string Nom => Environment.MachineName;

    /// <summary>Le programme, où que son installateur l'ait mis.</summary>
    public static string Chemin() {
      if (trouve != null && File.Exists(trouve)) return trouve;
      var l = new List<string>();
      foreach (var r in new[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser }) foreach (var v in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        try { using (var b = RegistryKey.OpenBaseKey(r, v)) using (var k = b.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall")) if (k != null) foreach (var n in k.GetSubKeyNames()) using (var u = k.OpenSubKey(n)) if ((u?.GetValue("DisplayName") as string ?? "").IndexOf("uxplay", StringComparison.OrdinalIgnoreCase) >= 0) { l.Add(u.GetValue("InstallLocation") as string); l.Add(Path.GetDirectoryName((u.GetValue("DisplayIcon") as string ?? "").Trim('"').Split(',')[0])); } } catch { }
      foreach (var f in new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.LocalApplicationData }) foreach (var n in new[] { "uxplay-windows", @"Programs\uxplay-windows" }) l.Add(Path.Combine(Environment.GetFolderPath(f), n));
      foreach (var d in l.Where(d => !string.IsNullOrEmpty(d) && Directory.Exists(d)).Distinct()) try { var e = Directory.EnumerateFiles(d, "uxplay.exe", SearchOption.AllDirectories).FirstOrDefault(); if (e != null) return trouve = e; } catch { }
      return null;
    }
    /// <summary>UxPlay s'annonce aux appareils Apple par Bonjour, un service d'Apple.</summary>
    public static bool Bonjour { get { try { using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\Bonjour Service")) return k != null; } catch { return false; } } }
    public static async Task<bool> Installer() {
      if (Chemin() == null && !await MisesAJour.Ajouter(Paquet) && Chemin() == null) return false;
      if (!Bonjour) await MisesAJour.Ajouter("Apple.Bonjour"); return Chemin() != null;
    }

    public static async Task<bool> Demarrer() {
      if (p != null) return true; var e = await Task.Run(() => Chemin()); if (e == null || p != null) return p != null;
      var n = new string(Nom.Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_').ToArray());
      try {
        var q = new Process { StartInfo = new ProcessStartInfo(e, "-n " + (n == "" ? "Limpide" : n) + " -nh") { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetDirectoryName(e) }, EnableRaisingEvents = true };
        q.Exited += (s, x) => System.Windows.Application.Current?.Dispatcher.BeginInvoke(new Action(() => { if (p != q) return; p = null; q.Dispose(); Change?.Invoke(); }));
        q.Start(); Lier(q); p = q; Change?.Invoke(); await Task.Delay(2500); return p == q;       // s'il manque quelque chose, il s'arrête aussitôt
      } catch (Exception x) { Journal.Note("airplay", x); p = null; Change?.Invoke(); return false; }
    }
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
