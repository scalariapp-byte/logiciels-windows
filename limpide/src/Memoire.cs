using System;
using System.Diagnostics;
using System.Runtime;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace Limpide {
  /// <summary>Garde Limpide le plus petit possible : rien de caché ne reste ouvert, et ce qui ne sert plus est rendu à Windows.</summary>
  static class Memoire {
    [DllImport("kernel32.dll")] static extern bool SetProcessWorkingSetSize(IntPtr p, IntPtr min, IntPtr max);
    static DispatcherTimer bientot;

    /// <summary>Mode léger : dessin sans la carte graphique (son pilote réserve beaucoup de mémoire dans chaque programme) et décors à la taille de l'écran.</summary>
    public static void Regler() => RenderOptions.ProcessRenderMode = Config.I.Leger ? RenderMode.SoftwareOnly : RenderMode.Default;

    /// <summary>Un peu après, quand l'interface est au repos ; plusieurs demandes proches n'en font qu'une.</summary>
    public static void Alleger() {
      if (bientot == null) { bientot = new DispatcherTimer(DispatcherPriority.ApplicationIdle) { Interval = TimeSpan.FromSeconds(2) }; bientot.Tick += (s, e) => { bientot.Stop(); Liberer(); }; }
      bientot.Stop(); bientot.Start();
    }
    public static void Liberer() {
      GC.Collect(); GC.WaitForPendingFinalizers();            // les images vivent hors de .NET : ce sont les finaliseurs qui les rendent
      GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce; GC.Collect();
      Ranger();
    }
    /// <summary>Rend à Windows les pages qui ne servaient qu'au démarrage ou à une fenêtre fermée.</summary>
    public static void Ranger() { try { using (var p = Process.GetCurrentProcess()) SetProcessWorkingSetSize(p.Handle, (IntPtr)(-1), (IntPtr)(-1)); } catch { } }

    /// <summary>Mémoire réservée par Limpide et son gardien.</summary>
    public static long Totale() {
      long n = 0; using (var moi = Process.GetCurrentProcess()) foreach (var p in Process.GetProcessesByName(moi.ProcessName)) using (p) try { if (p.SessionId == moi.SessionId) n += p.PrivateMemorySize64; } catch { }
      return n;
    }
  }
}
