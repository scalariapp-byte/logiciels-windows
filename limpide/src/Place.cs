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
      Natif.SHAppBarMessage(3, ref d); essais = 0; Verifier(px);
    }
    int essais; System.Windows.Threading.DispatcherTimer t;
    /// <summary>L'Explorateur oublie parfois la demande quand il est occupé : on la refait, trois fois au plus.</summary>
    void Verifier(int px) {
      if (t == null) { t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) }; t.Tick += (s, e) => { t.Stop(); if (!pose || epaisseur <= 0 || essais >= 3) return; var m = ecran(); var i = new Natif.MONITORINFO { cbSize = Marshal.SizeOf(typeof(Natif.MONITORINFO)) }; if (!Natif.GetMonitorInfo(m.M, ref i)) return; int pris = bord == 1 ? i.rcWork.Top - i.rcMonitor.Top : i.rcMonitor.Bottom - i.rcWork.Bottom; if (pris > 0) return; int n = essais + 1; Aspiration.Noter((bord == 1 ? "barre" : "Dock") + " : place non tenue, demandée à nouveau"); Liberer(); Reserver(epaisseur); essais = n; }; }
      t.Stop(); t.Start();
    }
    /// <summary>Windows tient-il compte de notre barre du haut ?</summary>
    public static bool HautPris { get { var p = Marshal.AllocHGlobal(16); try { return !Natif.SystemParametersInfo(0x30, 0, p, 0) || Marshal.ReadInt32(p, 4) > 0; } finally { Marshal.FreeHGlobal(p); } } }
    public void Liberer() { t?.Stop(); if (!pose) return; var d = D(); Natif.SHAppBarMessage(1, ref d); pose = false; }
    public void Refaire() { pose = false; Reserver(epaisseur); }     // l'Explorateur a redémarré et nous a oubliés

    IntPtr Ecouter(IntPtr w, int m, IntPtr a, IntPtr b, ref bool traite) {
      if (m == 0x7E || m == 0x2E0) Programme.EcransChanges();       // écran branché, retiré, d'une autre taille ou d'une autre échelle
      return IntPtr.Zero;
    }
  }
}
