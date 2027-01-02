using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Limpide {
  /// <summary>Réserve une bande en haut ou en bas de l'écran : les fenêtres agrandies s'arrêtent à son bord.</summary>
  class Place {
    readonly IntPtr h; readonly uint bord; readonly Func<Moniteur> ecran; bool pose; double epaisseur;
    static readonly uint Message = Natif.RegisterWindowMessage("LimpidePlace");

    public Place(Window w, bool haut, Func<Moniteur> ecran) { this.ecran = ecran; h = UI.Poignee(w); bord = haut ? 1u : 3u; HwndSource.FromHwnd(h).AddHook(Ecouter); }
    Natif.APPBARDATA D() => new Natif.APPBARDATA { cbSize = Marshal.SizeOf(typeof(Natif.APPBARDATA)), hWnd = h, uCallbackMessage = Message, uEdge = bord };

    public void Reserver(double e) {
      epaisseur = e;
      if (e <= 0) { Liberer(); return; }
      var d = D();
      if (!pose) { Natif.SHAppBarMessage(0, ref d); pose = true; }
      var m = ecran(); var r = m.R; int px = (int)Math.Round(e * m.K);
      if (bord == 1) r.Bottom = r.Top + px; else r.Top = r.Bottom - px;
      d.rc = r;
      if (!sourd) Natif.SHAppBarMessage(3, ref d); essais = 0; Verifier(px);
    }
    static readonly bool sourd = Environment.GetEnvironmentVariable("LIMPIDE_ESSAI") == "sourd";       // pour les essais : l'Explorateur n'entend rien
    int essais; bool forcee; System.Windows.Threading.DispatcherTimer t;
    /// <summary>L'Explorateur ignore parfois la demande quand il est occupé : on la refait, puis on fixe la zone nous-mêmes.</summary>
    void Verifier(int px) {
      t?.Stop(); t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) }; t.Tick += (s, e) => {
        t.Stop(); if (!pose || epaisseur <= 0 || essais >= 9 || !Lire(out var i)) return; if ((bord == 1 ? i.rcWork.Top - i.rcMonitor.Top : i.rcMonitor.Bottom - i.rcWork.Bottom) > 0) return;
        int n = essais + 1; if (n == 1) { Liberer(); Reserver(epaisseur); } else { Fixer(i.rcWork, bord == 1 ? i.rcMonitor.Top + px : i.rcMonitor.Bottom - px); forcee = true; t.Start(); }
        essais = n; Aspiration.Noter((bord == 1 ? "barre" : "Dock") + (n == 1 ? " : place non tenue, demandée à nouveau" : " : place fixée par nous"));
      }; t.Start();
    }
    bool Lire(out Natif.MONITORINFO i) { i = new Natif.MONITORINFO { cbSize = Marshal.SizeOf(typeof(Natif.MONITORINFO)) }; return Natif.GetMonitorInfo(ecran().M, ref i); }
    void Fixer(Natif.RECT r, int ou) { if (bord == 1) r.Top = ou; else r.Bottom = ou; var p = Marshal.AllocHGlobal(16); try { Marshal.StructureToPtr(r, p, false); bool ok = Natif.SystemParametersInfo(0x2F, 0, p, 2); string V() => Lire(out var x) ? x.rcWork.Left + "," + x.rcWork.Top + "," + x.rcWork.Right + "," + x.rcWork.Bottom : "?"; Aspiration.Noter("place " + DateTime.Now.ToString("ss.fff") + " bord " + bord + " voulu " + r.Left + "," + r.Top + "," + r.Right + "," + r.Bottom + " : " + ok + ", lu " + V()); foreach (var ms in new[] { 20, 100, 400, 1000 }) { var q = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) }; q.Tick += (a, b) => { q.Stop(); Aspiration.Noter("place   " + DateTime.Now.ToString("ss.fff") + " lu " + V()); }; q.Start(); } } finally { Marshal.FreeHGlobal(p); } }
    /// <summary>Windows tient-il compte de notre barre du haut ?</summary>
    public static bool HautPris { get { var p = Marshal.AllocHGlobal(16); try { return !Natif.SystemParametersInfo(0x30, 0, p, 0) || Marshal.ReadInt32(p, 4) > 0; } finally { Marshal.FreeHGlobal(p); } } }
    public void Liberer() { t?.Stop(); if (!pose) return; var d = D(); Natif.SHAppBarMessage(1, ref d); pose = false; if (forcee) { forcee = false; if (Lire(out var i)) Fixer(i.rcWork, bord == 1 ? i.rcMonitor.Top : i.rcMonitor.Bottom); } }
    public void Refaire() { pose = false; Reserver(epaisseur); }     // l'Explorateur a redémarré et nous a oubliés

    IntPtr Ecouter(IntPtr w, int m, IntPtr a, IntPtr b, ref bool traite) {
      if (m == 0x7E || m == 0x2E0) Programme.EcransChanges();       // écran branché, retiré, d'une autre taille ou d'une autre échelle
      return IntPtr.Zero;
    }
  }
}
