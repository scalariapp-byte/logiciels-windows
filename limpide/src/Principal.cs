using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Shell;

namespace Limpide {
  /// <summary>La fenêtre de Limpide : accueil, bureau, nettoyage, démarrage, réglages, retour arrière.</summary>
  class Principal : Window {
    readonly StackPanel menu = new StackPanel { Margin = new Thickness(10, 14, 10, 0) }; readonly ScrollViewer vue = Glisse.Poser(new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }); readonly List<(Button b, int[] pages)> onglets = new List<(Button, int[])>(); int page;
    static readonly (string nom, string ic)[] Pages = { ("Accueil", "accueil"), ("Bureau", "dock"), ("Gestes", "main"), ("Fonctionnalités", "grille"), ("Disposition", "centre"), ("Fenêtres", "fenetres"), ("Thèmes", "palette"), ("Recopie", "recopie"), ("Problèmes", "sante"), ("Alléger", "plume"), ("Nettoyage", "balai"), ("Mises à jour", "maj"), ("Démarrage", "eclair"), ("Windows", "reglages"), ("Avancé", "bouclier"), ("Revenir en arrière", "retour"), ("Masquer", "cacher"), ("Pilotes", "puce") };

    /// <summary>Le menu, court. Une entrée qui réunit plusieurs pages les montre en onglets.</summary>
    static readonly (string nom, string ic, string[] pages)[] Groupes = { ("Accueil", "accueil", new[] { "Accueil" }), ("Bureau", "dock", new[] { "Bureau", "Disposition", "Fenêtres", "Masquer", "Gestes" }), ("Fonctionnalités", "grille", new[] { "Fonctionnalités" }), ("Thèmes", "palette", new[] { "Thèmes" }), ("Recopie", "recopie", new[] { "Recopie" }), ("Entretien", "sante", new[] { "Problèmes", "Nettoyage", "Mises à jour", "Pilotes" }), ("Accélérer", "eclair", new[] { "Alléger", "Démarrage", "Windows", "Avancé" }), ("Revenir en arrière", "retour", new[] { "Revenir en arrière" }) };
    public static string Nom(int n) => Pages[n].nom;
    public static int Rang(string nom) => Array.FindIndex(Pages, p => p.nom == nom);

    /// <summary>Ce que chaque appli seule montre de cette fenêtre.</summary>
    static readonly string[] Entretien = { "Accueil", "Problèmes", "Alléger", "Nettoyage", "Mises à jour", "Pilotes", "Démarrage", "Windows", "Avancé", "Revenir en arrière" };
    static bool Montre(int i) => Programme.Seul == "Entretien" ? Entretien.Contains(Pages[i].nom) : Programme.Seul != "Recopie" || Pages[i].nom == "Recopie";
    static string Dit(string nom) => Programme.Seul != null && nom == "Accueil" ? "Vue d'ensemble" : nom;

