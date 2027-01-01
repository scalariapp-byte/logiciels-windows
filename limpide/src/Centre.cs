using System;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Limpide {
  /// <summary>Volume général de Windows.</summary>
  static class Son {
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerateur { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IEnum { [PreserveSig] int a(); [PreserveSig] int GetDefaultAudioEndpoint(int flux, int role, out IAppareil d); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IAppareil { [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IVolume {
      [PreserveSig] int a(); [PreserveSig] int b(); [PreserveSig] int c(); [PreserveSig] int d(); [PreserveSig] int Mettre(float v, IntPtr g); [PreserveSig] int e(); [PreserveSig] int Lire(out float v);
      [PreserveSig] int f(); [PreserveSig] int g(); [PreserveSig] int h(); [PreserveSig] int i(); [PreserveSig] int Couper([MarshalAs(UnmanagedType.Bool)] bool m, IntPtr g); [PreserveSig] int EstCoupe([MarshalAs(UnmanagedType.Bool)] out bool m);
    }
    static IVolume V() {
      try { if (((IEnum)new Enumerateur()).GetDefaultAudioEndpoint(0, 1, out var d) != 0) return null; var g = typeof(IVolume).GUID; return d.Activate(ref g, 23, IntPtr.Zero, out var o) == 0 ? (IVolume)o : null; } catch { return null; }
    }
    /// <summary>0 à 100, ou -1 sans carte son.</summary>
    public static double Niveau {
      get { var v = V(); if (v == null || v.Lire(out var n) != 0) return -1; v.EstCoupe(out var m); return m ? 0 : n * 100; }
      set { var v = V(); if (v == null) return; v.Mettre((float)Math.Max(0, Math.Min(1, value / 100)), IntPtr.Zero); v.Couper(value < .5, IntPtr.Zero); }
    }
  }

  /// <summary>Luminosité : écrans intégrés seulement, Windows ne la règle pas sur les moniteurs externes.</summary>
  static class Lumiere {
    public static int Lire() {
      try { using (var s = new ManagementObjectSearcher(@"root\wmi", "SELECT CurrentBrightness FROM WmiMonitorBrightness")) foreach (ManagementObject o in s.Get()) return (byte)o["CurrentBrightness"]; } catch { }
      return -1;
    }
    public static void Mettre(int v) {
      try { using (var s = new ManagementObjectSearcher(@"root\wmi", "SELECT * FROM WmiMonitorBrightnessMethods")) foreach (ManagementObject o in s.Get()) o.InvokeMethod("WmiSetBrightness", new object[] { 1u, (byte)v }); } catch { }
    }
  }

  /// <summary>Le centre de contrôle, en haut à droite.</summary>
  class Centre {
    readonly Window F = UI.Calque(false); DateTime ferme;
    public Centre() { F.Title = "Centre de contrôle"; F.Deactivated += (s, e) => Cacher(); F.KeyDown += (s, e) => { if (e.Key == System.Windows.Input.Key.Escape) Cacher(); }; }
    void Cacher() { ferme = DateTime.Now; F.Hide(); F.Content = null; Memoire.Alleger(); }
    public void Fermer() => F.Close();

    public static string TypeReseau() {
      try {
        var l = NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback && n.GetIPProperties().GatewayAddresses.Count > 0).ToList();
        return l.Any(n => n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211) ? "wifi" : l.Count > 0 ? "cable" : "coupe";
      } catch { return "coupe"; }
    }

    public void Basculer() {
      if (F.IsVisible || (DateTime.Now - ferme).TotalMilliseconds < 250) { if (F.IsVisible) Cacher(); return; }
      var s = new StackPanel { Width = 316 };
      int rang = 0;
      Button Tuile(string ic, string t, string d, bool on, Action a) {
        var i = UI.Icone(ic, 20, "Herite"); var x = new StackPanel { Margin = new Thickness(11, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center }; x.Children.Add(UI.Texte(t, 13, "Herite", true)); var de = UI.Texte(d, 11.5, "Herite"); de.Opacity = .7; x.Children.Add(de);
        var p = new StackPanel { Orientation = Orientation.Horizontal }; p.Children.Add(i); p.Children.Add(x);
        var b = UI.Bouton(p, a, on ? "ToucheClaire" : "Touche"); b.Height = 60; b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Padding = new Thickness(7, 0, 4, 0); b.Margin = new Thickness(2);
        Touche.SetOrigine(b, new Point(Toile.Coeur.X - 158 + rang % 2 * 158, Toile.Coeur.Y - 90 + rang / 2 * 64)); rang++; return b;
      }
      var g = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2 };
      var r = TypeReseau();
      g.Children.Add(Tuile(r, "Réseau", r == "wifi" ? "Wi-Fi" : r == "cable" ? "Câble" : "Hors ligne", r != "coupe", () => { Cacher(); Applis.Lancer(Reglage.Windows11 ? "ms-availablenetworks:" : "ms-settings:network"); }));
      g.Children.Add(Tuile("bluetooth", "Bluetooth", "Appareils", false, () => { Cacher(); Applis.Lancer("ms-settings:bluetooth"); }));
      bool sombre = Reglage.Sombre;
      g.Children.Add(Tuile("lune", "Mode sombre", sombre ? "Activé" : "Désactivé", sombre, () => { Programme.Sombre(!sombre); F.Hide(); ferme = DateTime.MinValue; Basculer(); }));
      g.Children.Add(Tuile("capture", "Capture", "Zone d'écran", false, () => { Cacher(); Natif.Touches(0x5B, 0x10, 0x53); }));
      g.Children.Add(Tuile("ecran", "Projeter", "Autre écran", false, () => { Cacher(); Natif.Touches(0x5B, 0x50); }));
      g.Children.Add(Tuile("fenetres", "Fenêtres", "Tout voir", false, () => { Cacher(); Natif.Touches(0x5B, 0x09); }));
      g.Children.Add(Tuile("tasse", "Rester éveillé", Eveil.Actif ? "Veille empêchée" : "Désactivé", Eveil.Actif, () => { Eveil.Mettre(!Eveil.Actif); F.Hide(); ferme = DateTime.MinValue; Basculer(); }));
      var act = Fenetres.Active; bool dev = Fenetres.Ouvertes.Any(x => x.H == act) && Fenetres.Devant(act);
      g.Children.Add(Tuile("epingle", "Toujours devant", Fenetres.Ouvertes.Any(x => x.H == act) ? (Fenetres.NomActif.Length > 15 ? Fenetres.NomActif.Substring(0, 14) + "…" : Fenetres.NomActif) : "Aucune fenêtre", dev, () => { Fenetres.Epingler(act); F.Hide(); ferme = DateTime.MinValue; Basculer(); }));
      g.Children.Add(Tuile("airplay", "AirPlay", AirPlay.Actif ? "Visible : " + (AirPlay.Nom.Length > 9 ? AirPlay.Nom.Substring(0, 8) + "…" : AirPlay.Nom) : "Désactivé", AirPlay.Actif, async () => {
        if (AirPlay.Actif) AirPlay.Arreter(); else if (AirPlay.Chemin() == null || !await AirPlay.Demarrer()) { Cacher(); Programme.OuvrirPrincipal("AirPlay"); return; }
        F.Hide(); ferme = DateTime.MinValue; Basculer(); }));
      if (Fonctions.Active("Envoi")) g.Children.Add(Tuile("envoi", "Envoi", "Téléphone et PC", false, () => { Cacher(); Fonctions.Ouvrir("Envoi"); }));
      if (Fonctions.Active("Captures")) g.Children.Add(Tuile("capture", "Capture", "Photo, texte, vidéo", false, async () => { Cacher(); await System.Threading.Tasks.Task.Delay(200); Captures.Viser(); }));
      if (Fonctions.Active("Fichiers")) g.Children.Add(Tuile("dossier", "Fichiers", "Ouvrir", false, () => { Cacher(); Programme.OuvrirFichiers(null, true); }));
      if (Fonctions.Active("Meteo")) g.Children.Add(Tuile("eclaircie", "Météo", Config.I.LaVille?.Nom ?? "Choisir la ville", false, () => { Cacher(); Programme.OuvrirMeteo(); }));
      s.Children.Add(g);

      void Glissiere(string ic, string nom, double v, Action<double> f) {
        var d = new DockPanel { Margin = new Thickness(10, 9, 12, 9) }; var i = UI.Icone(ic, 18); i.Margin = new Thickness(0, 0, 11, 0); d.Children.Add(i); d.Children.Add(UI.Curseur(0, 100, v, f, nom));
        var b = new Plaque { Ombre = 2, Margin = new Thickness(3), Child = d }.Arrondir(8); b.SetResourceReference(Border.BackgroundProperty, "Champ"); s.Children.Insert(s.Children.Count - (s.Children.Count > 1 && ic == "soleil" ? 1 : 0), b);
      }
      double vol = Son.Niveau;
      if (vol >= 0) Glissiere("son", "Volume", vol, v => Son.Niveau = v);
      var m = new System.Windows.Controls.Primitives.UniformGrid { Columns = 3, Margin = new Thickness(0, 3, 0, 0) };
      foreach (var t in new[] { ("precedent", "Morceau précédent", (byte)0xB1), ("pause", "Lecture ou pause", (byte)0xB3), ("suivant", "Morceau suivant", (byte)0xB0) }) { var b = UI.Bouton(UI.Icone(t.Item1, 18), () => Natif.Touches(t.Item3), "Touche"); b.Height = 44; b.Margin = new Thickness(2, 0, 2, 0); Touche.SetOrigine(b, new Point(Toile.Coeur.X - 158 + m.Children.Count * 105, Toile.Coeur.Y + 110)); b.ToolTip = t.Item2; m.Children.Add(b); }
      s.Children.Add(m);
      var fond = new Plaque { Ombre = 0, Padding = new Thickness(8), Child = s, BorderThickness = new Thickness(1), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(14, 4, 14, 20), Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 18, ShadowDepth = 4, Direction = 270, Opacity = .3 } };
      fond.Arrondir(13); fond.SetResourceReference(Border.BackgroundProperty, "Menu"); fond.SetResourceReference(Border.BorderBrushProperty, "Bord");
      F.Content = fond; F.Show();
      var e = UI.Ecran(); UI.Placer(F, e.Width - 364, Barre.Hauteur + 2, 364, 564);
      F.Activate();
      Task.Run(() => Lumiere.Lire()).ContinueWith(t => { if (t.Result >= 0 && F.Content == fond) { // écriture différée : WMI est lent, on n'envoie que la dernière valeur
        int but = t.Result; var d = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) }; d.Tick += (x, y) => { d.Stop(); int v = but; Task.Run(() => Lumiere.Mettre(v)); };
        Glissiere("soleil", "Luminosité", t.Result, v => { but = (int)v; d.Stop(); d.Start(); }); } }, TaskScheduler.FromCurrentSynchronizationContext());
    }
  }
}
