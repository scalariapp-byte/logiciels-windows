using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Limpide {
  /// <summary>Réserve une bande en haut ou en bas de l'écran : les fenêtres agrandies s'arrêtent à son bord.</summary>
  class Place {
    readonly IntPtr h; readonly uint bord; bool pose; double epaisseur;
    static readonly uint Message = Natif.RegisterWindowMessage("LimpidePlace");
    public event Action Bouge;

    public Place(Window w, bool haut) { h = UI.Poignee(w); bord = haut ? 1u : 3u; HwndSource.FromHwnd(h).AddHook(Ecouter); }
    Natif.APPBARDATA D() => new Natif.APPBARDATA { cbSize = Marshal.SizeOf(typeof(Natif.APPBARDATA)), hWnd = h, uCallbackMessage = Message, uEdge = bord };

    public void Reserver(double e) {
      epaisseur = e;
      if (e <= 0) { Liberer(); return; }
      var d = D();
      if (!pose) { Natif.SHAppBarMessage(0, ref d); pose = true; }
      var r = Natif.EcranPrincipal(out var k); int px = (int)Math.Round(e * k);
      if (bord == 1) r.Bottom = r.Top + px; else r.Top = r.Bottom - px;
      d.rc = r;
      Natif.SHAppBarMessage(3, ref d);
    }
    public void Liberer() { if (!pose) return; var d = D(); Natif.SHAppBarMessage(1, ref d); pose = false; }
    public void Refaire() { pose = false; Reserver(epaisseur); }     // l'Explorateur a redémarré et nous a oubliés

    IntPtr Ecouter(IntPtr w, int m, IntPtr a, IntPtr b, ref bool traite) {
      if (m == 0x7E || m == 0x2E0) Application.Current.Dispatcher.BeginInvoke(new Action(() => { Reserver(epaisseur); Bouge?.Invoke(); }));   // résolution ou échelle changée
      return IntPtr.Zero;
    }
  }
}
