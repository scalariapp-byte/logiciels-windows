using System;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Limpide {
  /// <summary>Cache la barre des tâches, et garantit son retour même si Limpide plante.</summary>
  static class BarreWindows {
    static IntPtr Barre => Natif.FindWindow("Shell_TrayWnd", null);
    public static bool Cachee { get; private set; }
    public static bool EnApercu;

    static int Etat() { var d = Donnees(); return (int)Natif.SHAppBarMessage(4, ref d); }
    static void Etat(int v) { var d = Donnees(); d.lParam = (IntPtr)v; Natif.SHAppBarMessage(10, ref d); }
    static Natif.APPBARDATA Donnees() => new Natif.APPBARDATA { cbSize = Marshal.SizeOf(typeof(Natif.APPBARDATA)), hWnd = Barre };

    public static void Cacher() {
      var b = Barre;
      if (b == IntPtr.Zero) return;
      if (Config.I.EtatBarre < 0) { Config.I.EtatBarre = Etat(); Config.I.Ecrire(); }   // noté sur disque AVANT de toucher à quoi que ce soit
      Etat(1);                       // « masquage automatique » : libère la place réservée en bas
      Natif.ShowWindow(b, 0);
      Cachee = true;
      // L'Explorateur applique le masquage automatique un peu après, et la remontre à ce moment-là.
      int n = 0; var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
      t.Tick += (s, e) => { Maintenir(); if (++n > 12 || !Cachee) t.Stop(); }; t.Start();
    }

    /// <summary>L'Explorateur la fait parfois réapparaître (menu Démarrer, notification).</summary>
    public static void Maintenir() { if (Cachee && !EnApercu && Natif.IsWindowVisible(Barre)) Natif.ShowWindow(Barre, 0); }

    public static void Montrer() { EnApercu = true; Natif.ShowWindow(Barre, 8); Natif.Touches(0x5B, 0x42); }   // Win+B : zone des icônes

    public static void Rendre() {
      Cachee = false; EnApercu = false;
      var b = Barre;
      if (Config.I.EtatBarre >= 0) {
        if (b == IntPtr.Zero) return;
        Etat(Config.I.EtatBarre); Config.I.EtatBarre = -1; Config.I.Ecrire();
      }
      if (b != IntPtr.Zero) Natif.ShowWindow(b, 8);
    }

    /// <summary>Lance un second Limpide, invisible, qui attend la fin du premier pour rendre la barre.</summary>
    public static void LancerGardien() {
      try { Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, "--gardien " + Process.GetCurrentProcess().Id) { UseShellExecute = false }); }
      catch (Exception e) { Journal.Note("gardien", e); }
    }

    public static void Garder(int pid) {
      try { using (var p = Process.GetProcessById(pid)) p.WaitForExit(); } catch (ArgumentException) { }
      if (Programme.DejaOuvert()) return;      // Limpide a été relancé entre-temps (mise à jour) : il s'en occupe
      Config.Oublier();
      if (Config.I.EtatBarre >= 0) Rendre();
      Recalculer();
    }

    /// <summary>Après un plantage, Windows peut garder réservées les bandes de nos fenêtres disparues. Poser puis retirer une bande l'oblige à refaire le compte.</summary>
    static void Recalculer() {
      System.Threading.Thread.Sleep(600);
      using (var f = new System.Windows.Interop.HwndSource(new System.Windows.Interop.HwndSourceParameters("Limpide remise en place") { WindowStyle = unchecked((int)0x80000000), ExtendedWindowStyle = 0x80, Width = 1, Height = 1 }))
        foreach (var bord in new uint[] { 1, 3 }) {
          var d = new Natif.APPBARDATA { cbSize = Marshal.SizeOf(typeof(Natif.APPBARDATA)), hWnd = f.Handle, uEdge = bord, rc = Natif.EcranPrincipal(out _) };
          Natif.SHAppBarMessage(0, ref d);
          if (bord == 1) d.rc.Bottom = d.rc.Top + 1; else d.rc.Top = d.rc.Bottom - 1;
          Natif.SHAppBarMessage(3, ref d); Natif.SHAppBarMessage(1, ref d);
        }
    }
  }
}
