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

    // ---- Quand personne ne touche au PC ----
    [StructLayout(LayoutKind.Sequential)] struct DERNIER { public uint Taille, Quand; }
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref DERNIER d);
    /// <summary>Secondes sans clavier ni souris.</summary>
    internal static int Inactif { get { var d = new DERNIER { Taille = 8 }; return GetLastInputInfo(ref d) ? (int)(unchecked((uint)Environment.TickCount - d.Quand) / 1000) : 0; } }
    static DispatcherTimer veille; static long depart; static DateTime ne; static bool range;
    /// <summary>Les essais raccourcissent l'attente.</summary>
    static readonly bool Vite = Environment.GetEnvironmentVariable("LIMPIDE_RELAIS") != null;
    /// <summary>
    /// WPF ne rend jamais tout ce qu'il a pris : après beaucoup de fenêtres, Limpide pèserait pour rien. Au bout de quelques minutes sans toucher au PC,
    /// il rend ses pages ; et s'il a vraiment grossi, il laisse sa place à un Limpide neuf, sans rien fermer d'autre.
    /// </summary>
    public static void Veiller(bool oui) {
      if (!oui) { veille?.Stop(); veille = null; return; } if (veille != null) return; ne = DateTime.UtcNow; depart = 0;
      veille = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(Vite ? 3 : 60) }; veille.Tick += (s, e) => Veille(); veille.Start();
    }
    static void Veille() {
      long ici; using (var p = Process.GetCurrentProcess()) ici = p.PrivateMemorySize64; var age = DateTime.UtcNow - ne; if (depart == 0) { if (age.TotalSeconds >= (Vite ? 8 : 60)) depart = ici; return; }
      int repos = Inactif; if (repos < (Vite ? 4 : 120)) { range = false; return; } if (!range) { range = true; Ranger(); }
      if (ici - depart < (Vite ? 8L : 30L) << 20 || repos < (Vite ? 6 : 240) || age.TotalMinutes < (Vite ? .4 : 20) || !Programme.PeutSeRelayer) return;
      Aspiration.Noter($"renouvellement : {ici >> 20} Mo, {depart >> 20} au départ"); Programme.Relayer();
    }

    /// <summary>Mémoire réservée par Limpide et son gardien.</summary>
    public static long Totale() {
      long n = 0; using (var moi = Process.GetCurrentProcess()) foreach (var p in Process.GetProcessesByName(moi.ProcessName)) using (p) try { if (p.SessionId == moi.SessionId) n += p.PrivateMemorySize64; } catch { }
      return n;
    }
  }
}