    /// <summary>Dans Limpide, tout est dans une seule fenêtre : celle des Paramètres. Celle-ci ne se montre pas, elle lui prête ses pages.</summary>
    readonly Parametres hote; Window Moi => hote ?? (Window)this;
    internal Principal(Parametres hote) { this.hote = hote; vue = hote.Cadre; }
    internal void Remplir(string nom, StackPanel s) => Contenus[Rang(nom)](s);
    Action<StackPanel>[] Contenus => new Action<StackPanel>[] { Accueil, Bureau, LesGestes, Fonctions.Page, x => Disposition.Page(x, Rafraichir), x => Places.Page(x, Rafraichir), Themes, LeAirPlay, LesProblemes, Alleger, Menage, Logiciels, Lancements, Options, x => Avances(x, Rafraichir), Retour, x => Masquees.Page(x, Rafraichir), LesPilotes };
    public Principal() {
      Title = Programme.Seul ?? "Limpide"; Width = 980; Height = 740; MinWidth = 760; MinHeight = 560; WindowStartupLocation = WindowStartupLocation.CenterScreen; FontFamily = UI.Police; FontSize = 13; UseLayoutRounding = true; Icon = Programme.Logo;
      SetResourceReference(BackgroundProperty, "Fond"); SetResourceReference(ForegroundProperty, "Texte");
      WindowStyle = WindowStyle.None;
      WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 44, CornerRadius = new CornerRadius(0), GlassFrameThickness = new Thickness(0, 0, 0, 1), ResizeBorderThickness = new Thickness(6), UseAeroCaptionButtons = false });
      UI.Coins(this);
      var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(226) }); g.ColumnDefinitions.Add(new ColumnDefinition());
      UI.Borner(this); StateChanged += (s, e) => g.Margin = new Thickness(WindowState == WindowState.Maximized ? 7 : 0);
      var flanc = new Border(); flanc.SetResourceReference(Border.BackgroundProperty, "Flanc");
      var f = new DockPanel { LastChildFill = false }; var feux = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(14, 15, 0, 0) };
      foreach (var b in Feux(this)) feux.Children.Add(b); if (Programme.Seul != null) { var pa = Theme.Petit(); pa.Width = pa.Height = 26; pa.Margin = new Thickness(8, 0, 0, 0); feux.Children.Add(pa); }
      f.LastChildFill = true; DockPanel.SetDock(feux, Dock.Top); f.Children.Add(feux); f.Children.Add(new ScrollViewer { Content = menu, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }); flanc.Child = f; g.Children.Add(flanc);
      for (int i = 0; i < Groupes.Length; i++) {
        var (nom, ic, pages) = Groupes[i]; var siennes = pages.Select(Rang).Where(Montre).ToArray(); if (siennes.Length == 0) continue; var l = new StackPanel { Orientation = Orientation.Horizontal }; l.Children.Add(UI.Icone(ic, 19, "Herite")); var t = UI.Texte(Dit(nom), 13.5, "Herite"); t.Margin = new Thickness(10, 0, 0, 0); l.Children.Add(t);
        var b = UI.Bouton(l, () => Aller(siennes[0])); b.Height = 41; Touche.SetOrigine(b, new Point(Toile.Coeur.X - 150, Toile.Coeur.Y - 142 + i * 43)); b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Padding = new Thickness(8, 0, 8, 0); b.Margin = new Thickness(0, 0, 0, 2); System.Windows.Automation.AutomationProperties.SetName(b, nom); onglets.Add((b, siennes)); menu.Children.Add(b);
      }
      var toile = Toile.Fondue(1, 0, .5, 1.25, .5); Grid.SetColumn(toile, 1); g.Children.Add(toile); Grid.SetColumn(vue, 1); g.Children.Add(vue); Content = g;
      Height = Math.Max(MinHeight, Math.Min(Height, SystemParameters.WorkArea.Height - 24));
      Aller(Enumerable.Range(0, Pages.Length).First(Montre)); Places.Suivre(this);
    }
    /// <summary>Fermer, réduire, agrandir.</summary>
    public static IEnumerable<Button> Feux(Window w) { yield return Feu("Fermer", "M7.6,7.6 L16.4,16.4 M16.4,7.6 L7.6,16.4", w.Close); yield return Feu("Réduire", "M7,12 L17,12", () => w.WindowState = WindowState.Minimized); yield return Feu("Agrandir", "M7,12 L17,12 M12,7 L12,17", () => w.WindowState = w.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized); }
    static Button Feu(string nom, string trace, Action a) {
      var signe = new System.Windows.Shapes.Path { Data = Geometry.Parse(trace), StrokeThickness = 2, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round }; signe.SetResourceReference(Shape.StrokeProperty, "Texte"); var c = new Canvas { Width = 24, Height = 24 }; c.Children.Add(signe);
      var b = UI.Bouton(new Viewbox { Child = c }, a, "Touche"); b.Width = b.Height = 26; b.Padding = new Thickness(0); b.Margin = new Thickness(0, 0, 3, 0); b.ToolTip = nom; b.IsTabStop = false; WindowChrome.SetIsHitTestVisibleInChrome(b, true); System.Windows.Automation.AutomationProperties.SetName(b, nom); return b;
    }

    public void Aller(int n) {
      if (hote != null) { hote.Aller(Pages[n].nom); return; }
      page = n;
      int[] voisines = { n }; foreach (var (b, pages) in onglets) { bool ici = pages.Contains(n); if (ici) voisines = pages; b.SetResourceReference(StyleProperty, ici ? "ToucheClaire" : "Nav"); }
      var s = new StackPanel { Margin = new Thickness(36, 30, 36, 36), MaxWidth = 740 };
      var t = UI.Texte(Pages[n].nom == "Windows" ? "Réglages de Windows" : Pages[n].nom == "Avancé" ? "Réglages avancés" : Dit(Pages[n].nom), 30, "Texte", true); t.FontFamily = UI.Titres; t.Margin = new Thickness(0, 0, 0, 18); s.Children.Add(t);
      if (voisines.Length > 1) { var h = UI.Choix(voisines.Select(v => (Pages[v].nom, Pages[v].nom == "Windows" ? "Réglages" : Pages[v].nom == "Fenêtres" ? "Applis" : Pages[v].nom == "Disposition" ? "Boutons" : Pages[v].nom, v == n, new Action(() => Aller(v))))); h.Margin = new Thickness(0, 0, 0, 20); s.Children.Add(h); }
      Contenus[n](s);
      vue.Content = s; vue.ScrollToTop();
    }
    public void Rafraichir() { if (hote != null) { hote.Rafraichir(); return; } var y = vue.VerticalOffset; Aller(page); vue.UpdateLayout(); vue.ScrollToVerticalOffset(y); }
    static void Intro(StackPanel s, string t) { var x = UI.Texte(t, 13.5, "Gris"); x.Margin = new Thickness(0, -6, 0, 16); x.LineHeight = 20; s.Children.Add(x); }
    static void Rubrique(StackPanel s, string t) { var x = UI.Texte(t, 15, "Texte", true); x.FontFamily = UI.Titres; x.Margin = new Thickness(2, 30, 0, 11); s.Children.Add(x); }

    // ---- Accueil ----
    /// <summary>Le bureau Limpide : l'activer, ou savoir s'en servir.</summary>
    internal static UIElement Bienvenue() {
      bool on = Config.I.BureauActif;
      var h = new Grid(); h.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); h.ColumnDefinitions.Add(new ColumnDefinition());
      var logo = new Touche { Width = 84, Height = 84, Margin = new Thickness(4, 4, 22, 4), Fil = .9, Retrait = .1, Child = UI.Logo(out var eclat) }; logo.MouseEnter += (o, e) => { logo.Survolee = true; UI.Eclairer(eclat, true); }; logo.MouseLeave += (o, e) => { logo.Survolee = false; UI.Eclairer(eclat, false); }; Touche.SetOrigine(logo, new Point(Toile.Coeur.X - 42, Toile.Coeur.Y - 38)); h.Children.Add(logo);
      var d = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; Grid.SetColumn(d, 1); h.Children.Add(d);
      var ti = UI.Texte(on ? "Ton bureau est en place" : "Un bureau plus simple, en un clic", 18, "Texte", true); ti.FontFamily = UI.Titres; d.Children.Add(ti);
      var de = UI.Texte(on ? $"{NomRaccourci} ouvre la recherche. La goutte, en haut à gauche, contient le menu du PC." : "Une barre des menus en haut, un Dock en bas, une recherche au clavier. Tes fichiers ne changent pas et tu peux revenir en arrière à tout moment.", 13.5, "Gris"); de.Margin = new Thickness(0, 5, 0, 13); de.LineHeight = 20; d.Children.Add(de);
      var b = on ? UI.Bouton("Ouvrir la recherche", Programme.OuvrirRecherche, "Second") : UI.Bouton("Activer le bureau", Programme.Activer, "Principal"); b.HorizontalAlignment = HorizontalAlignment.Left; d.Children.Add(b);
      return UI.Carte(h, 18);
    }
    void Accueil(StackPanel s) {
      if (Programme.Seul == null && hote == null) s.Children.Add(Bienvenue()); var mieux = Optimiser.Carte(() => Moi, Rafraichir); if (Optimiser.Reste() is var re && re.ici.Count + re.pc.Count > 0) { ((FrameworkElement)mieux).Margin = new Thickness(0, 12, 0, 0); s.Children.Add(mieux); }

      var g = new System.Windows.Controls.Primitives.UniformGrid { Columns = 3, Margin = new Thickness(-5, 12, -5, 0) };
      void Chiffre(string nom, string v, string det, double part, int vers) {
        var x = new StackPanel(); x.Children.Add(UI.Texte(nom, 12.5, "Gris")); var c = UI.Texte(v, 23, "Texte", true); c.FontFamily = UI.Titres; c.Margin = new Thickness(0, 3, 0, 1); x.Children.Add(c); x.Children.Add(UI.Texte(det, 12, "Gris"));
        if (part >= 0) { var j = new Grid { Height = 8, Margin = new Thickness(0, 11, 0, 0) }; var f = new Rainure { CornerRadius = new CornerRadius(4) }; f.SetResourceReference(Border.BackgroundProperty, "Eteint"); j.Children.Add(f); var k = new Grid(); k.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(part, GridUnitType.Star) }); k.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - part, GridUnitType.Star) }); var p = new Jonc { CornerRadius = new CornerRadius(3), Margin = new Thickness(1) }; if (part > .9) p.Background = new SolidColorBrush(Color.FromRgb(0xF0, 0x46, 0x3C)); else p.SetResourceReference(Border.BackgroundProperty, "Accent"); k.Children.Add(p); j.Children.Add(k); x.Children.Add(j); }
        var ca = UI.Carte(x, 15); ca.Margin = new Thickness(5); if (vers > 0) { ca.Cursor = Cursors.Hand; ca.MouseLeftButtonUp += (o, e) => Aller(vers); } g.Children.Add(ca);
      }
      try { var di = new DriveInfo(System.IO.Path.GetPathRoot(Environment.SystemDirectory)); Chiffre("Espace libre", Nettoyage.Lisible(di.AvailableFreeSpace), "sur " + Nettoyage.Lisible(di.TotalSize), 1 - (double)di.AvailableFreeSpace / di.TotalSize, Rang("Nettoyage")); } catch { }
      var m = new Natif.MEMOIRE { dwLength = 64 }; if (Natif.GlobalMemoryStatusEx(ref m) && m.Total > 0) Chiffre("Mémoire utilisée", m.dwMemoryLoad + " %", "de " + Nettoyage.Lisible((long)m.Total), m.dwMemoryLoad / 100.0, 0);
      int na = Demarrage.Lister().Count(x => x.Actif); Chiffre("Au démarrage", na.ToString(), na == 0 ? "rien ne se lance tout seul" : na == 1 ? "programme se lance tout seul" : "programmes se lancent tout seuls", -1, Rang("Démarrage"));
      s.Children.Add(g);

      s.Children.Add(Conseils.Carte());
      var entete = new DockPanel { Margin = new Thickness(2, 22, 0, 9) }; var choix = new StackPanel { Orientation = Orientation.Horizontal }; DockPanel.SetDock(choix, Dock.Right); entete.Children.Add(choix); entete.Children.Add(UI.Texte("Ce qui consomme le plus", 14, "Texte", true)); s.Children.Add(entete);
      var place = new ContentControl { Focusable = false, MinHeight = 340 }; s.Children.Add(place);
      bool enCours = false;
      async Task Relever() {
        if (enCours) return; enCours = true;
        try { bool cpu = parCpu; bool tout = toutVoir; var l = await Task.Run(() => conso.Lire(cpu, tout ? 1000 : 7)); if (vue.Content != s || cpu != parCpu || tout != toutVoir) return;
          if (!tout) { place.Content = UI.Groupe(l.Select(Ligne)); return; }
          var p = new StackPanel(); bool Ecran(Gourmand x) => Fenetres.Ouvertes.Any(f => x.Exe != "" && string.Equals(f.Exe, x.Exe, StringComparison.OrdinalIgnoreCase));
          void Bloc(string t, string aide, IEnumerable<Gourmand> q) { var g2 = q.ToList(); if (g2.Count == 0) return; Rubrique(p, $"{t} ({g2.Count})"); var a = UI.Texte(aide, 12.5, "Gris"); a.Margin = new Thickness(2, -4, 0, 9); p.Children.Add(a); p.Children.Add(UI.Groupe(g2.Select(Ligne))); }
          Bloc("À l'écran", "Ils ont une fenêtre ouverte ou réduite.", l.Where(Ecran)); Bloc("Cachés", "Ils tournent sans fenêtre : près de l'horloge, ou sans rien montrer.", l.Where(x => !Ecran(x) && !x.Windows)); Bloc("Windows", "Ce dont Windows a besoin, et les services réservés à l'administrateur. Limpide ne propose pas de les arrêter.", l.Where(x => !Ecran(x) && x.Windows));
          place.Content = p; }
        catch (Exception e) { Journal.Note("conso", e); } finally { enCours = false; }
      }
      void Trier() { choix.Children.Clear(); choix.Children.Add(UI.Choix(new[] { ("Mémoire", false), ("Processeur", true) }.Select(x => (x.Item1, x.Item1, parCpu == x.Item2, new Action(() => { parCpu = x.Item2; Trier(); _ = Relever(); }))), 28)); }
      Button voir = null; voir = UI.Bouton("", () => { toutVoir = !toutVoir; Nommer(); _ = Relever(); }, "Second"); voir.HorizontalAlignment = HorizontalAlignment.Left; voir.Margin = new Thickness(0, 12, 0, 0);
      void Nommer() => voir.Content = toutVoir ? "Voir seulement les plus gourmands" : "Voir tous les programmes, même cachés"; Nommer(); s.Children.Insert(s.Children.Count - 1, voir); voir.Margin = new Thickness(0, 0, 0, 10);
      Trier(); _ = Relever();
      // Suit en direct tant que la page est à l'écran ; en pause sous la souris, pour ne pas changer la ligne qu'on vise.
      var horloge = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
      horloge.Tick += (o, e) => { if (vue.Content != s || !Moi.IsVisible) { horloge.Stop(); return; } horloge.Interval = TimeSpan.FromSeconds(toutVoir ? 8 : 3); if (Moi.WindowState != WindowState.Minimized && !place.IsMouseOver) _ = Relever(); }; horloge.Start();
    }
    readonly Conso conso = new Conso(); bool parCpu, toutVoir;
    static UIElement Ligne(Gourmand x) {
      FrameworkElement im;
      if (x.Exe != "") { var i = new Image { Width = 30, Height = 30 }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); Applis.Icone(x.Exe, src => i.Source = src); im = i; } else im = new Grid { Width = 30, Height = 30, Children = { UI.Icone("reglages", 22, "Gris") } };
      var d = new StackPanel { Orientation = Orientation.Horizontal };
      void Chiffre(string t, double l, bool fort) { var c = UI.Texte(t, 13.5, fort ? "Texte" : "Gris", fort); c.Width = l; c.TextAlignment = TextAlignment.Right; d.Children.Add(c); }
      Chiffre(Nettoyage.Lisible(x.Octets), 70, true); Chiffre(x.Cpu < .05 ? "0 %" : x.Cpu.ToString(x.Cpu < 10 ? "0.0" : "0") + " %", 62, x.Cpu >= 5);
      var fen = x.Exe == "" ? new List<Fenetre>() : Fenetres.Ouvertes.Where(f => string.Equals(f.Exe, x.Exe, StringComparison.OrdinalIgnoreCase)).ToList();
      var fin = new Grid { Width = 92 }; d.Children.Add(fin);
      if (fen.Count > 0) { Button q = null; q = UI.Bouton("Quitter", () => { foreach (var f in fen) Fenetres.Fermer(f.H); q.IsEnabled = false; }, "Second"); q.HorizontalAlignment = HorizontalAlignment.Right; fin.Children.Add(q); }
      else if (!x.Windows && !x.Pids.Contains(Process.GetCurrentProcess().Id)) { Button q = null; q = UI.Bouton("Arrêter", () => {
          if (Message.Show($"Arrêter {x.Nom} ?\nCe qu'il n'a pas enregistré sera perdu. Il pourra revenir au prochain démarrage.", "Limpide", MessageBoxButton.OKCancel, MessageBoxImage.Warning, MessageBoxResult.Cancel) != MessageBoxResult.OK) return;
          q.IsEnabled = false; if (!Conso.Arreter(x)) Message.Show($"Windows n'a pas laissé arrêter {x.Nom} : il tourne avec plus de droits que toi.", "Limpide"); }, "Second"); q.HorizontalAlignment = HorizontalAlignment.Right; fin.Children.Add(q); }
      return UI.Ligne(im, x.Nom, x.Detail ?? (x.Nombre > 1 ? x.Nombre + " processus" : null), d);
    }

    // ---- Bureau ----
    static string NomRaccourci => Config.I.Raccourci == "ctrl" ? "Ctrl + Espace" : "Alt + Espace";
    void Bureau(StackPanel s) {
      var c = Config.I; var claire = UI.Curseur(0, 100, c.BarreClaire, v => { c.BarreClaire = Math.Round(v); c.Ecrire(); Programme.BarresClaires(); }, "Transparence de la barre"); claire.Width = 200;
      s.Children.Add(UI.Groupe(new UIElement[] {
        UI.Ligne(null, "Bureau Limpide", "Remplace la barre des tâches par la barre des menus et le Dock.", UI.Inter(c.BureauActif, v => { if (v) Programme.Activer(); else Programme.Desactiver(); }, "Bureau Limpide")),
        UI.Ligne(null, "Ouvrir à chaque démarrage", null, UI.Inter(Demarrage.Limpide, v => Demarrage.Limpide = v, "Ouvrir à chaque démarrage")),
        UI.Ligne(null, "Transparence de la barre", "Celle du haut. À droite, on ne voit plus que les boutons.", claire),
        UI.Ligne(null, "Premiers choix", "Revoir les questions posées à l'installation.", UI.Bouton("Revoir", Depart.Montrer, "Second")),
        UI.Ligne(null, "Mode sombre", "Pour Windows et les applis compatibles. Limpide garde les couleurs de son thème.", UI.Inter(Reglage.Sombre, v => Programme.Sombre(v), "Mode sombre")),
      }));
      Rubrique(s, "Dock");
      var taille = UI.Curseur(44, 88, c.TailleDock, v => { c.TailleDock = Math.Round(v); Programme.ChaqueDock(d => d.Placer()); }, "Taille du Dock"); taille.Width = 200; taille.PreviewMouseLeftButtonUp += (o, e) => c.Ecrire(); taille.LostFocus += (o, e) => c.Ecrire();
      s.Children.Add(UI.Groupe(new UIElement[] {
        UI.Ligne(null, "Taille", null, taille),
        UI.Ligne(null, "Touches de clavier", "Coupé, le Dock, la barre et les panneaux sont en verre.", UI.Inter(c.Relief, v => { c.Relief = v; c.Ecrire(); UI.Habiller(); }, "Touches de clavier")),
        UI.Ligne(null, "Effet de loupe", "Les icônes grossissent sous la souris.", UI.Inter(c.Loupe, v => { c.Loupe = v; c.Ecrire(); }, "Effet de loupe")),
        UI.Ligne(null, "Aspirer les fenêtres réduites", "La fenêtre plonge dans sa touche, et en ressort quand tu la rappelles.", UI.Inter(c.Aspirer, v => { c.Aspirer = v; c.Ecrire(); Fenetres.Relire(); }, "Aspirer les fenêtres réduites")),
        UI.Ligne(null, "Miniatures des fenêtres réduites", "Chaque fenêtre réduite reste visible en petit, à droite du Dock.", UI.Inter(c.Miniatures, v => { c.Miniatures = v; c.Ecrire(); Programme.ChaqueDock(d => d.Relire()); }, "Miniatures des fenêtres réduites")),
        UI.Ligne(null, "Masquer automatiquement", "Le Dock apparaît quand la souris touche le bas de l'écran.", UI.Inter(c.DockAuto, v => { c.DockAuto = v; c.Ecrire(); Programme.ChaqueDock(d => d.Placer()); }, "Masquer automatiquement")),
      }));
      var aide = UI.Texte("Glisse une icône pour la déplacer, vers le haut pour la retirer, ou sur la corbeille pour désinstaller l'appli. Dépose un fichier ou un dossier sur le Dock pour l'y garder.", 12.5, "Gris"); aide.Margin = new Thickness(4, 9, 4, 0); s.Children.Add(aide);
      if (Moniteurs.Tous().Count > 1) {
        Rubrique(s, "Tes écrans"); s.Children.Add(UI.Groupe(new UIElement[] {
          UI.Ligne(null, "Barre et Dock sur tous les écrans", "Coupé, les autres écrans gardent la barre de Windows.", UI.Inter(c.EcransTous, v => { c.EcransTous = v; c.Ecrire(); Programme.Ecranner(); }, "Barre et Dock sur tous les écrans")),
          UI.Ligne(null, "Chaque Dock montre les applis de son écran", "Coupé, tous les Docks montrent tout ce qui est ouvert.", UI.Inter(c.DockParEcran, v => { c.DockParEcran = v; c.Ecrire(); Programme.ChaqueDock(d => d.Relire()); }, "Chaque Dock montre les applis de son écran")) }));
      }
      if (c.BureauActif && c.PetitesIcones) { Rubrique(s, "Petites icônes dans la barre"); s.Children.Add(UI.Groupe(new UIElement[] { UI.Ligne(null, "Toujours en couleur", "Coupé, elles sont grises et reprennent leurs couleurs sous la souris.", UI.Inter(c.IconesVives, v => { c.IconesVives = v; c.Ecrire(); Programme.RangerBarre(); }, "Petites icônes toujours en couleur")) })); s.Children.Add(new Border { Height = 9 }); s.Children.Add(Plateau.Reglages()); var pi = UI.Texte("Coupé, l'icône se range sous la flèche. Au-delà de " + Plateau.PLACES + ", les suivantes s'y rangent aussi.", 12.5, "Gris"); pi.Margin = new Thickness(4, 9, 4, 0); s.Children.Add(pi); }
      Rubrique(s, "Recherche");
      var choix = UI.Choix(new[] { ("alt", "Alt + Espace"), ("ctrl", "Ctrl + Espace") }.Select(r => (r.Item2, r.Item2, c.Raccourci == r.Item1, new Action(() => { c.Raccourci = r.Item1; c.Ecrire(); Programme.PoserRaccourci(); Rafraichir(); }))), 30);
      s.Children.Add(UI.Groupe(new UIElement[] { UI.Ligne(null, "Raccourci clavier", c.BureauActif && !Programme.RaccourciPose ? "Déjà pris par un autre programme : choisis l'autre." : "Applis, fichiers, réglages, calculs.", choix) }));
      Rubrique(s, "Mémoire");
      var combien = UI.Texte("…", 13.5, "Texte", true); combien.Margin = new Thickness(0, 0, 14, 0);
      async void Mesurer() => combien.Text = Nettoyage.Lisible(await Task.Run(() => Memoire.Totale()));
      var droite = new StackPanel { Orientation = Orientation.Horizontal }; droite.Children.Add(combien); droite.Children.Add(UI.Bouton("Libérer", async () => { Memoire.Liberer(); await Task.Delay(400); Mesurer(); }, "Second"));
      s.Children.Add(UI.Groupe(new UIElement[] {
        UI.Ligne(null, "Mode léger", "Le moins de mémoire possible. Coupe-le si les animations saccadent ou pour des décors plus fins.", UI.Inter(c.Leger, v => { c.Leger = v; c.Ecrire(); Memoire.Regler(); Theme.Appliquer(c.Theme); }, "Mode léger")),
        UI.Ligne(null, "Mémoire utilisée par Limpide", "Cette fenêtre comprise : le chiffre baisse quand tu la fermes.", droite) }));
      Mesurer();
    }

    // ---- Gestes ----
    void LesGestes(StackPanel s) {
      var c = Config.I; Intro(s, "Ce que macOS et Linux ont depuis longtemps." + (c.BureauActif ? "" : " Ils marchent quand le bureau Limpide est activé."));
      UIElement I(string t, string d, bool v, Action<bool> f) => UI.Ligne(null, t, d, UI.Inter(v, x => { f(x); c.Ecrire(); Gestes.Regler(); }, t));
      s.Children.Add(UI.Groupe(new[] {
        I("Fichiers de Limpide", "Win + E et les dossiers du Dock ouvrent l'explorateur de Limpide, plus léger. Celui de Windows reste là.", c.NosFichiers, v => c.NosFichiers = v),
        I("Aperçu avec Espace", "Dans l'Explorateur ou sur le bureau : photo, PDF, vidéo ou texte, sans l'ouvrir. Les flèches passent au fichier suivant.", c.Apercu, v => c.Apercu = v),
        I("Accents par appui long", "Garde E enfoncé, puis tape le chiffre sous é, è ou ê.", c.Accents, v => c.Accents = v),
        I("Alt + glisser", "Déplace une fenêtre en l'attrapant n'importe où. Laissé à Photoshop, Blender et aux autres logiciels de dessin, qui s'en servent.", c.AltGlisser, v => c.AltGlisser = v),
      }));
      Rubrique(s, "Coins de l'écran"); var noms = new[] { "En haut à gauche", "En haut à droite", "En bas à gauche", "En bas à droite" };
      s.Children.Add(UI.Groupe(Enumerable.Range(0, 4).Select(i => {
        string Nom() => Gestes.Actions.FirstOrDefault(a => a.id == c.LesCoins[i]).nom ?? "Rien"; Button b = null;
        b = UI.Bouton(Nom(), () => { var m = new ContextMenu(); foreach (var a in Gestes.Actions) { var e = UI.Entree(a.nom, () => { var l = c.LesCoins; l[i] = a.id; c.Coins = string.Join(",", l); c.Ecrire(); Gestes.Regler(); b.Content = Nom(); }); e.IsChecked = a.id == c.LesCoins[i]; m.Items.Add(e); } m.PlacementTarget = b; m.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom; m.IsOpen = true; }, "Second"); b.MinWidth = 170; System.Windows.Automation.AutomationProperties.SetHelpText(b, noms[i]);
        return (UIElement)UI.Ligne(null, noms[i], null, b);
      })));
      var aide = UI.Texte("Pousse la souris dans le coin et attends un court instant.", 12.5, "Gris"); aide.Margin = new Thickness(4, 9, 4, 0); s.Children.Add(aide);
      Rubrique(s, "Raccourcis");
      UIElement R(string t, string d, string k) => UI.Ligne(null, t, d, UI.Texte(k, 13, "Texte", true));
      s.Children.Add(UI.Groupe(new[] { R("Fenêtre suivante de la même appli", c.BureauActif && !Programme.SuivantePose ? "Raccourci déjà pris par un autre programme." : null, "Alt + ² (sous Échap)"), R("Toujours devant", "Garde la fenêtre au-dessus des autres. Aussi dans le menu qui porte son nom, en haut.", (Programme.ToucheDevant ?? "").Replace("+", " + ")),
        UI.Ligne(null, "Empêcher la veille", "Pour un long téléchargement ou un film. S'arrête tout seul sous 15 % de batterie.", UI.Inter(Eveil.Actif, Eveil.Mettre, "Empêcher la veille")) }));
      var ecoute = UI.Texte("Ces gestes écoutent le clavier et la souris sur ton PC seulement. Rien n'est noté ni envoyé, et l'écoute se coupe pendant un jeu en plein écran.", 12.5, "Gris"); ecoute.Margin = new Thickness(4, 12, 4, 0); s.Children.Add(ecoute);
    }

    // ---- Téléphone Android ----
    void LeAndroid(StackPanel s) {
      var d = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; bool oui = Telephone.Actif; d.Children.Add(UI.Texte(oui ? "Prêt à recevoir" : "Désactivé", 15, "Texte", true)); var t = UI.Texte(oui ? "Dans Limpide mobile, touche « Afficher l'écran sur le PC »." : "Avec l'appli Limpide mobile : l'écran, le son, les photos et les fichiers.", 12.5, "Gris"); t.Margin = new Thickness(0, 3, 18, 0); d.Children.Add(t);
      CheckBox c = null; c = UI.Inter(oui, v => { if (v && !Telephone.Demarrer()) { UI.Fixer(c, false); Message.Show(Moi, "Le réseau refuse de s'ouvrir. Redémarre le PC, puis réessaie.", "Recopie"); return; } if (!v) Telephone.Arreter(); Config.I.Telephone = v; Config.I.Ecrire(); Rafraichir(); }, "Téléphone Android"); var h = new DockPanel(); DockPanel.SetDock(c, Dock.Right); h.Children.Add(c); h.Children.Add(d); s.Children.Add(UI.Carte(h)); if (!oui) return;
      var code = Telephone.Code(); if (code == null) { var r = UI.Texte("Ce PC n'est relié à aucun réseau. Branche-le au même Wi-Fi que le téléphone.", 13, "Gris"); r.Margin = new Thickness(4, 12, 4, 0); s.Children.Add(r); return; }
      var qr = Envoi.EnImage(Qr.Faire(code)); System.Windows.Automation.AutomationProperties.SetName(qr, "QR code pour Limpide mobile"); Aspiration.Noter("code " + code); var b = new Border { Background = Brushes.White, CornerRadius = new CornerRadius(14), Padding = new Thickness(18), Child = qr, Width = 236, Height = 236, VerticalAlignment = VerticalAlignment.Top };
      var g = new DockPanel { Margin = new Thickness(0, 12, 0, 0) }; DockPanel.SetDock(b, Dock.Left); g.Children.Add(b); var x = new StackPanel { Margin = new Thickness(18, 0, 0, 0) }; g.Children.Add(x);
      x.Children.Add(UI.Groupe(new UIElement[] { UI.Ligne(null, "1. Ouvre Limpide mobile", "Sur le même Wi-Fi que ce PC.", null), UI.Ligne(null, "2. Scanne ce code", "Une seule fois : le téléphone s'en souvient.", null), UI.Ligne(null, "3. Affiche l'écran, ou partage un fichier", "Les fichiers arrivent dans Téléchargements.", null) }));
      var a = UI.Texte("Tout est chiffré entre les deux. Ce code ouvre l'accès à ce PC : ne le montre à personne. La première fois, accepte le message du pare-feu, pour les réseaux privés.", 12.5, "Gris"); a.Margin = new Thickness(4, 10, 4, 10); x.Children.Add(a); var o = UI.Bouton("Oublier les téléphones", () => { if (Message.Show(Moi, "Plus aucun téléphone ne pourra se relier sans scanner un nouveau code. Continuer ?", "Recopie", MessageBoxButton.OKCancel, MessageBoxImage.Question, MessageBoxResult.Cancel) != MessageBoxResult.OK) return; Telephone.Oublier(); Rafraichir(); }, "Second"); o.HorizontalAlignment = HorizontalAlignment.Left; x.Children.Add(o); s.Children.Add(UI.Carte(g));
    }

    // ---- AirPlay ----
    static bool airplayEnCours, surAndroid = Config.I.Telephone;
    void LeAirPlay(StackPanel s) {
      Intro(s, "Affiche l'écran de ton téléphone sur ce PC, avec le son. Lequel as-tu ?"); var qui = UI.Choix(new[] { ("iPhone", "iPhone ou iPad", !surAndroid, (Action)(() => { surAndroid = false; Rafraichir(); })), ("Android", "Android", surAndroid, () => { surAndroid = true; Rafraichir(); }) }); qui.Margin = new Thickness(0, 0, 0, 16); s.Children.Add(qui); if (surAndroid) { LeAndroid(s); return; }
      bool la = AirPlay.Chemin() != null; string Etat() => airplayEnCours ? "Préparation…" : AirPlay.Actif ? "Ce PC est visible" : "Désactivé"; var dit = UI.Texte(Etat(), 15, "Texte", true); var d = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
      var det = UI.Texte(la ? "Sous le nom « " + AirPlay.Nom + " »." : MisesAJour.Possible ? "La première fois, Limpide prépare tout seul ce qu'il faut. Windows te demande ton accord." : "Il faut d'abord winget : voir la page Mises à jour.", 12.5, "Gris"); det.Margin = new Thickness(0, 3, 18, 0); d.Children.Add(dit); d.Children.Add(det);
      CheckBox c = null; c = UI.Inter(AirPlay.Actif, async v => {
        if (!v) { AirPlay.Arreter(); dit.Text = Etat(); return; } bool neuf = AirPlay.Chemin() == null, ok = false; airplayEnCours = true; c.IsEnabled = false; dit.Text = neuf ? "Préparation…" : "Démarrage…"; try { ok = (!neuf || await AirPlay.Installer()) && await AirPlay.Demarrer(); } catch (Exception e) { Journal.Note("recopie", e); }
        airplayEnCours = false; UI.Fixer(c, ok); c.IsEnabled = true; if (ok && neuf && Pages[page].nom == "Recopie") { Rafraichir(); return; } dit.Text = ok ? "Ce PC est visible" : AirPlay.Chemin() == null ? "Pas réussi. Vérifie ta connexion, puis réessaie." : AirPlay.Bonjour ? "Le récepteur n'a pas démarré" : "Il manque Bonjour, le service d'Apple";
      }, "Recevoir l'écran"); c.IsEnabled = !airplayEnCours && (la || MisesAJour.Possible);
      var h = new DockPanel(); DockPanel.SetDock(c, Dock.Right); h.Children.Add(c); h.Children.Add(d); s.Children.Add(UI.Carte(h));
      Rubrique(s, "Sur l'iPhone"); s.Children.Add(UI.Groupe(new UIElement[] { UI.Ligne(null, "1. Le même Wi-Fi que ce PC", null, null), UI.Ligne(null, "2. Centre de contrôle, puis Recopie de l'écran", "Les deux rectangles l'un sur l'autre.", null), UI.Ligne(null, "3. Choisis « " + AirPlay.Nom + " »", "L'écran s'ouvre dans une fenêtre, comme une appli.", null), UI.Ligne(null, "Garder une image, et utiliser l'iPhone à côté", "Passe la souris sur la fenêtre de l'iPhone et clique « Figer ». Le son continue.", UI.Bouton("Figer", Figeur.Basculer, "Second")) }));
      var aide = UI.Texte("La première fois, accepte le message du pare-feu, pour les réseaux privés. Tant que c'est actif, toute personne sur ton Wi-Fi peut envoyer son écran ici : coupe-le quand tu as fini. Les vidéos protégées, comme Netflix, restent noires.\n\nLe récepteur est UxPlay, un logiciel libre (GPL), avec Bonjour, le service d'Apple qui rend le PC visible. Ils sont installés depuis le site de leurs auteurs, Limpide ne les contient pas. AirPlay est une marque d'Apple, qui n'a aucun lien avec Limpide.", 12.5, "Gris"); aide.Margin = new Thickness(4, 12, 4, 0); s.Children.Add(aide); if (la) { Button r = null; r = UI.Bouton("Retirer", async () => { if (Message.Show(Moi, "Retirer le récepteur de ce PC ? Limpide le remettra si tu rallumes la recopie.", "Recopie", MessageBoxButton.OKCancel, MessageBoxImage.Question, MessageBoxResult.Cancel) != MessageBoxResult.OK) return; r.IsEnabled = false; AirPlay.Arreter(); await MisesAJour.Enlever(AirPlay.Paquet); if (Pages[page].nom == "Recopie") Rafraichir(); }, "Second"); var g = UI.Groupe(new UIElement[] { UI.Ligne(null, "Retirer le récepteur", "Libère sa place sur le disque.", r) }); g.Margin = new Thickness(0, 14, 0, 0); s.Children.Add(g); }
    }

    // ---- Mises à jour ----
    public static bool Occupe => installe || pose || airplayEnCours;
    static List<MiseAJour> trouvees; static bool installe;       // gardées si l'on change de page en cours de route
    static UIElement LigneMaj(Action refaire) {
      var d = new StackPanel { Orientation = Orientation.Horizontal }; Button b = null; b = UI.Bouton(Maj.Prete != null ? "Redémarrer Limpide" : "Vérifier", async () => { if (Maj.Prete != null) { Maj.Relancer(); return; } b.IsEnabled = false; try { if (await Maj.Chercher() == null) Message.Show("Limpide est à jour.", "Limpide"); } catch (Exception e) { Journal.Note("mise à jour", e); Message.Show("Pas réussi à chercher la nouvelle version. Vérifie ta connexion.", "Limpide"); } refaire(); }, Maj.Prete != null ? "Principal" : "Second"); b.Margin = new Thickness(0, 0, 12, 0); d.Children.Add(b); d.Children.Add(UI.Inter(Config.I.MajAuto, v => { Config.I.MajAuto = v; Config.I.Ecrire(); }, "Mettre Limpide à jour tout seul"));
      return UI.Ligne(null, "Limpide " + Maj.Nom, Maj.Prete != null ? "La version " + Maj.Prete + " est prête. Elle s'ouvrira au prochain démarrage." : "Se met à jour tout seul, sans te couper.", d);
    }
    internal static UIElement LaMaj(Action refaire) => LigneMaj(refaire);
    static List<Pilote> pourWindows; static Pilotes.Bilan bilanWindows; static bool poseWindows;
    /// <summary>Les mises à jour de Windows, sans la page de Windows.</summary>
    void MajWindows(StackPanel s) {
      Rubrique(s, "Windows"); var dit = UI.Texte("", 15, "Texte", true); dit.VerticalAlignment = VerticalAlignment.Center; dit.TextWrapping = TextWrapping.Wrap; var liste = new StackPanel { Margin = new Thickness(0, 12, 0, 0) }; Button chercher = null, tout = null;
      void Libre(bool oui) { chercher.IsEnabled = tout.IsEnabled = liste.IsEnabled = oui; tout.Visibility = pourWindows?.Count > 0 ? Visibility.Visible : Visibility.Collapsed; }
      async Task Poser(List<Pilote> l) {
        if (poseWindows || l.Count == 0) return; poseWindows = true; Libre(false); dit.Text = "Installation, ça peut être long…"; try { bilanWindows = await Pilotes.Installer(l, true); } catch (Exception e) { Journal.Note("mises à jour de Windows", e); bilanWindows = new Pilotes.Bilan(); } poseWindows = false;
        pourWindows?.RemoveAll(p => bilanWindows.Faits.Contains(p.Id)); if (vue.Content == s) { Lister(); Libre(true); } else (vue.Content as FrameworkElement)?.RaiseEvent(new RoutedEventArgs(PilotesFinis));
      }
      void Lister() {
        liste.Children.Clear(); if (bilanWindows is var b && b != null) liste.Children.Add(UI.Carte(UI.Ligne(null, b.Refuse ? "Annulé. Rien n'a changé." : b.Faits.Count == 0 ? "Windows n'a pas réussi. Redémarre et réessaie." : b.Faits.Count == 1 ? "1 mise à jour installée." : b.Faits.Count + " mises à jour installées.", b.Redemarrer ? "Redémarre pour finir." : "", b.Redemarrer ? UI.Bouton("Redémarrer…", () => Barre.Confirmer("Redémarrer le PC maintenant ?", "/r /t 0"), "Principal") : null)));
        if (pourWindows == null) { dit.Text = "Pas encore vérifié"; return; } dit.Text = pourWindows.Count == 0 ? "Windows est à jour" : pourWindows.Count == 1 ? "1 mise à jour de Windows" : pourWindows.Count + " mises à jour de Windows"; if (pourWindows.Count == 0) return;
        var g = UI.Groupe(pourWindows.Select(p => { var k = UI.Bouton("Installer", () => _ = Poser(new List<Pilote> { p }), "Second"); System.Windows.Automation.AutomationProperties.SetName(k, "Installer " + p.Nom); return (UIElement)UI.Ligne(null, p.Nom, string.Join(", ", new[] { p.Genre, p.Taille > 1 << 20 ? Nettoyage.Lisible(p.Taille) + " au plus" : "" }.Where(x => x != "")), k); })); g.Margin = new Thickness(0, liste.Children.Count > 0 ? 12 : 0, 0, 0); liste.Children.Add(g);
      }
      chercher = UI.Bouton("Chercher", async () => { Libre(false); bilanWindows = null; liste.Children.Clear(); dit.Text = "Recherche, environ une minute…"; try { pourWindows = await Pilotes.ChercherWindows(); Lister(); } catch (Exception e) { Journal.Note("mises à jour de Windows", e); dit.Text = Pilotes.Expliquer(e); } Libre(true); }, "Second"); System.Windows.Automation.AutomationProperties.SetName(chercher, "Chercher pour Windows");
      tout = UI.Bouton("Tout installer", () => _ = Poser(pourWindows.ToList()), "Principal"); tout.Margin = new Thickness(8, 0, 0, 0);
      var d = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center }; d.Children.Add(chercher); d.Children.Add(tout); DockPanel.SetDock(d, Dock.Right); var h = new DockPanel(); h.Children.Add(d); h.Children.Add(dit); s.Children.Add(UI.Carte(h)); s.Children.Add(liste);
      Lister(); Libre(!poseWindows); if (poseWindows) dit.Text = "Installation en cours…"; s.AddHandler(PilotesFinis, new RoutedEventHandler((o, e) => Rafraichir()));
    }
    void Logiciels(StackPanel s) {
      var moi = UI.Groupe(new[] { LigneMaj(Rafraichir) }); moi.Margin = new Thickness(0, 0, 0, 16); s.Children.Add(moi);
      MajWindows(s); Rubrique(s, "Logiciels");
      Intro(s, "Tous tes logiciels d'un coup, avec winget, l'outil de Microsoft. Il contacte ses serveurs seulement quand tu cliques.");
      if (!MisesAJour.Possible) { s.Children.Add(UI.Carte(UI.Ligne(null, "winget manque sur ce PC", "Il arrive avec « Programme d'installation d'application », gratuit dans le Microsoft Store.", UI.Bouton("Ouvrir le Store", () => Applis.Lancer("ms-windows-store://pdp/?ProductId=9NBLGGH4NNS1"), "Principal")))); return; }
      var dit = UI.Texte("", 15, "Texte", true); var liste = new StackPanel { Margin = new Thickness(0, 14, 0, 0) }; Button chercher = null, tout = null; var etats = new Dictionary<MiseAJour, ContentControl>();
      void Libre(bool oui) { chercher.IsEnabled = oui; tout.IsEnabled = oui && trouvees?.Count > 0; foreach (var e in etats.Values) if (e.Content is Button b) b.IsEnabled = oui; }
      async Task Installer(List<MiseAJour> l) {
        if (installe) return; installe = true; Libre(false); int bon = 0, n = 0;
        foreach (var m in l) { dit.Text = $"{++n} sur {l.Count} : {m.Nom}"; etats[m].Content = UI.Texte("En cours…", 13); bool ok = false; try { ok = await MisesAJour.Installer(m); } catch (Exception e) { Journal.Note("mise à jour", e); } if (ok) { bon++; trouvees.Remove(m); } etats[m].Content = UI.Texte(ok ? "À jour" : "Pas réussi", 13, ok ? "Texte" : "Gris", ok); }
        installe = false; dit.Text = bon == l.Count ? (bon == 1 ? "C'est à jour" : $"{bon} logiciels mis à jour") : $"{bon} sur {l.Count} mis à jour. Ferme les autres logiciels et réessaie."; Libre(true);
      }
      void Lister() {
        liste.Children.Clear(); etats.Clear(); if (trouvees == null) { dit.Text = "Pas encore vérifié"; return; }
        dit.Text = trouvees.Count == 0 ? "Tout est à jour" : trouvees.Count == 1 ? "1 mise à jour" : trouvees.Count + " mises à jour"; if (trouvees.Count == 0) return;
        liste.Children.Add(UI.Groupe(trouvees.Select(m => { var e = new ContentControl { Focusable = false }; e.Content = UI.Bouton("Mettre à jour", () => _ = Installer(new List<MiseAJour> { m }), "Second"); etats[m] = e; return (UIElement)UI.Ligne(null, m.Nom, m.Version + "  →  " + m.Nouvelle, e); })));
      }
      chercher = UI.Bouton("Chercher", async () => { Libre(false); dit.Text = "Recherche…"; try { trouvees = await MisesAJour.Chercher(); Lister(); } catch (Exception e) { Journal.Note("winget", e); dit.Text = "winget n'a pas répondu. Vérifie ta connexion."; } Libre(true); }, "Second");
      tout = UI.Bouton("Tout mettre à jour", () => _ = Installer(trouvees.ToList()), "Principal"); tout.Margin = new Thickness(8, 0, 0, 0);
      var d = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center }; d.Children.Add(chercher); d.Children.Add(tout); DockPanel.SetDock(d, Dock.Right); var h = new DockPanel(); h.Children.Add(d); h.Children.Add(dit); s.Children.Add(UI.Carte(h)); s.Children.Add(liste);
      Lister(); Libre(!installe); if (installe) dit.Text = "Mise à jour en cours…";
      var aide = UI.Texte("Enregistre ton travail et ferme les logiciels concernés avant. Windows peut demander ton accord pour certains.", 12.5, "Gris"); aide.Margin = new Thickness(4, 12, 4, 0); s.Children.Add(aide);
    }

    // ---- Pilotes ----
    static List<Pilote> offerts; static bool pose; static Pilotes.Bilan bilan;       // gardés si l'on change de page en cours de route
    void LesPilotes(StackPanel s) {
      Intro(s, "Les pilotes font marcher tes composants. Limpide les prend seulement chez Windows Update, qui a les bons pour ton matériel.");
      var dit = UI.Texte("", 15, "Texte", true); dit.VerticalAlignment = VerticalAlignment.Center; dit.TextWrapping = TextWrapping.Wrap; var liste = new StackPanel { Margin = new Thickness(0, 12, 0, 0) }; Button chercher = null, tout = null;
      List<Pilote> Surs() => offerts?.Where(p => !p.Ancien && !p.Interne).ToList() ?? new List<Pilote>();
      void Libre(bool oui) { chercher.IsEnabled = oui; tout.Visibility = Surs().Count > 1 ? Visibility.Visible : Visibility.Collapsed; tout.IsEnabled = oui; liste.IsEnabled = oui; }
      async Task Poser(List<Pilote> l) {
        if (pose || l.Count == 0) return; if (l.Any(p => p.Interne) && Message.Show("C'est un programme gravé dans la machine. Branche le PC sur le secteur, et ne l'éteins surtout pas avant la fin.", "Limpide", MessageBoxButton.OKCancel, MessageBoxImage.Warning, MessageBoxResult.Cancel) != MessageBoxResult.OK) return;
        pose = true; Libre(false); dit.Text = l.Count == 1 ? "Installation…" : "Installation de " + Math.Min(l.Count, 20) + " pilotes…"; try { bilan = await Pilotes.Installer(l); } catch (Exception e) { Journal.Note("pilotes", e); bilan = new Pilotes.Bilan(); } pose = false;
        if (bilan.Faits.Count > 0) offerts?.RemoveAll(p => bilan.Faits.Contains(p.Id)); if (vue.Content == s) { Rafraichir(); return; } (vue.Content as FrameworkElement)?.RaiseEvent(new RoutedEventArgs(PilotesFinis));
      }
      UIElement LigneDe(Pilote p) {
        var d = (p.Genre == "" ? "" : p.Genre + ". ") + (p.Ancien ? "Plus ancien que le tien : garde le tien." : (string.IsNullOrEmpty(p.Avant) || p.Avant == p.Version ? "" : p.Avant + "  →  ") + (p.Version == "" ? "Nouveau" : p.Version) + (p.Date.Year > 2000 ? ", " + p.Date.ToString("MMMM yyyy", new System.Globalization.CultureInfo("fr-FR")) : "") + (p.Taille > 1 << 20 ? ", " + Nettoyage.Lisible(p.Taille) : ""));
        if (p.Ancien) return UI.Ligne(null, p.Nom, d, null); var b = UI.Bouton("Installer", () => _ = Poser(new List<Pilote> { p }), "Second"); System.Windows.Automation.AutomationProperties.SetName(b, "Installer " + p.Nom); return UI.Ligne(null, p.Nom, d, b);
      }
      void Lister() {
        liste.Children.Clear(); if (bilan != null) {
          var b = bilan; var t = b.Refuse ? "Annulé. Rien n'a changé." : b.Faits.Count == 0 ? "Windows n'a pas réussi à l'installer. Redémarre et réessaie." : (b.Faits.Count == 1 ? "1 pilote installé." : b.Faits.Count + " pilotes installés.") + (b.Photo ? " Un point de restauration a été créé avant." : "");
          liste.Children.Add(UI.Carte(UI.Ligne(null, t, b.Redemarrer ? "Redémarre pour finir." : "", b.Redemarrer ? UI.Bouton("Redémarrer…", () => Barre.Confirmer("Redémarrer le PC maintenant ?", "/r /t 0"), "Principal") : null)));
        }
        if (offerts == null) { dit.Text = "Pas encore vérifié"; return; } var surs = Surs(); var part = offerts.Where(p => p.Interne && !p.Ancien).ToList(); var vieux = offerts.Where(p => p.Ancien).ToList();
        dit.Text = surs.Count == 0 ? part.Count == 0 ? "Tes pilotes sont à jour" : "Rien d'urgent" : surs.Count == 1 ? "1 pilote à installer" : surs.Count + " pilotes à installer"; if (surs.Count > 0) { var g = UI.Groupe(surs.Select(LigneDe)); g.Margin = new Thickness(0, liste.Children.Count > 0 ? 12 : 0, 0, 0); liste.Children.Add(g); }
        if (part.Count > 0) { Rubrique(liste, "À faire à part"); liste.Children.Add(UI.Groupe(part.Select(LigneDe))); } if (vieux.Count > 0) { Rubrique(liste, "À laisser"); liste.Children.Add(UI.Groupe(vieux.Select(LigneDe))); }
      }
      chercher = UI.Bouton("Chercher", async () => { Libre(false); bilan = null; liste.Children.Clear(); dit.Text = "Recherche, environ une minute…"; try { offerts = await Pilotes.Chercher(); if (vue.Content == s) Lister(); } catch (Exception e) { Journal.Note("pilotes", e); dit.Text = Pilotes.Expliquer(e); } Libre(true); }, "Second");
      tout = UI.Bouton("Tout installer", () => _ = Poser(Surs()), "Principal"); tout.Margin = new Thickness(8, 0, 0, 0);
      var d2 = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center }; d2.Children.Add(chercher); d2.Children.Add(tout); DockPanel.SetDock(d2, Dock.Right); var h = new DockPanel(); h.Children.Add(d2); h.Children.Add(dit); s.Children.Add(UI.Carte(h)); s.Children.Add(liste);
      Lister(); Libre(!pose); if (pose) dit.Text = "Installation en cours…"; s.AddHandler(PilotesFinis, new RoutedEventHandler((o, e) => Rafraichir()));
      var ici = new List<Composant>(); try { ici = Pilotes.Montres(Pilotes.Presents()); } catch (Exception e) { Journal.Note("composants", e); }
      if (ici.Count > 0) { Rubrique(s, "Dans ton PC"); s.Children.Add(UI.Groupe(ici.Select(c => {
        var f = c.Genre == "Carte graphique" ? Pilotes.Fabricant(c.Id) : null; return (UIElement)UI.Ligne(null, c.Nom, c.Genre + ". " + (c.Generique ? "Pilote de base de Windows" : "Version " + c.Version) + (!c.Generique && c.Date.Year > 2000 ? ", " + c.Date.ToString("MMMM yyyy", new System.Globalization.CultureInfo("fr-FR")) : "") + (f != null ? ". Pour les jeux, le plus récent est chez " + f.Value.nom + "." : ""), f == null ? null : UI.Bouton("Site " + f.Value.nom, () => Applis.Lancer(f.Value.page), "Second"));
      }))); }
      Rubrique(s, "Un souci après un pilote ?"); var q = new List<UIElement> { UI.Ligne(null, "Revenir au pilote d'avant", "Double-clique sur le composant, onglet « Pilote », puis « Version précédente ».", UI.Bouton("Ouvrir", () => Annuaire.Ouvrir(new Annuaire.Page { Cible = "devmgmt.msc" }), "Second")) };
      if (Pilotes.CePc() is var m && m != null) q.Add(UI.Ligne(null, "Le site de " + m.Value.nom, "Les pilotes du fabricant, pour ton modèle exact.", UI.Bouton("Ouvrir", () => Applis.Lancer(m.Value.page), "Second"))); s.Children.Add(UI.Groupe(q));
    }
    static readonly RoutedEvent PilotesFinis = EventManager.RegisterRoutedEvent("PilotesFinis", RoutingStrategy.Direct, typeof(RoutedEventHandler), typeof(Principal));

    // ---- Thèmes ----
    void Themes(StackPanel s) {
      Intro(s, "Un clic et tout le bureau change : Dock, barre, recherche et fenêtres.");
      void Encore() { double y = vue.VerticalOffset; Rafraichir(); vue.UpdateLayout(); vue.ScrollToVerticalOffset(y); }
      var vif = UI.Groupe(new[] { UI.Ligne(new Pastille("palette", 30), "Icônes en couleur", "Coupé, les icônes de Limpide redeviennent de simples traits.", UI.Inter(Config.I.Couleurs, v => { Config.I.Couleurs = v; Config.I.Ecrire(); Applis.Rafraichir(); Programme.ChaqueDock(d => d.Rehabiller()); }, "Icônes en couleur")) }); ((FrameworkElement)vif).Margin = new Thickness(0, 0, 0, 14); s.Children.Add(vif);
      var g = new System.Windows.Controls.Primitives.UniformGrid { Columns = 3, Margin = new Thickness(-5, 0, -5, 0) };
      foreach (var t in Theme.Tous) {
        var clavier = new Canvas { Width = 168, Height = 88 };            // un coin de clavier, autour du coeur du décor
        for (int i = 0; i < 8; i++) {
          double x = i < 4 ? i * 42 : i == 4 ? 0 : 63 + (i - 5) * 42 - 1, y = i < 4 ? 0 : 44, l = i < 4 ? 41 : i == 4 ? 61 : i == 7 ? 22 : 41;
          var k = new Touche { Width = l, Height = 43, Habit = t, Fil = .8, Claire = i == 4 }; Touche.SetOrigine(k, new Point(Toile.Coeur.X - 84 + x, Toile.Coeur.Y - 40 + y)); Canvas.SetLeft(k, x); Canvas.SetTop(k, y); clavier.Children.Add(k);
        }
        var c = new StackPanel(); c.Children.Add(new Viewbox { Child = clavier }); var n = UI.Texte(t.Nom, 14, "Texte", true); n.Margin = new Thickness(0, 11, 0, 1); c.Children.Add(n); var d = UI.Texte(t.Detail, 12, "Gris"); d.MinHeight = 32; d.VerticalAlignment = VerticalAlignment.Top; c.Children.Add(d);
        var carte = UI.Carte(c, 12); if (t == Theme.Actuel) { carte.BorderThickness = new Thickness(2); carte.Padding = new Thickness(11); carte.SetResourceReference(Border.BorderBrushProperty, "Accent"); }
        var b = UI.Bouton(carte, () => { Config.I.Theme = t.Id; Config.I.Ecrire(); Theme.Appliquer(t.Id); if (Config.I.FondAssorti) Fonds.Poser(t); Encore(); }); b.Padding = new Thickness(0); b.Margin = new Thickness(5); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; System.Windows.Automation.AutomationProperties.SetName(b, "Thème " + t.Nom); g.Children.Add(b);
      }
      s.Children.Add(g);
      Rubrique(s, "Tes touches, avec « " + Theme.Actuel.Nom + " »"); s.Children.Add(Teinte.Reglages(Encore));
      Rubrique(s, "Fond d'écran"); Fonds.Page(s, Encore);
    }

    // ---- Problèmes ----
    void LesProblemes(StackPanel s) {
      Intro(s, "Disques, mémoire, matériel, plantages, services, protection, mises à jour, réseau : tout est vérifié d'un coup. Rien n'est changé sans ton accord.");
      var dit = UI.Texte("Vérification…", 17, "Texte", true); dit.FontFamily = UI.Titres; var det = UI.Texte("", 12.5, "Gris"); det.Margin = new Thickness(0, 3, 12, 0); var d = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; d.Children.Add(dit); d.Children.Add(det); var liste = new StackPanel { Margin = new Thickness(0, 12, 0, 0) }; Button tout = null, encore = null; List<Souci> l = null;
      async Task Voir() {
        encore.IsEnabled = false; tout.Visibility = Visibility.Collapsed; dit.Text = "Vérification…"; det.Text = "Quelques secondes."; var r = await Problemes.Chercher(); if (vue.Content != s) return; l = r.trouves; encore.IsEnabled = true; liste.Children.Clear(); int n = l.Count(x => x.Gravite > 0), co = l.Count - n;
        dit.Text = n == 0 ? "Aucun problème trouvé" : n == 1 ? "1 problème trouvé" : n + " problèmes trouvés"; det.Text = (co == 0 ? "" : co == 1 ? "Et 1 conseil. " : "Et " + co + " conseils. ") + (r.rates.Count == 0 ? Problemes.Combien + " points vérifiés." : "Pas pu vérifier : " + string.Join(", ", r.rates).ToLower() + "."); tout.Visibility = l.Count(x => x.Auto && Problemes.Rapide(x.Admin)) > 1 ? Visibility.Visible : Visibility.Collapsed;
        if (l.Count > 0) liste.Children.Add(UI.Groupe(l.Select(x => { Button b = null; if (x.Bouton != null) { b = UI.Bouton(x.Bouton, async () => await Regler(x, b), x.Gravite == 2 ? "Principal" : "Second"); System.Windows.Automation.AutomationProperties.SetName(b, x.Bouton + " : " + x.Titre); } return (UIElement)UI.Ligne(UI.Icone(x.Gravite == 2 ? "croix" : x.Gravite == 1 ? "sante" : "etoile", 20, x.Gravite > 0 ? "Accent" : "Gris"), x.Titre, x.Detail, b); })));
      }
      async Task Regler(Souci x, Button b) {
        if (x.Page != null) { Aller(Rang(x.Page)); return; } if (x.Cible != null) { Annuaire.Ouvrir(new Annuaire.Page { Cible = x.Cible }); return; } if (x.Admin != null && !Problemes.Rapide(x.Admin)) { Avance.Ouvrir(Problemes.Long(x.Admin)); return; }
        b.IsEnabled = false; bool ok = true; try { if (x.Faire != null) x.Faire(); else ok = await Avance.Demander("reparer:" + x.Admin); } catch (Exception e) { Journal.Note("réparer", e); ok = false; } if (!ok) Message.Show("Ça n'a pas été réparé : la demande a été refusée, ou Windows ne l'a pas permis.", "Limpide"); if (vue.Content == s) await Voir();
      }
      tout = UI.Bouton("Tout réparer", async () => { tout.IsEnabled = false; await Avance.Demander("reparer:" + string.Join("+", l.Where(x => x.Auto && Problemes.Rapide(x.Admin)).Select(x => x.Admin).Distinct())); tout.IsEnabled = true; if (vue.Content == s) await Voir(); }, "Principal"); tout.Visibility = Visibility.Collapsed; tout.Margin = new Thickness(0, 0, 8, 0);
      encore = UI.Bouton("Revérifier", () => _ = Voir(), "Second"); var bo = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center }; bo.Children.Add(tout); bo.Children.Add(encore); var h = new DockPanel(); DockPanel.SetDock(bo, Dock.Right); h.Children.Add(bo); h.Children.Add(d); s.Children.Add(UI.Carte(h)); s.Children.Add(liste);
      Rubrique(s, "Quelque chose ne va pas ?"); s.Children.Add(UI.Groupe(Problemes.Pannes.Select(o => { var b = UI.Bouton(o.Bouton, () => Avance.Ouvrir(o), "Second"); System.Windows.Automation.AutomationProperties.SetName(b, o.Titre); return (UIElement)UI.Ligne(null, o.Titre, o.Detail, b); }))); var aide = UI.Texte("Avant une grosse réparation, crée un point de restauration dans « Avancé ».", 12.5, "Gris"); aide.Margin = new Thickness(4, 12, 4, 0); s.Children.Add(aide); _ = Voir();
    }

    // ---- Alléger ----
    void Alleger(StackPanel s) {
      Intro(s, "Ce que Windows fait tourner sans te le demander. Les choix cochés ne t'enlèvent rien d'utile ; les autres ont un petit prix, écrit dessous. Tout se remet comme avant.");
      if (Programme.Seul == null) { Rubrique(s, "Tes gros logiciels"); Repos.Page(s); Rubrique(s, "Windows"); }
      var sur = new[] { "bing", "ia", "edge", "widgets", "partage", "donnees", "inventaire", "services" }; var veut = new List<(CheckBox c, Reglage r, ReglagePC pc)>(); var faits = new List<string>(); var reste = new List<UIElement>(); Button go = null; var etat = UI.Texte("", 13.5, "Gris"); void Dire() { int n = veut.Count(x => x.c.IsChecked == true); go.IsEnabled = n > 0; etat.Text = veut.Count == 0 ? "Tout est déjà allégé" : n == 0 ? "Rien de coché" : n == 1 ? "1 choix" : n + " choix"; }
      void Poser(string t, string d, bool actif, bool coche, Reglage r, ReglagePC pc) { if (actif) { faits.Add(t); return; } var c = UI.Inter(coche, v => Dire(), t); veut.Add((c, r, pc)); reste.Add(UI.Ligne(null, t, d, c)); }
      foreach (var r in Reglage.Tous.Where(r => r.Agacant || r.Titre.Contains("publicités") || r.Titre.Contains("jeux") || r.Titre.Contains("animations"))) Poser(r.Titre, r.Detail, r.Actif, !r.Titre.Contains("animations"), r, null); foreach (var r in Avance.Tous.Where(r => sur.Contains(r.Id) || r.Id == "fond")) Poser(r.Titre, r.Detail, r.Actif, sur.Contains(r.Id), null, r);
      var m = new Natif.MEMOIRE { dwLength = 64 }; var ch = UI.Texte(" ", 12.5, "Gris"); ch.Margin = new Thickness(4, 0, 0, 12); s.Children.Add(ch); Task.Run(() => (Process.GetProcesses().Length, Natif.GlobalMemoryStatusEx(ref m) ? m.dwMemoryLoad : 0)).ContinueWith(t => ch.Text = "En ce moment : " + t.Result.Item1 + " processus, " + t.Result.Item2 + " % de la mémoire.", TaskScheduler.FromCurrentSynchronizationContext());
      if (reste.Count > 0) s.Children.Add(UI.Groupe(reste));
      go = UI.Bouton("Alléger", async () => {
        go.IsEnabled = false; etat.Text = "En cours…"; bool ok = true; var l = veut.Where(x => x.c.IsChecked == true).ToList(); foreach (var x in l.Where(x => x.r != null)) try { x.r.Mettre(true); ok &= x.r.Actif; } catch (Exception e) { Journal.Note(x.r.Titre, e); ok = false; } var a = l.Where(x => x.pc != null).Select(x => x.pc.Id + "=1").ToList(); if (a.Count > 0) ok &= await Avance.Demander(string.Join(",", a));
        if (vue.Content == s) Rafraichir(); Message.Show(ok ? "C'est fait. Redémarre le PC pour sentir la différence." : "Tout n'a pas été appliqué : la demande a été refusée, ou Windows bloque un réglage sur ce PC.", "Limpide");
      }, "Principal"); var bas = new DockPanel { Margin = new Thickness(4, 16, 0, 0) }; DockPanel.SetDock(go, Dock.Right); bas.Children.Add(go); bas.Children.Add(etat); s.Children.Add(bas); Dire(); if (faits.Count > 0) { Rubrique(s, "Déjà fait"); s.Children.Add(UI.Carte(UI.Texte(string.Join("\n", faits), 13, "Gris"))); }
      Rubrique(s, "Le plus efficace ensuite"); s.Children.Add(UI.Groupe(new UIElement[] { UI.Ligne(null, "Programmes au démarrage", "C'est souvent là que se cache le plus gros gain.", UI.Bouton("Choisir", () => Aller(Rang("Démarrage")), "Second")), UI.Ligne(null, "Ce qui consomme en ce moment", "Mémoire et processeur, programme par programme.", UI.Bouton("Voir", () => Aller(Rang("Accueil")), "Second")) }));
    }

    // ---- Nettoyage ----
    void Menage(StackPanel s) => Inutile.Page(s, () => Moi);

    // ---- Démarrage ----
    internal static void Lancements(StackPanel s) {
      Intro(s, "Ces programmes s'ouvrent avec Windows. C'est ici que tu gagnes le plus : garde ton antivirus et tes pilotes (son, carte graphique, pavé tactile), coupe ce que tu peux ouvrir toi-même. Rien n'est désinstallé.");
      var l = Demarrage.Lister();
      if (l.Count == 0) { s.Children.Add(UI.Carte(UI.Texte("Aucun programme ne se lance tout seul.", 13.5, "Gris"))); return; }
      s.Children.Add(UI.Groupe(l.Select(x => {
        var i = new Image { Width = 30, Height = 30 }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); var exe = x.Exe; if (exe.Length > 2 && exe[1] == ':') Applis.Icone(exe, src => i.Source = src);
        CheckBox c = null; c = UI.Inter(x.Actif, async v => { c.IsEnabled = false; await Demarrage.Changer(x, v); UI.Fixer(c, x.Actif); c.IsEnabled = true; }, x.Nom);
        var nom = x.Genre == "StartupFolder" ? System.IO.Path.GetFileNameWithoutExtension(x.Nom) : x.Nom; var qui = exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && File.Exists(exe) ? Applis.NomExe(exe) : "";
        return (UIElement)UI.Ligne(i, nom, (qui != nom && qui != "" ? qui : "") + (x.Machine ? (qui != nom && qui != "" ? " · " : "") + "Tous les comptes, Windows demandera l'autorisation" : ""), c);
      })));
    }

    // ---- Réglages de Windows ----
    internal static void Options(StackPanel s) {
      Intro(s, "Chaque interrupteur garde la valeur d'origine et la remet quand tu le coupes. Aucun droit administrateur n'est nécessaire.");
      var note = new StackPanel { Visibility = Visibility.Collapsed };
      UIElement L(Reglage r) => UI.Ligne(null, r.Titre, r.Detail, Essayer(r, note));
      Rubrique(s, "Ce que Windows t'impose"); s.Children.Add(UI.Groupe(Reglage.Tous.Where(r => r.Agacant).Select(L))); var bis = UI.Texte("« Tout optimiser » retire aussi Bing, Copilot et les boutons IA, avec ton accord d'administrateur.", 12.5, "Gris"); bis.Margin = new Thickness(4, 9, 4, 0); s.Children.Add(bis);
      Rubrique(s, "Vitesse et confort"); s.Children.Add(UI.Groupe(Reglage.Tous.Where(r => !r.Agacant).Select(L)));
      var b = UI.Bouton("Relancer l'Explorateur", () => { foreach (var p in Process.GetProcessesByName("explorer")) try { if (p.SessionId == Process.GetCurrentProcess().SessionId) p.Kill(); } catch { } note.Visibility = Visibility.Collapsed; }, "Second");
      note.Children.Add(UI.Carte(UI.Ligne(null, "Un réglage attend l'Explorateur", "Il s'appliquera à la prochaine ouverture de session, ou tout de suite si tu le relances (tes dossiers ouverts se fermeront).", b), 12)); note.Margin = new Thickness(0, 12, 0, 0); s.Children.Add(note);
    }
    internal static CheckBox Essayer(Reglage r, UIElement note) {
      CheckBox c = null;
      c = UI.Inter(r.Actif, v => { try { r.Mettre(v); if (r.Explorateur) note.Visibility = Visibility.Visible; } catch (Exception e) { Journal.Note(r.Titre, e); Message.Show("Windows a refusé ce réglage sur ce PC (souvent un PC géré par une entreprise ou une école).", "Limpide"); } UI.Fixer(c, r.Actif); }, r.Titre);
      return c;
    }

    // ---- Réglages avancés ----
    internal static void Avances(StackPanel s, Action refaire) {
      Intro(s, "Ceux-ci changent Windows pour tous les comptes. Choisis, puis applique : Windows demande l'autorisation une seule fois. Limpide garde les valeurs d'origine et ne touche ni à l'antivirus ni aux mises à jour de sécurité.");
      var voulus = new Dictionary<string, bool>(); var etat = UI.Texte("Aucun changement en attente", 13.5, "Gris"); Button go = null;
      void Dire() { int n = voulus.Count; go.IsEnabled = n > 0; etat.Text = n == 0 ? "Aucun changement en attente" : n == 1 ? "1 changement en attente" : n + " changements en attente"; }
      var inter = new List<CheckBox>();
      s.Children.Add(UI.Groupe(Avance.Tous.Select(r => { bool actif = r.Actif; var c = UI.Inter(actif, v => { if (v == actif) voulus.Remove(r.Id); else voulus[r.Id] = v; Dire(); }, r.Titre); inter.Add(c); return (UIElement)UI.Ligne(null, r.Titre, r.Detail, c); })));
      go = UI.Bouton("Appliquer", async () => {
        go.IsEnabled = false; foreach (var c in inter) c.IsEnabled = false; etat.Text = "En cours…";
        bool ok = await Avance.Demander(string.Join(",", voulus.Select(x => x.Key + "=" + (x.Value ? 1 : 0))));
        if (s.IsLoaded) refaire();
        Message.Show(ok ? "C'est fait. Redémarre le PC pour que tout soit pris en compte." : "Tout n'a pas été appliqué : la demande a été refusée, ou Windows bloque un réglage sur ce PC. Les interrupteurs montrent l'état réel.", "Limpide");
      }, "Principal"); go.IsEnabled = false;
      var bas = new DockPanel { Margin = new Thickness(4, 16, 0, 0) }; DockPanel.SetDock(go, Dock.Right); bas.Children.Add(go); bas.Children.Add(etat); s.Children.Add(bas);
      Rubrique(s, "Outils de réparation et de nettoyage");
      s.Children.Add(UI.Groupe(Avance.Outils.Select(o => (UIElement)UI.Ligne(null, o.Titre, o.Detail, UI.Bouton(o.Bouton, () => Avance.Ouvrir(o), "Second")))));
    }

    // ---- Retour arrière ----
    static UIElement LigneRemettre() => UI.Ligne(null, "Remettre les réglages de Windows", "Chaque réglage retrouve la valeur qu'il avait avant Limpide.", UI.Bouton("Remettre", async () => { Reglage.ToutRendre(); Fonds.Rendre(); bool ok = !Avance.Touche || await Avance.Demander("rendre"); Message.Show(ok ? "Les réglages d'origine sont de retour." : "Les réglages avancés n'ont pas été remis : il faut accepter la demande de Windows.", "Limpide"); }, "Second"));
    internal static UIElement Remettre() => UI.Groupe(new[] { LigneRemettre() });
    void Retour(StackPanel s) {
      Intro(s, "Tout ce que Limpide change est réversible.");
      var l = new List<UIElement>(); if (Programme.Seul == null) l.Add(
        UI.Ligne(null, "Retrouver le bureau Windows", "Referme la barre et le Dock, la barre des tâches revient comme avant.", UI.Bouton("Désactiver", Programme.Desactiver, "Second"))); l.Add(LigneRemettre());
      if (Installation.Installe && Programme.Seul == null) l.Add(UI.Ligne(null, "Désinstaller Limpide", "Fait les deux étapes ci-dessus puis supprime le programme.", UI.Bouton("Désinstaller…", () => { if (Installation.Confirmer()) Programme.Quitter(() => Process.Start(Installation.Exe, "--desinstaller --oui")); }, "Second")));
      s.Children.Add(UI.Groupe(l));
      var v = UI.Texte($"Limpide {Maj.Nom} · MyBlackWhite · Limpide demande seulement à GitHub le numéro de la dernière version.", 12, "Gris"); v.Margin = new Thickness(4, 18, 0, 0); s.Children.Add(v);
      if (Programme.Seul == null) { var li = UI.Bouton("Licences", () => Pieces.Licences(Moi), "Plat"); li.HorizontalAlignment = HorizontalAlignment.Left; s.Children.Add(li); }
    }
  }
}
