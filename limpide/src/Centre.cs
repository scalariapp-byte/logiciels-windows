using System;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Limpide {
  /// <summary>Volume général de Windows.</summary>
  static class Son {
    
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IEnum { [PreserveSig] int a(); [PreserveSig] int GetDefaultAudioEndpoint(int flux, int role, out IAppareil d); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IAppareil { [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IVolume {
      [PreserveSig] int a(); [PreserveSig] int b(); [PreserveSig] int c(); [PreserveSig] int d(); [PreserveSig] int Mettre(float v, IntPtr g); [PreserveSig] int e(); [PreserveSig] int Lire(out float v);
      [PreserveSig] int f(); [PreserveSig] int g(); [PreserveSig] int h(); [PreserveSig] int i(); [PreserveSig] int Couper([MarshalAs(UnmanagedType.Bool)] bool m, IntPtr g); [PreserveSig] int EstCoupe([MarshalAs(UnmanagedType.Bool)] out bool m);
    }
    static IVolume V() {
      try { if (((IEnum)Sons.Appareils()).GetDefaultAudioEndpoint(0, 1, out var d) != 0) return null; var g = typeof(IVolume).GUID; return d.Activate(ref g, 23, IntPtr.Zero, out var o) == 0 ? (IVolume)o : null; } catch { return null; }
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
    public Centre() { F.Title = "Centre de contrôle"; UI.Ailleurs(F, Cacher); F.KeyDown += (s, e) => { if (e.Key == System.Windows.Input.Key.Escape) Cacher(); }; }
    void Cacher() { tour++; ferme = DateTime.Now; F.Hide(); F.Content = null; Memoire.Alleger(); }
    public void Fermer() => F.Close();

    public static string TypeReseau() => Liaison.Type;

    const double L = 80, H = 76, E = 8; static double lumiere = -1; Canvas c; Plaque fond; Moniteur ou; int tour;
    public void Basculer() {
      if (F.IsVisible || (DateTime.Now - ferme).TotalMilliseconds < 250) { if (F.IsVisible) Cacher(); return; }
      ou = Moniteurs.Ici(); int ce = ++tour; Dessiner(); F.Show(); Placer(); F.Activate(); Ecouter(ce);
      // La lumière passe par un service lent de Windows : on montre la dernière valeur connue, puis la vraie.
      Task.Run(() => Lumiere.Lire()).ContinueWith(t => { if (t.Result == (int)lumiere || ce != tour || !F.IsVisible) return; lumiere = t.Result; Dessiner(); Placer(); }, TaskScheduler.FromCurrentSynchronizationContext());
    }
    void Placer() { var e = ou.Taille; double l = c.Width + 54, h = c.Height + 50, k = Math.Min(1, (e.Height - Barre.Hauteur - 10) / h); fond.LayoutTransform = k < 1 ? new ScaleTransform(k, k) : null; UI.Placer(F, ou, e.Width - l * k, Barre.Hauteur + 2, l * k, h * k); }

    void Poser(FrameworkElement e, double col, double y, double large, double haut) { e.Width = large * L + (large - 1) * E; e.Height = haut; Canvas.SetLeft(e, col * (L + E)); Canvas.SetTop(e, y); Touche.SetOrigine(e, new Point(Toile.Coeur.X - 170 + col * (L + E), Toile.Coeur.Y - 150 + y)); c.Children.Add(e); }
    static TextBlock Mot(string t, double taille, bool gras = false, double voile = 1) { var x = UI.Texte(t, taille, "Herite", gras); x.TextWrapping = TextWrapping.NoWrap; x.TextTrimming = TextTrimming.CharacterEllipsis; x.HorizontalAlignment = HorizontalAlignment.Center; x.Opacity = voile; return x; }
    Action Agir(Piece p) => async () => { if (p.Basculer == null) { Cacher(); p.Lancer?.Invoke(); return; } await p.Basculer(); if (!F.IsVisible) return; Dessiner(); Placer(); };

    /// <summary>Un grand bouton : une pastille de couleur quand c'est allumé, le nom et l'état à côté.</summary>
    Button Large(Piece p, string nom) {
      bool oui = p.Allume(); var g = new DockPanel(); var i = new Pastille(p.Dessin, 38, true, oui ? null : Gris) { Margin = new Thickness(0, 0, 10, 0) }; g.Children.Add(i); var s = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; foreach (var t in new[] { Mot(nom, 13, true), Mot(p.Detail(), 11.5, false, .7) }) { t.HorizontalAlignment = HorizontalAlignment.Left; s.Children.Add(t); } g.Children.Add(s);
      var b = UI.Bouton(g, Agir(p), "Touche"); b.Padding = new Thickness(11, 0, 6, 0); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; System.Windows.Automation.AutomationProperties.SetName(b, p.Nom); return b;
    }
    static readonly Brush Gris = Theme.Uni("#7A8296");
    Button Rond(Piece p) { bool oui = p.Allume(); var s = new StackPanel(); var i = new Pastille(p.Dessin, 42, true, p.Basculer == null || oui ? null : Gris) { HorizontalAlignment = HorizontalAlignment.Center }; s.Children.Add(i); var m = Mot(p.Nom, 11); m.Margin = new Thickness(0, 6, 0, 0); s.Children.Add(m); var b = UI.Bouton(s, Agir(p), "Nav"); b.Padding = new Thickness(0); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.ToolTip = p.Nom + " : " + p.Detail(); System.Windows.Automation.AutomationProperties.SetName(b, p.Nom); return b; }
    /// <summary>Un réglage qu'on glisse, sur toute la largeur.</summary>
    void Barre_(string ic, string nom, double v, Action<double> f, double y) {
      var d = new DockPanel { Margin = new Thickness(11, 0, 14, 0) }; var i = new Pastille(ic, 30, true) { Margin = new Thickness(0, 0, 10, 0) }; d.Children.Add(i); var n = Mot(Math.Round(v) + " %", 12, true); n.SetResourceReference(TextBlock.ForegroundProperty, "Texte"); n.Width = 40; n.TextAlignment = TextAlignment.Right; DockPanel.SetDock(n, Dock.Right); d.Children.Add(n);
      var c = UI.Curseur(0, 100, v, x => { n.Text = Math.Round(x) + " %"; f(x); }, nom); c.VerticalAlignment = VerticalAlignment.Center; c.PreviewMouseWheel += (o, e) => { c.Value += e.Delta / 24.0; e.Handled = true; }; d.Children.Add(c); var r = new Plaque { Ombre = 0, Child = d }.Arrondir(10); r.CornerRadius = new CornerRadius(16 * Math.Max(.45, Theme.Actuel.Arrondi)); r.SetResourceReference(Border.BackgroundProperty, "Champ"); Poser(r, 0, y, 4, 50);
    }
    /// <summary>Premier appui : on arme, et les autres choix apparaissent à côté. Second appui sur le même bouton : le PC s'éteint. Il se désarme tout seul.</summary>
    DockPanel Fin(Func<string, string, Action, Button> B, UIElement reste) {
      var d = new DockPanel(); var autres = new StackPanel { Orientation = Orientation.Horizontal, Visibility = Visibility.Collapsed }; bool arme = false; Button fin = null; var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
      void Mettre(bool oui) { arme = oui; t.Stop(); if (oui) t.Start(); autres.Visibility = oui ? Visibility.Visible : Visibility.Collapsed; reste.Visibility = oui ? Visibility.Collapsed : Visibility.Visible; fin.SetResourceReference(FrameworkElement.StyleProperty, oui ? "ToucheClaire" : "Nav"); ((TextBlock)((StackPanel)fin.Content).Children[1]).Text = oui ? "Appuie encore" : "Éteindre"; System.Windows.Automation.AutomationProperties.SetHelpText(fin, oui ? "Un second appui éteint le PC" : ""); }
      fin = B("pouvoir", "Éteindre", () => { if (!arme) { Mettre(true); return; } Mettre(false); Cacher(); Barre.Couper("/s /t 0"); }); t.Tick += (o, e) => Mettre(false); fin.Unloaded += (o, e) => t.Stop(); DockPanel.SetDock(fin, Dock.Right); d.Children.Add(fin);
      foreach (var (ic, n, a) in new[] { ("epingle", "Verrouiller", (Action)(() => Natif.LockWorkStation())), ("lune", "Veille", () => Natif.SetSuspendState(false, false, false)), ("retour", "Redémarrer", () => Barre.Confirmer("Redémarrer le PC maintenant ?", "/r /t 0")) }) { var b = B(ic, n, () => { Cacher(); a(); }); b.Content = n; b.FontSize = 12.5; b.Padding = new Thickness(8, 0, 8, 0); autres.Children.Add(b); }
      d.Children.Add(autres); d.Children.Add(reste); return d;
    }
    static (string titre, string artiste)? morceau;
    void Dessiner() {
      c = new Canvas { Width = 4 * L + 3 * E }; var l = Disposition.De("centre").Select(Disposition.ParId).Where(p => p.Presente).ToList(); double y = 0;
      // Internet et Bluetooth, le son et la lumière : ce dont on se sert tous les jours
      var grands = l.Where(p => p.Id == "reseau" || p.Id == "bluetooth").ToList(); for (int i = 0; i < grands.Count; i++) { var p = grands[i]; l.Remove(p); Poser(Large(p, (p.Id == "reseau" && Liaison.Type == "wifi" ? Wifi.Liste.FirstOrDefault(x => x.Relie)?.Nom : null) ?? p.Nom), i * 2, y, grands.Count == 1 ? 4 : 2, 60); } if (grands.Count > 0) y += 60 + E;
      double vol = Son.Niveau; if (vol >= 0) { Barre_("son", "Volume", vol, v => Son.Niveau = v, y); y += 50 + E; }
      if (lumiere >= 0) { int but = (int)lumiere; var d = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) }; d.Tick += (x, z) => { d.Stop(); int v = but; Task.Run(() => Lumiere.Mettre(v)); }; Barre_("soleil", "Luminosité", lumiere, v => { lumiere = but = (int)v; d.Stop(); d.Start(); }, y); y += 50 + E; }       // on n'envoie que la dernière valeur
      if (morceau != null) { Musique(0, y, 4, 92); y += 92 + E; }       // seulement quand quelque chose joue
      if (l.Count > 0) { y += 4; for (int k = 0; k < l.Count; k++) Poser(Rond(l[k]), k % 4, y + k / 4 * (H + E), 1, H); y += (l.Count + 3) / 4 * (H + E); }
      // En bas, une seule ligne
      var bas = new DockPanel(); Button B(string ic, string nom, Action a) { var d = new StackPanel { Orientation = Orientation.Horizontal }; d.Children.Add(UI.Icone(ic, 16, "Herite")); var t = Mot(nom, 12.5); t.Margin = new Thickness(7, 0, 0, 0); d.Children.Add(t); var b = UI.Bouton(d, a, "Nav"); b.Height = 34; b.Padding = new Thickness(10, 0, 10, 0); System.Windows.Automation.AutomationProperties.SetName(b, nom); return b; }
      bas.Children.Add(B("reglages", "Paramètres", () => { Cacher(); Programme.OuvrirParametres(); })); var ch = B("crayon", "Modifier", () => { Cacher(); Programme.OuvrirPrincipal("Disposition"); }); ch.HorizontalAlignment = HorizontalAlignment.Left; bas.Children.Add(ch); Poser(Fin(B, bas), 0, y, 4, 34); c.Height = y + 34;
      var ancre = new Thickness(14, 4, 14, 20); fond = (Plaque)Volet.Fond(c); fond.Padding = new Thickness(13, 13, 13, 9); fond.Margin = ancre; fond.HorizontalAlignment = HorizontalAlignment.Right; F.Content = fond;
    }
    /// <summary>La musique vient d'un service de Windows : on regarde après l'ouverture, et on n'ajoute la tuile que si ça joue.</summary>
    async void Ecouter(int ce) { try { var m = await Morceau.Lire(); if (ce != tour || !F.IsVisible) return; bool avant = morceau != null; morceau = m == null ? ((string, string)?)null : (m.Value.titre, m.Value.artiste); if (avant != (m != null)) { Dessiner(); Placer(); } } catch (Exception e) { if (!dit) { dit = true; Journal.Note("musique", e); } } }
    /// <summary>La tuile de la musique : le morceau en cours s'il y en a un, et trois boutons qui marchent avec toutes les applis.</summary>
    void Musique(double col, double y, double large, double haut) {
      int ce = tour; var g = new DockPanel { Margin = new Thickness(8, 7, 8, 3) }; var rg = new System.Windows.Controls.Primitives.UniformGrid { Columns = 3 }; DockPanel.SetDock(rg, Dock.Bottom); g.Children.Add(rg); var titre = Mot("Musique", 13, true); titre.SetResourceReference(TextBlock.ForegroundProperty, "Texte"); var artiste = Mot("Rien en lecture", 11.5); artiste.SetResourceReference(TextBlock.ForegroundProperty, "Gris"); var s = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; s.Children.Add(titre); s.Children.Add(artiste); g.Children.Add(s);
      foreach (var t in new[] { ("precedent", "Morceau précédent", (byte)0xB1), ("pause", "Lecture ou pause", (byte)0xB3), ("suivant", "Morceau suivant", (byte)0xB0) }) { var b = UI.Bouton(UI.Icone(t.Item1, 17, "Herite"), () => { Natif.Touches(t.Item3); Lire(600); }, "Nav"); b.Height = 34; b.Padding = new Thickness(0); b.HorizontalContentAlignment = HorizontalAlignment.Center; b.ToolTip = t.Item2; System.Windows.Automation.AutomationProperties.SetName(b, t.Item2); rg.Children.Add(b); }
      var f = new Plaque { Ombre = 0, Child = g }.Arrondir(10); f.CornerRadius = new CornerRadius(17 * Math.Max(.45, Theme.Actuel.Arrondi)); f.SetResourceReference(Border.BackgroundProperty, "Champ"); Poser(f, col, y, large, haut); Lire(0);
      async void Lire(int ms) { try { if (ms > 0) await Task.Delay(ms); var m = await Morceau.Lire(); if (ce != tour || F.Content == null) return; titre.Text = m?.titre ?? "Musique"; artiste.Text = m == null ? "Rien en lecture" : m.Value.artiste; } catch (Exception e) { if (ms == 0 && !dit) { dit = true; Journal.Note("musique", e); } } }
    }
    static bool dit;
  }
}
