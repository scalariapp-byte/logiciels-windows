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
      ou = Moniteurs.Ici(); int ce = ++tour; Dessiner(); F.Show(); Placer(); F.Activate();
      // La lumière passe par un service lent de Windows : on montre la dernière valeur connue, puis la vraie.
      Task.Run(() => Lumiere.Lire()).ContinueWith(t => { if (t.Result == (int)lumiere || ce != tour || !F.IsVisible) return; lumiere = t.Result; Dessiner(); Placer(); }, TaskScheduler.FromCurrentSynchronizationContext());
    }
    void Placer() { var e = ou.Taille; double l = c.Width + 54, h = c.Height + 50, k = Math.Min(1, (e.Height - Barre.Hauteur - 10) / h); fond.LayoutTransform = k < 1 ? new ScaleTransform(k, k) : null; UI.Placer(F, ou, e.Width - l * k, Barre.Hauteur + 2, l * k, h * k); }

    void Poser(FrameworkElement e, double col, double y, double large, double haut) { e.Width = large * L + (large - 1) * E; e.Height = haut; Canvas.SetLeft(e, col * (L + E)); Canvas.SetTop(e, y); Touche.SetOrigine(e, new Point(Toile.Coeur.X - 170 + col * (L + E), Toile.Coeur.Y - 150 + y)); c.Children.Add(e); }
    static TextBlock Mot(string t, double taille, bool gras = false, double voile = 1) { var x = UI.Texte(t, taille, "Herite", gras); x.TextWrapping = TextWrapping.NoWrap; x.TextTrimming = TextTrimming.CharacterEllipsis; x.HorizontalAlignment = HorizontalAlignment.Center; x.Opacity = voile; return x; }
    Button Tuile(string ic, string nom, string detail, bool oui, Action a, double icone = 20) {
      var s = new StackPanel(); var i = UI.Icone(ic, icone, "Herite"); i.HorizontalAlignment = HorizontalAlignment.Center; s.Children.Add(i); var m = Mot(nom, 11); m.TextWrapping = TextWrapping.Wrap; m.TextAlignment = TextAlignment.Center; m.LineHeight = 13; m.Margin = new Thickness(2, 6, 2, 0); s.Children.Add(m);
      var b = UI.Bouton(s, a, oui ? "ToucheClaire" : "Touche"); b.Padding = new Thickness(0); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.ToolTip = string.IsNullOrEmpty(detail) ? nom : nom + " : " + detail; System.Windows.Automation.AutomationProperties.SetName(b, nom); return b;
    }
    Action Agir(Piece p) => async () => { if (p.Basculer == null) { Cacher(); p.Lancer?.Invoke(); return; } await p.Basculer(); if (!F.IsVisible) return; Dessiner(); Placer(); };

    void Dessiner() {
      c = new Canvas { Width = 4 * L + 3 * E }; var l = Disposition.De("centre").Select(Disposition.ParId).Where(p => p.Presente).ToList(); double y = 0; const double GRAND = 132;
      // En haut : le réseau, et ce qui joue
      var re = l.FirstOrDefault(p => p.Id == "reseau"); if (re != null) {
        l.Remove(re); var s = new StackPanel(); var d = new Grid { Width = 46, Height = 46, HorizontalAlignment = HorizontalAlignment.Center }; var o = new System.Windows.Shapes.Ellipse(); bool oui = re.Allume(); o.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, oui ? "Accent" : "Eteint"); d.Children.Add(o); d.Children.Add(UI.Icone(re.Dessin, 23, oui ? "SurAccent" : "Texte")); s.Children.Add(d);
        var t = Mot((Liaison.Type == "wifi" ? Wifi.Liste.FirstOrDefault(x => x.Relie)?.Nom : null) ?? re.Nom, 13, true); t.Margin = new Thickness(6, 11, 6, 0); s.Children.Add(t); s.Children.Add(Mot(re.Detail(), 11.5, false, .7)); var b = UI.Bouton(s, Agir(re), "Touche"); b.Padding = new Thickness(0); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; System.Windows.Automation.AutomationProperties.SetName(b, re.Nom); Poser(b, 0, y, 2, GRAND);
      }
      Musique(re == null ? 0 : 2, y, re == null ? 4 : 2, GRAND); y += GRAND + E;
      // Le son et la lumière, puis les boutons choisis autour
      int cols = 0; double vol = Son.Niveau; if (vol >= 0) Colonne("son", "Volume", vol, v => Son.Niveau = v, cols++, y);
      if (lumiere >= 0) { int but = (int)lumiere; var d = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) }; d.Tick += (x, z) => { d.Stop(); int v = but; Task.Run(() => Lumiere.Mettre(v)); }; Colonne("soleil", "Luminosité", lumiere, v => { lumiere = but = (int)v; d.Stop(); d.Start(); }, cols++, y); }       // on n'envoie que la dernière valeur
      int k = 0; double fin = cols > 0 ? y + 2 * H + E : y; for (int rang = 0; k < l.Count; rang++) { for (int col = rang < 2 ? cols : 0; col < 4 && k < l.Count; col++, k++) { var p = l[k]; double yy = y + rang * (H + E); Poser(Tuile(p.Dessin, p.Nom, p.Detail(), p.Allume(), Agir(p)), col, yy, 1, H); fin = Math.Max(fin, yy + H); } }
      y = fin + E + 4;
      // En bas : quitter le PC
      int n = 0; foreach (var (ic, nom, a) in new[] { ("cle", "Verrouiller", new Action(() => Natif.LockWorkStation())), ("lune", "Veille", () => Natif.SetSuspendState(false, false, false)), ("retour", "Redémarrer", () => Barre.Confirmer("Redémarrer le PC maintenant ?", "/r /t 0")), ("pouvoir", "Éteindre", () => Barre.Confirmer("Éteindre le PC maintenant ?", "/s /t 0")) }) Poser(Tuile(ic, nom, "", false, () => { Cacher(); a(); }, 16), n++, y, 1, 54);
      y += 54 + E; var choix = UI.Bouton("Choisir les boutons", () => { Cacher(); Programme.OuvrirPrincipal("Disposition"); }, "Nav"); choix.Padding = new Thickness(0); choix.FontSize = 12; choix.HorizontalContentAlignment = HorizontalAlignment.Center; Poser(choix, 1, y, 2, 28); c.Height = y + 28;
      var ancre = new Thickness(14, 4, 14, 20); fond = (Plaque)Volet.Fond(c); fond.Padding = new Thickness(13, 13, 13, 7); fond.Margin = ancre; fond.HorizontalAlignment = HorizontalAlignment.Right; F.Content = fond;
    }
    /// <summary>La tuile de la musique : le morceau en cours s'il y en a un, et trois boutons qui marchent avec toutes les applis.</summary>
    void Musique(double col, double y, double large, double haut) {
      int ce = tour; var g = new DockPanel { Margin = new Thickness(8, 12, 8, 6) }; var rg = new System.Windows.Controls.Primitives.UniformGrid { Columns = 3 }; DockPanel.SetDock(rg, Dock.Bottom); g.Children.Add(rg); var titre = Mot("Musique", 13, true); titre.SetResourceReference(TextBlock.ForegroundProperty, "Texte"); var artiste = Mot("Rien en lecture", 11.5); artiste.SetResourceReference(TextBlock.ForegroundProperty, "Gris"); var s = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; var i = UI.Icone("son", 20, "Gris"); i.Margin = new Thickness(0, 0, 0, 7); s.Children.Add(i); s.Children.Add(titre); s.Children.Add(artiste); g.Children.Add(s);
      foreach (var t in new[] { ("precedent", "Morceau précédent", (byte)0xB1), ("pause", "Lecture ou pause", (byte)0xB3), ("suivant", "Morceau suivant", (byte)0xB0) }) { var b = UI.Bouton(UI.Icone(t.Item1, 17, "Herite"), () => { Natif.Touches(t.Item3); Lire(600); }, "Nav"); b.Height = 34; b.Padding = new Thickness(0); b.HorizontalContentAlignment = HorizontalAlignment.Center; b.ToolTip = t.Item2; System.Windows.Automation.AutomationProperties.SetName(b, t.Item2); rg.Children.Add(b); }
      var f = new Plaque { Ombre = 0, Child = g }.Arrondir(10); f.CornerRadius = new CornerRadius(17 * Math.Max(.45, Theme.Actuel.Arrondi)); f.SetResourceReference(Border.BackgroundProperty, "Champ"); Poser(f, col, y, large, haut); Lire(0);
      async void Lire(int ms) { try { if (ms > 0) await Task.Delay(ms); var m = await Morceau.Lire(); if (ce != tour || F.Content == null) return; titre.Text = m?.titre ?? "Musique"; artiste.Text = m == null ? "Rien en lecture" : m.Value.artiste; } catch (Exception e) { if (ms == 0 && !dit) { dit = true; Journal.Note("musique", e); } } }
    }
    static bool dit;
    /// <summary>Une colonne qu'on remplit d'un geste, du bas vers le haut.</summary>
    void Colonne(string ic, string nom, double v, Action<double> f, int col, double y) {
      double haut = 2 * H + E, coin = 22 * Math.Max(.4, Theme.Actuel.Arrondi); var g = new Grid { Clip = new RectangleGeometry(new Rect(0, 0, L, haut), coin, coin) };
      var clair = UI.Icone(ic, 21, "Texte"); var sombre = UI.Icone(ic, 21, "Fond"); var nb = UI.Texte("", 11, "Texte", true); nb.IsHitTestVisible = false; nb.HorizontalAlignment = HorizontalAlignment.Center; nb.VerticalAlignment = VerticalAlignment.Top; nb.Margin = new Thickness(0, 10, 0, 0);
      foreach (var i in new[] { clair, sombre }) { i.IsHitTestVisible = false; i.VerticalAlignment = VerticalAlignment.Bottom; i.Margin = new Thickness(0, 0, 0, 14); }
      void Dire(double x) { nb.Text = Math.Round(x) + " %"; nb.SetResourceReference(TextBlock.ForegroundProperty, x > 88 ? "Fond" : "Texte"); clair.Visibility = x < 18 ? Visibility.Visible : Visibility.Hidden; sombre.Visibility = x < 18 ? Visibility.Hidden : Visibility.Visible; }
      var s = UI.Curseur(0, 100, v, x => { Dire(x); f(x); }, nom); s.SetResourceReference(FrameworkElement.StyleProperty, "Colonne"); s.Height = haut; Dire(v);
      void Suivre(System.Windows.Input.MouseEventArgs e) => s.Value = Math.Max(0, Math.Min(100, 100 * (1 - e.GetPosition(s).Y / s.ActualHeight)));
      s.PreviewMouseLeftButtonDown += (o, e) => { s.Focus(); s.CaptureMouse(); Suivre(e); e.Handled = true; }; s.PreviewMouseMove += (o, e) => { if (s.IsMouseCaptured) Suivre(e); }; s.PreviewMouseLeftButtonUp += (o, e) => { if (s.IsMouseCaptured) { s.ReleaseMouseCapture(); e.Handled = true; } }; s.PreviewMouseWheel += (o, e) => { s.Value += e.Delta / 24.0; e.Handled = true; };
      g.Children.Add(s); g.Children.Add(nb); g.Children.Add(clair); g.Children.Add(sombre); Poser(g, col, y, 1, haut);
    }
  }
}
