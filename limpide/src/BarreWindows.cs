using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Limpide {
  /// <summary>Cache la barre des tâches, et garantit son retour même si Limpide plante.</summary>
  static class BarreWindows {
    static IntPtr Barre => Natif.FindWindow("Shell_TrayWnd", null);
    /// <summary>Celles des autres écrans.</summary>
    static IEnumerable<IntPtr> Autres() { for (var h = Natif.FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Shell_SecondaryTrayWnd", null); h != IntPtr.Zero; h = Natif.FindWindowEx(IntPtr.Zero, h, "Shell_SecondaryTrayWnd", null)) yield return h; }
    public static bool EstBarre(IntPtr h) { var c = Natif.Classe(h); return c == "Shell_TrayWnd" || c == "Shell_SecondaryTrayWnd"; }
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
      Cachee = true; Maintenir();
      // L'Explorateur applique le masquage automatique un peu après, et la remontre à ce moment-là.
      int n = 0; var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
      t.Tick += (s, e) => { Maintenir(); if (++n > 12 || !Cachee) t.Stop(); }; t.Start();
    }

    /// <summary>L'Explorateur la fait réapparaître (menu Démarrer, appli qui appelle) : Fenetres nous prévient aussitôt. Sur un écran sans barre ni Dock à nous, celle de Windows reste.</summary>
    public static void Maintenir() {
      if (!Cachee) return; if (!EnApercu && Natif.IsWindowVisible(Barre)) Natif.ShowWindow(Barre, 0);
      foreach (var h in Autres()) { bool vue = Natif.IsWindowVisible(h); if (Config.I.EcransTous == vue) Natif.ShowWindow(h, vue ? 0 : 8); }
    }

    public static void Montrer() { EnApercu = true; Natif.ShowWindow(Barre, 8); Natif.Touches(0x5B, 0x42); }   // Win+B : zone des icônes

    public static void Rendre() {
      Cachee = false; EnApercu = false;
      var b = Barre;
      if (Config.I.EtatBarre >= 0) {
        if (b == IntPtr.Zero) return;
        Etat(Config.I.EtatBarre); Config.I.EtatBarre = -1; Config.I.Ecrire();
      }
      if (b != IntPtr.Zero) Natif.ShowWindow(b, 8); foreach (var h in Autres()) Natif.ShowWindow(h, 8);
    }

    /// <summary>Lance un second Limpide, invisible, qui attend la fin du premier pour rendre la barre.</summary>
    public static void LancerGardien() {
      try { Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, "--gardien " + Process.GetCurrentProcess().Id) { UseShellExecute = false }); }
      catch (Exception e) { Journal.Note("gardien", e); }
    }

    /// <summary>Limpide vient de s'arrêter. C'est le gardien qui appelle, voir Entree.</summary>
    public static void Reparer() {
      for (int i = 0; i < 40; i++) { if (Programme.DejaOuvert()) return; System.Threading.Thread.Sleep(i < 4 || Programme.EnRelais ? 250 : 0); }      // relancé entre-temps (mise à jour, renouvellement) : il s'en occupe
      try { Repos.Reprendre(); } catch { }
      try { Aspiration.ToutRendre(); } catch { }
      Config.Oublier();
      if (Config.I.EtatBarre >= 0) Rendre();
    }
  }
}
