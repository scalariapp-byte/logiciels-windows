using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Limpide {
  /// <summary>Le Dock : applis épinglées et ouvertes, effet de loupe, glisser pour ranger.</summary>
  class DockBas {
    class Case { public string Id, Nom; public Grid Vue; public Touche Touche; public FrameworkElement Eclat; public bool Vu; public Border Point; public double Ech = 1, X = double.NaN; public bool Lance; public List<Fenetre> Fen = new List<Fenetre>(); public bool Epingle; public Aspiration.Mini Mini; public FrameworkElement Petite; public IntPtr H; public double Desc; public DateTime Appel; public Border Pastille; }
    const double Ecart = 4, Marge = 7, Bas = 7;
    public readonly Window F = UI.Calque(true); readonly Place place;
    readonly Canvas toile = new Canvas { Background = null }; readonly Border fond = new Plaque { BorderThickness = new Thickness(1), Ombre = 4, Epais = true }.Arrondir(13), bulle = new Plaque { Ombre = 3, Padding = new Thickness(10, 4, 10, 5), BorderThickness = new Thickness(1), IsHitTestVisible = false, Visibility = Visibility.Collapsed }.Arrondir(7);
    readonly Border trait = new Border { Width = 1, IsHitTestVisible = false }; readonly TextBlock nomBulle = UI.Texte("", 13);
    readonly List<Case> cases = new List<Case>(); readonly DispatcherTimer souris = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(90) };
    double largeur, glisse; bool dedans, anime, menuOuvert, bouge; Case tenue; Point depart; DateTime horsDepuis = DateTime.Now; TimeSpan derniere;
    double T => Config.I.TailleDock;
    double HauteurFond => T + 2 * Marge + 6;
    double HauteurFenetre => HauteurFond + Bas + T * .6 + 46;

    public Moniteur E;
    bool Mien(IntPtr h) { var m = Fenetres.EcranDe(h); return m == E.M || E.Principal && Programme.DockDe(h) == this; }
    public DockBas(Moniteur ecran, int numero) {
      E = ecran; F.Title = "Limpide, Dock" + (numero > 1 ? ", écran " + numero : ""); F.AllowDrop = true;
      fond.SetResourceReference(Border.BackgroundProperty, "Panneau"); fond.SetResourceReference(Border.BorderBrushProperty, "Bord");
      bulle.SetResourceReference(Border.BackgroundProperty, "Menu"); bulle.SetResourceReference(Border.BorderBrushProperty, "Bord"); bulle.Child = nomBulle; nomBulle.TextWrapping = TextWrapping.NoWrap;
      trait.SetResourceReference(Border.BackgroundProperty, "Gris"); trait.Opacity = .4;
      toile.Children.Add(fond); toile.Children.Add(trait); toile.Children.Add(bulle); Panel.SetZIndex(bulle, 50);
      F.Content = toile;
      F.MouseEnter += (s, e) => { dedans = true; Animer(); };
      F.MouseMove += (s, e) => { dedans = true; Tirer(); Animer(); };
      F.MouseLeave += (s, e) => { if (tenue == null) { dedans = false; Animer(); } };
      F.MouseLeftButtonUp += (s, e) => Lacher();
      F.LostMouseCapture += (s, e) => { tenue = null; bouge = false; Animer(); };
      F.DragOver += (s, e) => { e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Link : DragDropEffects.None; e.Handled = true; };
      F.Drop += (s, e) => { if (e.Data.GetData(DataFormats.FileDrop) is string[] f) { foreach (var x in f) if (!Config.I.Dock.Contains(x)) Config.I.Dock.Add(x); Config.I.Ecrire(); Programme.ChaqueDock(d => d.Relire()); } };
      F.Show();
      place = new Place(F, false, () => E);
      souris.Tick += (s, e) => Guetter();
      Placer(); horsDepuis = DateTime.Now.AddSeconds(4);       // le temps de le voir avant qu'il se range
      Fenetres.Change += Relire; Relire();
    }
    public IntPtr Poignee => UI.Poignee(F);
    /// <summary>Le haut de la touche d'une fenêtre, en pixels de l'écran : c'est là qu'elle est aspirée.</summary>
    public Rect Cible(IntPtr h, bool entree) {
      if (entree && Config.I.Miniatures) { arrive = h; Relire(); arrive = IntPtr.Zero; }
      var e = E.R; var k = E.K; var cle = Fenetres.Ouvertes.FirstOrDefault(f => f.H == h)?.Cle; var c = cases.FirstOrDefault(x => x.H == h) ?? cases.FirstOrDefault(x => x.Id == cle);
      double l = T * .8, x = c == null ? largeur / 2 : !double.IsNaN(c.X) ? c.X + Cote(c) / 2 : (largeur - Total) / 2 + cases.TakeWhile(q => q != c).Sum(q => Cote(q) + Ecart) + (Separe && !c.Epingle ? Ecart : 0) + Cote(c) / 2, y = HauteurFenetre - Bas - (glisse > 0 ? 0 : HauteurFond * .62);
      if (c != null) Enfoncer(c.Id, false);
      return new Rect(e.Left + (x - l / 2) * k, e.Bottom - (HauteurFenetre - y) * k, l * k, T * .5 * k);
    }
    IntPtr arrive;                // fenêtre en train d'être réduite : sa miniature réserve déjà sa place
    double Total => cases.Sum(c => Cote(c) + Ecart) - Ecart + (Separe ? Ecart : 0);
    public void Reveiller() => Animer();
    public void Placer() {
      var e = E.Taille; largeur = e.Width;
      place.Reserver(Config.I.DockAuto ? 0 : HauteurFond + Bas + 2);
      UI.Placer(F, E, 0, e.Height - HauteurFenetre, e.Width, HauteurFenetre);
      if (Config.I.DockAuto) souris.Start(); else { souris.Stop(); glisse = 0; }
      foreach (var c in cases) c.X = double.NaN;
      Animer();
    }
    public void Refaire() { place.Refaire(); Placer(); }
    public void Fermer() { souris.Stop(); CompositionTarget.Rendering -= Image; Fenetres.Change -= Relire; place.Liberer(); foreach (var c in cases) c.Mini?.Fermer(); F.Close(); }

    /// <summary>Masquage automatique : le Dock revient quand la souris touche le bas de l'écran.</summary>
    void Guetter() {
      int veut = glisse == 1 && Memoire.Inactif > 20 ? 400 : 90; if ((int)souris.Interval.TotalMilliseconds != veut) souris.Interval = TimeSpan.FromMilliseconds(veut);       // personne devant le PC : on regarde moins souvent
      Natif.GetCursorPos(out var p); var e = E.R; var k = E.K;
      bool surEcran = p.X >= e.Left && p.X < e.Right && p.Y >= e.Top && p.Y < e.Bottom;
      bool pres = surEcran && p.Y >= e.Bottom - (glisse == 0 ? (HauteurFond + Bas) * k : 2);
      bool un = cases.Any(Seule); if (un != seules) { seules = un; Aspiration.Noter(F.Title + " : " + (un ? "sort seule, " + string.Join(", ", cases.Where(Seule).Select(c => c.Nom)) + (glisse > 0 ? "" : " (Dock déjà là)") : "appel fini")); Animer(); }
      if (pres || Fenetres.Demarrer == E.M || menuOuvert || tenue != null || dedans && glisse == 0) horsDepuis = DateTime.Now;
      double vers = (DateTime.Now - horsDepuis).TotalMilliseconds > 450 ? 1 : 0;
      if (vers != glisse) { glisse = vers; Aspiration.Noter(F.Title + (vers == 1 ? " : rentré" : Fenetres.Demarrer == E.M ? " : sorti avec le menu Démarrer" : " : sorti")); if (vers == 1) dedans = false; Animer(); }
    }

    bool seules;
    /// <summary>Dock masqué : l'appli qui appelle sort seule, quelques secondes.</summary>
    static bool Seule(Case c) => (DateTime.Now - c.Appel).TotalSeconds < 9;
    static readonly System.Text.RegularExpressions.Regex Nombre = new System.Text.RegularExpressions.Regex(@"^\((\d{1,3})\+?\) ");
    void Signaler(Case c) {       // un nombre quand l'appli l'écrit dans son titre, comme « (3) Messages » ; sinon un simple point
      if (c.H != IntPtr.Zero) return; var l = c.Fen.Where(f => Fenetres.Appels.ContainsKey(f.H)).Select(f => Fenetres.Appels[f.H]).ToList(); var n = c.Fen.Select(f => Nombre.Match(f.Titre)).Where(m => m.Success).Select(m => int.Parse(m.Groups[1].Value)).DefaultIfEmpty(0).Max();
      var a = l.Count > 0 ? l.Max() : default(DateTime); if (a != c.Appel) { c.Appel = a; Animer(); }
      if (n == 0 && l.Count == 0) { if (c.Pastille != null) { c.Vue.Children.Remove(c.Pastille); c.Pastille = null; } return; }
      if (c.Pastille == null) { c.Pastille = new Border { MinWidth = 11, Height = 11, Background = new SolidColorBrush(Color.FromRgb(0xE5, 0x3E, 0x3E)), BorderBrush = Brushes.White, BorderThickness = new Thickness(1.2), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, -3, -3, 0), IsHitTestVisible = false }; c.Vue.Children.Add(c.Pastille); }
      c.Pastille.Height = n > 0 ? 18 : 12; c.Pastille.MinWidth = c.Pastille.Height; c.Pastille.CornerRadius = new CornerRadius(c.Pastille.Height / 2); if (n == 0) c.Pastille.Child = null;
      else if (!(c.Pastille.Child is TextBlock t && t.Text == n.ToString())) { var q = UI.Texte(n.ToString(), 11, "Texte", true); q.Foreground = Brushes.White; q.Margin = new Thickness(4, 0, 4, 0); q.HorizontalAlignment = HorizontalAlignment.Center; q.VerticalAlignment = VerticalAlignment.Center; q.TextWrapping = TextWrapping.NoWrap; c.Pastille.Child = q; }
    }
    // ---- Contenu ----
    public void Relire() {
      var avant = F.Visibility; F.Visibility = Fenetres.PleinSur(E.M) || BarreWindows.EnApercu ? Visibility.Hidden : Visibility.Visible; if (avant != F.Visibility) Animer();
      if (Config.I.Dock == null) { if (Applis.Toutes.Count == 0) return; Config.I.Dock = Applis.DockDeDepart(); Config.I.FichiersPoses = Config.I.NavigateurPose = true; Config.I.Ecrire(); }
      if (!Config.I.NavigateurPose) { Config.I.NavigateurPose = true; if (!Config.I.Dock.Contains(":navigateur")) Config.I.Dock.Insert(Config.I.Dock.IndexOf(":fichiers") + 1, ":navigateur"); Config.I.Ecrire(); }
      if (!Config.I.FichiersPoses) { Config.I.FichiersPoses = true; if (!Config.I.Dock.Contains(":fichiers")) Config.I.Dock.Insert(0, ":fichiers"); Config.I.Ecrire(); }       // mise à jour depuis une version qui ne l'avait pas
      if (bouge) return;                                     // on ne réorganise pas sous la main de l'utilisateur
      var groupes = Fenetres.Ouvertes.Where(f => !Config.I.DockParEcran || Mien(f.H)).GroupBy(f => f.Cle).ToDictionary(g => g.Key, g => g.ToList());
      var veut = new List<(string id, string nom, bool ep)>();
      foreach (var id in Config.I.Dock) { var n = id == ":applis" ? "Applications" : id == ":limpide" ? "Limpide" : id == ":fichiers" ? "Fichiers" : id == ":navigateur" ? "Navigateur" : id.StartsWith(":b:") ? Disposition.ParDock(id) is Piece pi && pi.Presente ? pi.Nom : null : Applis.ParId(id)?.Nom; if (n != null) veut.Add((id, n, true)); }
      foreach (var g in groupes.OrderBy(g => cases.FindIndex(c => c.Id == g.Key) is int i && i >= 0 ? i : 999)) if (!Config.I.Dock.Contains(g.Key)) veut.Add((g.Key, g.Value[0].Appli?.Nom ?? Applis.NomExe(g.Value[0].Exe), false));
      if (Config.I.Miniatures) foreach (var f in Fenetres.Ouvertes.Where(f => (f.H == arrive || Natif.IsIconic(f.H)) && Mien(f.H)).OrderBy(f => cases.FindIndex(c => c.H == f.H) is int i && i >= 0 ? i : 999).Take(6)) { var id = ":mini:" + f.H; veut.Add((id, f.Titre, false)); groupes[id] = new List<Fenetre> { f }; }
      veut.Add((":corbeille", "Corbeille", false));
      var suite = new List<Case>();
      foreach (var v in veut) {
        var c = cases.FirstOrDefault(x => x.Id == v.id) ?? Creer(v.id, v.id.StartsWith(":mini:") ? groupes[v.id][0] : null);
        c.Nom = v.nom; c.Epingle = v.ep; c.Fen = groupes.TryGetValue(v.id, out var l) ? l : new List<Fenetre>();
        c.Point.Visibility = c.Fen.Count > 0 && c.H == IntPtr.Zero ? Visibility.Visible : Visibility.Hidden;
        System.Windows.Automation.AutomationProperties.SetName(c.Vue, c.Nom); Signaler(c);
        suite.Add(c);
      }
      foreach (var c in cases.Except(suite)) { toile.Children.Remove(c.Vue); c.Mini?.Fermer(); }
      bool change = !cases.SequenceEqual(suite);
      cases.Clear(); cases.AddRange(suite);
      if (change) Animer();
    }

    /// <summary>Redessine toutes les touches.</summary>
    public void Rehabiller() { foreach (var c in cases) { toile.Children.Remove(c.Vue); c.Mini?.Fermer(); } cases.Clear(); Relire(); }

    Case Creer(string id, Fenetre mini = null) {
      var c = new Case { Id = id, Vue = new Grid { Background = Brushes.Transparent, Cursor = Cursors.Arrow }, Touche = new Touche { Retrait = .035, Fil = id == ":applis" || id == ":corbeille" || id == ":fichiers" || id == ":navigateur" || id.StartsWith(":b:") || Deguise.Dessin(id) != null ? .35 : .5 },
        Point = new Jonc { Width = 14, Height = 2.5, CornerRadius = new CornerRadius(1.25), IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, -6) } };
      c.Point.SetResourceReference(Border.BackgroundProperty, "Texte");
      FrameworkElement dessin;
      if (id == ":applis") dessin = UI.Icone("grille", double.NaN, "Texte", 1.3);
      else if (id == ":limpide") { dessin = UI.Logo(out c.Eclat); }
      else if (id == ":fichiers") dessin = UI.Icone("dossier", double.NaN, "Texte", 1.3);
      else if (id == ":navigateur") dessin = UI.Icone("monde", double.NaN, "Texte", 1.3);
      else if (id.StartsWith(":b:")) dessin = UI.Icone(Disposition.ParDock(id)?.Dessin ?? "fenetres", double.NaN, "Texte", 1.3);
      else if (id == ":corbeille") dessin = UI.Icone("corbeille", double.NaN, "Texte", 1.3);
      else if (mini != null) {
        c.H = mini.H; c.Mini = new Aspiration.Mini(mini.H); var z = new Grid(); dessin = z;
        if (mini.Cle == ":limpide") c.Petite = UI.Logo(out c.Eclat); else if (mini.Cle == ":fichiers") c.Petite = UI.Icone("dossier", double.NaN, "Texte", 1.3); else if (mini.Cle == ":navigateur") c.Petite = UI.Icone("monde", double.NaN, "Texte", 1.3); else if (mini.Cle.StartsWith(":b:")) c.Petite = UI.Icone(Disposition.ParDock(mini.Cle)?.Dessin ?? "fenetres", double.NaN, "Texte", 1.3); else if (Deguise.Dessin(mini.Cle) is string dm) c.Petite = UI.Icone(dm, double.NaN, "Texte", 1.3); else { var i = new Image(); RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); Applis.Icone(mini.Cle, s => i.Source = s); c.Petite = i; }
        if (c.Mini.Prete) c.Petite.VerticalAlignment = VerticalAlignment.Bottom; z.Children.Add(c.Petite);       // la vue au-dessus, l'icône de l'appli dessous
      }
      else if (Deguise.Dessin(id) is string de) dessin = UI.Icone(de, double.NaN, "Texte", 1.3);
      else {
        var i = new Image(); RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); dessin = i;
        Applis.Icone(id, s => i.Source = s);
      }
      c.Touche.Child = dessin; c.Vue.Children.Add(c.Touche); c.Vue.Children.Add(c.Point);
      c.Vue.MouseLeftButtonDown += (s, e) => { tenue = c; depart = e.GetPosition(toile); bouge = false; F.CaptureMouse(); e.Handled = true; };
      c.Vue.MouseRightButtonUp += (s, e) => { Menu(c); e.Handled = true; };
      c.Vue.MouseUp += (s, e) => { if (e.ChangedButton == MouseButton.Middle && c.H == IntPtr.Zero) Applis.Lancer(c.Id); };
      toile.Children.Add(c.Vue);
      return c;
    }

    // ---- Gestes ----
    void Tirer() {
      if (tenue == null || !tenue.Epingle) return;
      var p = Mouse.GetPosition(toile);
      if (!bouge && (p - depart).Length < 9) return;
      bouge = true;
      int i = cases.IndexOf(tenue), n = cases.Count(c => c.Epingle);
      if (i > 0 && p.X < cases[i - 1].X + Cote(cases[i - 1]) / 2) { cases.RemoveAt(i); cases.Insert(i - 1, tenue); }
      else if (i < n - 1 && p.X > cases[i + 1].X + Cote(cases[i + 1]) / 2) { cases.RemoveAt(i); cases.Insert(i + 1, tenue); }
    }
    bool Retire => bouge && tenue != null && Mouse.GetPosition(toile).Y < HauteurFenetre - HauteurFond - Bas - T * .45;
    /// <summary>L'appli tenue est au-dessus de la corbeille : la lâcher, c'est la désinstaller.</summary>
    bool Jeter { get { if (!bouge || tenue == null || tenue.Id[0] == ':' || Retire) return false; var k = cases.FirstOrDefault(c => c.Id == ":corbeille"); var x = Mouse.GetPosition(toile).X; return k != null && x >= k.X && x < k.X + Cote(k); } }
    void Lacher() {
      var c = tenue; bool b = bouge, retire = Retire; if (Jeter) { tenue = null; bouge = false; if (F.IsMouseCaptured) F.ReleaseMouseCapture(); Relire(); Animer(); _ = Enlever(c); return; }
      tenue = null; bouge = false;
      if (F.IsMouseCaptured) F.ReleaseMouseCapture();
      if (c == null) return;
      if (!b) { Cliquer(c); return; }
      var vus = cases.Where(x => x.Epingle && !(retire && x == c)).Select(x => x.Id).ToList();
      vus.AddRange(Config.I.Dock.Where(id => !cases.Any(x => x.Id == id)));      // applis épinglées mais absentes pour l'instant (clé USB, mise à jour)
      Config.I.Dock = vus; Config.I.Ecrire(); Programme.ChaqueDock(d => d.Relire()); Animer();
    }
    static async System.Threading.Tasks.Task Enlever(Case c) => await Desinstaller.Lancer(Applis.ParId(c.Id) ?? new Appli { Id = c.Id, Nom = c.Nom });
    void Cliquer(Case c) {
      if (c.H != IntPtr.Zero) { Fenetres.Activer(c.H); return; }
      if (c.Id == ":corbeille") { Enfoncer(c.Id, false); System.Diagnostics.Process.Start("explorer.exe", "shell:RecycleBinFolder"); return; }
      if (c.Fen.Count == 0 || c.Id == ":applis") { if (c.Id == ":applis") Enfoncer(c.Id, false); Applis.Lancer(c.Id); return; }
      if (c.Fen.Any(f => f.H == Fenetres.Active) && !Natif.IsIconic(Fenetres.Active)) {
        if (c.Fen.Count == 1) Fenetres.Reduire(Fenetres.Active);
        else { var l = c.Fen.OrderBy(f => f.H.ToInt64()).ToList(); Fenetres.Activer(l[(l.FindIndex(f => f.H == Fenetres.Active) + 1) % l.Count].H); }   // passe à la suivante
      } else Fenetres.Activer(c.Fen[0].H);
    }
    /// <summary>La touche s'enfonce au lancement et remonte quand la fenêtre arrive (au plus 4 s après, 1,2 s si l'appli était déjà ouverte).</summary>
    public void Enfoncer(string id, bool attendre = true) {
      if (id.StartsWith(":")) attendre = false;                // nos propres fenêtres s'ouvrent tout de suite
      var c = cases.FirstOrDefault(x => x.Id == id); if (c == null || c.Lance) return;
      int avant = c.Fen.Count; var debut = DateTime.Now; c.Lance = true; c.Touche.Enfoncee = true;
      var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
      t.Tick += (s, e) => { double ms = (DateTime.Now - debut).TotalMilliseconds; if (ms < 260 || attendre && c.Fen.Count <= avant && ms < (avant > 0 ? 1200 : 4000)) return; t.Stop(); c.Lance = false; c.Touche.Enfoncee = c == tenue && !bouge; }; t.Start();
    }
    void Menu(Case c) {
      var m = new ContextMenu();
      foreach (var f in c.Fen.Take(12)) m.Items.Add(UI.Entree(f.Titre, () => Fenetres.Activer(f.H)));
      if (c.Fen.Count > 0) m.Items.Add(new Separator());
      if (c.H != IntPtr.Zero) m.Items.Add(UI.Entree("Fermer la fenêtre", () => Fenetres.Fermer(c.H)));
      else if (c.Id == ":corbeille") { m.Items.Add(UI.Entree("Ouvrir", () => Cliquer(c))); m.Items.Add(UI.Entree("Vider la corbeille…", () => Natif.SHEmptyRecycleBin(IntPtr.Zero, null, 0))); }
      else {
        m.Items.Add(UI.Entree(c.Fen.Count > 0 && (c.Id[0] != ':' || c.Id == ":fichiers" || c.Id == ":navigateur") ? "Nouvelle fenêtre" : "Ouvrir", () => { Applis.Lancer(c.Id); }));
        m.Items.Add(c.Epingle ? UI.Entree("Retirer du Dock", () => { Config.I.Dock.Remove(c.Id); Config.I.Ecrire(); Programme.ChaqueDock(d => d.Relire()); }) : UI.Entree("Garder dans le Dock", () => { Config.I.Dock.Add(c.Id); Config.I.Ecrire(); Programme.ChaqueDock(d => d.Relire()); }));
        if (c.Id[0] != ':' && !Masquees.Est(c.Id)) m.Items.Add(UI.Entree("Masquer cette appli", () => Masquees.Mettre(c.Id, true)));
        if (Applis.ParId(c.Id) is Appli ap && Desinstaller.Possible(ap)) m.Items.Add(UI.Entree("Désinstaller…", () => { _ = Enlever(c); }));
        if (c.Id != ":applis" && (!c.Id.StartsWith(":b:") || Programme.Noms.Contains(c.Id.Substring(3)))) m.Items.Add(UI.Entree("Où s'ouvre cette appli…", () => Places.Editer(Places.Cle(c.Id), c.Nom)));
        if (c.Fen.Count > 0) { m.Items.Add(new Separator()); m.Items.Add(UI.Entree("Quitter", () => { foreach (var f in c.Fen.ToList()) Fenetres.Fermer(f.H); })); }
      }
      Natif.SetForegroundWindow(UI.Poignee(F));
      m.PlacementTarget = c.Vue; m.Placement = PlacementMode.Top; m.VerticalOffset = -6;
      menuOuvert = true; m.Closed += (s, e) => { menuOuvert = false; dedans = F.IsMouseOver; Animer(); };
      m.IsOpen = true;
    }

    // ---- Dessin : ne tourne que pendant une animation ----
    double Cote(Case c) => T * c.Ech;
    void Animer() { if (anime) return; anime = true; derniere = TimeSpan.Zero; CompositionTarget.Rendering += Image; }
    double descente, arrondi = -1;
    void Image(object s, EventArgs e) {
      var t = ((RenderingEventArgs)e).RenderingTime;
      if (t == derniere) return;
      double dt = derniere == TimeSpan.Zero ? .016 : Math.Min(.05, (t - derniere).TotalSeconds); derniere = t;
      double doux = 1 - Math.Exp(-dt * 22); bool calme = true;
      void Vers(ref double v, double but, double seuil) { if (double.IsNaN(v) || Math.Abs(but - v) < seuil) v = but; else { v += (but - v) * doux; calme = false; } }

      var m = Mouse.GetPosition(toile); double sol = HauteurFenetre - Bas;
      bool loupe = Config.I.Loupe && dedans && !menuOuvert && glisse == 0 && m.Y > sol - HauteurFond - T * .6;
      double total = cases.Sum(c => Cote(c) + Ecart) - Ecart + (Separe ? Ecart : 0), x = (largeur - total) / 2;
      foreach (var c in cases) {
        double but = 1;
        if (loupe) { double d = Math.Abs(m.X - (x + Cote(c) / 2)) / (T * 2.6); if (d < 1) but = 1 + .5 * (.5 + .5 * Math.Cos(Math.PI * d)); }
        x += Cote(c) + Ecart; Vers(ref c.Ech, but, .002);
      }
      Vers(ref descente, glisse, .004);
      double plus = descente * (HauteurFond + Bas + 8);
      total = cases.Sum(c => Cote(c) + Ecart) - Ecart + (Separe ? Ecart : 0); x = (largeur - total) / 2; double x0 = x;
      trait.Visibility = Separe ? Visibility.Visible : Visibility.Collapsed;
      Case survol = null;
      for (int i = 0; i < cases.Count; i++) {
        var c = cases[i]; double k = Cote(c);
        if (i > 0 && cases[i - 1].Epingle && !c.Epingle) { Canvas.SetLeft(trait, x); Canvas.SetTop(trait, sol - HauteurFond + 12 + plus); trait.Height = HauteurFond - 24; x += Ecart; }
        bool tire = bouge && c == tenue;
        if (tire) { c.X = m.X - k / 2; calme = false; } else if (bouge || double.IsNaN(c.X)) Vers(ref c.X, x, .3); else c.X = x;
        Vers(ref c.Desc, glisse > 0 && Seule(c) ? 0 : glisse, .004); double ms = (DateTime.Now - c.Appel).TotalMilliseconds, saut = 0; if (ms < 1500 && SystemParameters.ClientAreaAnimation) { saut = Math.Abs(Math.Sin(ms / 1500 * Math.PI * 3)) * T * .34 * (1 - ms / 1500); calme = false; }       // elle sautille
        c.Vue.Width = c.Vue.Height = k; Touche.SetOrigine(c.Touche, new Point(Toile.Coeur.X + c.X - largeur / 2, Toile.Coeur.Y - k * .45)); c.Touche.Enfoncee = c.Lance || c == tenue && !bouge;      // la toile reste fixe, les touches passent devant
        Canvas.SetLeft(c.Vue, c.X); Canvas.SetTop(c.Vue, tire ? m.Y - k / 2 : sol - Marge - 6 - k + c.Desc * (HauteurFond + Bas + 8) - saut);
        if (c.Mini != null) {
          if (c.Mini.Prete) c.Petite.Height = k * .27; var ec = E.R; var ek = E.K; double haut = sol - Marge - 6 - k + plus;
          c.Mini.Placer(new Rect(ec.Left + (c.X + k * .1) * ek, ec.Bottom - (HauteurFenetre - haut - k * .1) * ek, k * .8 * ek, k * .5 * ek), F.Visibility == Visibility.Visible && glisse == 0 && Natif.IsIconic(c.H) && !Aspiration.EnVol(c.H));
        }
        Panel.SetZIndex(c.Vue, tire ? 40 : 1); c.Vue.Opacity = tire && Retire ? .45 : 1;
        if (loupe && m.X >= x - Ecart / 2 && m.X < x + k + Ecart / 2) survol = c;
        x += k + Ecart;
      }
      fond.Width = Math.Max(0, total + 2 * Marge + 8); fond.Height = HauteurFond; double rond = Config.I.Relief ? -1 : Math.Round(HauteurFond * .36 * Math.Max(.3, Theme.Actuel.Arrondi)); if (rond != arrondi) { arrondi = rond; if (rond < 0) fond.Arrondir(13); else fond.CornerRadius = new CornerRadius(rond); } Canvas.SetLeft(fond, x0 - Marge - 4); Canvas.SetTop(fond, sol - HauteurFond + plus);
      if (!loupe && dedans && !menuOuvert && glisse == 0) survol = cases.FirstOrDefault(c => m.X >= c.X && m.X < c.X + Cote(c) && m.Y > sol - HauteurFond);
      foreach (var c in cases) { bool vu = c == (bouge ? tenue : survol) || c.Appel != default(DateTime); if (vu == c.Vu) continue; c.Vu = c.Touche.Survolee = vu; if (c.Eclat != null) UI.Eclairer(c.Eclat, vu); }
      if (survol != null) {
        nomBulle.Text = Jeter ? "Désinstaller" : bouge && Retire ? "Retirer du Dock" : (bouge ? tenue : survol).Nom; var b = bouge ? tenue : survol;
        bulle.Visibility = Visibility.Visible; bulle.Measure(new Size(600, 100));
        Canvas.SetLeft(bulle, b.X + Cote(b) / 2 - bulle.DesiredSize.Width / 2); Canvas.SetTop(bulle, Math.Max(0, Canvas.GetTop(b.Vue) - bulle.DesiredSize.Height - 8));
      } else bulle.Visibility = Visibility.Collapsed;
      if (calme) { CompositionTarget.Rendering -= Image; anime = false; }
    }
    bool Separe => cases.Any(c => c.Epingle) && cases.Any(c => !c.Epingle);
  }
}
