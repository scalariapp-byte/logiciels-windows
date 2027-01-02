using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.NetworkInformation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Limpide {
  /// <summary>La barre des menus, en haut de l'écran.</summary>
  class Barre {
    public const double Hauteur = 34;
    public readonly Window F = UI.Calque(true); readonly Place place;
    readonly TextBlock nom = UI.Texte("Bureau", 13, "Texte", true), heure = UI.Texte("", 13), pile = UI.Texte("", 12.5);
    readonly ContentControl reseau = new ContentControl { Focusable = false }; readonly Button bPile, bSysteme, bFenetre, bReseau; readonly Rectangle jauge = new Rectangle { Height = 7, RadiusX = 1.5, RadiusY = 1.5, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(2, 0, 0, 0) };
    readonly DispatcherTimer t = new DispatcherTimer(DispatcherPriority.Background); string etatReseau;

    public Action Eclaircir = () => { };       // applique la transparence choisie
    public Moniteur E;
    public Barre(Moniteur e, int numero) {
      E = e; F.Title = "Limpide, barre des menus" + (numero > 1 ? ", écran " + numero : "");
      var g = new DockPanel { LastChildFill = false };
      var droite = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 6, 0) }; DockPanel.SetDock(droite, Dock.Right);
      var gauche = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(6, 0, 0, 0) };
      Button B(object c, string aide, Action a) { var b = UI.Bouton(c, a, "Touche"); b.Height = 26; b.MinWidth = 30; b.Padding = new Thickness(8, 0, 8, 1); b.Margin = new Thickness(2, 0, 2, 0); b.ToolTip = aide; b.Focusable = false; System.Windows.Automation.AutomationProperties.SetName(b, aide); return b; }

      var logo = UI.Logo(out var eclat, 17, "Texte", "Gris"); bSysteme = B(logo, "Menu du PC", () => Derouler(bSysteme, MenuPc())); bSysteme.MouseEnter += (s, e) => UI.Eclairer(eclat, true); bSysteme.MouseLeave += (s, e) => UI.Eclairer(eclat, false);
      nom.MaxWidth = 320; nom.TextTrimming = TextTrimming.CharacterEllipsis; nom.TextWrapping = TextWrapping.NoWrap;
      bFenetre = B(nom, "Actions sur la fenêtre", () => Derouler(bFenetre, MenuFenetre()));

      var cadre = new Grid { Width = 24, Height = 11, Margin = new Thickness(6, 1, 0, 0) };
      var bord = new Border { CornerRadius = new CornerRadius(3), BorderThickness = new Thickness(1) }; bord.SetResourceReference(Border.BorderBrushProperty, "Gris");
      cadre.Children.Add(bord); cadre.Children.Add(jauge);
      var sp = new StackPanel { Orientation = Orientation.Horizontal }; sp.Children.Add(pile); sp.Children.Add(cadre);
      bPile = B(sp, "Batterie", () => Programme.OuvrirParametres("Veille et batterie"));
      eveil = B(UI.Icone("tasse", 16), "Veille empêchée, cliquer pour la permettre", () => Eveil.Mettre(false)); eveil.Visibility = Visibility.Collapsed; Eveil.Change += Veille;
      var faits = new Dictionary<string, Button> { ["pc"] = bSysteme, ["fenetre"] = bFenetre, ["batterie"] = bPile, ["eveil"] = eveil, ["reseau"] = (bReseau = B(reseau, "Réseau", () => Programme.OuvrirReseau(bReseau))) };
      var rv = new StackPanel { Orientation = Orientation.Horizontal }; rv.Children.Add(UI.Icone("agenda", 15)); rdv.Margin = new Thickness(6, 0, 0, 0); rdv.MaxWidth = 220; rdv.TextWrapping = TextWrapping.NoWrap; rdv.TextTrimming = TextTrimming.CharacterEllipsis; rv.Children.Add(rdv); bRdv = B(rv, "Agenda", () => Fonctions.Ouvrir("Agenda", "Calendrier")); faits["Agenda"] = bRdv; Memo.Change += Horloge;
      heure.TextWrapping = TextWrapping.NoWrap;
      var quand = new StackPanel { Orientation = Orientation.Horizontal }; quand.Children.Add(heure); pastille.SetResourceReference(Border.BackgroundProperty, "Accent"); combien.FontWeight = FontWeights.SemiBold; pastille.Child = combien; quand.Children.Add(pastille); faits["heure"] = B(quand, "Calendrier et notifications", Programme.OuvrirVolet); bHeure = faits["heure"]; Notifs.Change += Neuves; Notifs.Vu += Neuves; Neuves();
      faits["icones"] = bFleche = B(UI.Icone("chevron", 15, "Texte", 2), "Petites icônes", () => Programme.OuvrirFleche(bFleche)); Plateau.Change += Petites; Petites();
      g.Children.Add(droite); g.Children.Add(gauche); var milieu = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center }; var tout = new Grid { Children = { g, milieu } };
      var toile = new Toile { Centre = new Point(.5, 1.5), Force = .6, Echelle = 1.3 };
      Ranger = () => { Petites();       // chaque bouton à l'endroit choisi dans « Disposition »
        foreach (var (p, zone) in new[] { (gauche, "gauche"), (milieu, "milieu"), (droite, "droite") }) p.Children.Clear(); foreach (var (_, d) in rangees) d.Children.Clear(); rangees.Clear();
        foreach (var (p, zone) in new[] { (gauche, "gauche"), (milieu, "milieu"), (droite, "droite") }) { StackPanel suite = null; string genre = null; foreach (var q in Disposition.De(zone).Select(Disposition.ParId).Where(q => q.Presente)) { if (!faits.TryGetValue(q.Id, out var b)) faits[q.Id] = b = B(UI.Icone(q.Dessin, q.Id == "loupe" ? 15 : 16, "Texte", q.Id == "loupe" ? 2 : 1.7), q.Nom, () => Disposition.Activer(q)); 
          // Le menu du PC, la fenêtre et l'heure ont leur touche ; les icônes voisines partagent la même
          var g2 = q.Id == "pc" || q.Id == "fenetre" || q.Id == "heure" ? null : q.Id == "icones" ? "petites" : "boutons"; if (g2 == null) { genre = null; p.Children.Add(b); continue; }
          if (g2 != genre) { genre = g2; suite = new StackPanel { Orientation = Orientation.Horizontal }; var t2 = new Touche { Height = 26, Child = suite, Margin = new Thickness(2, 0, 2, 0), VerticalAlignment = VerticalAlignment.Center }; rangees.Add((t2, suite)); p.Children.Add(t2); }
          if (q.Id == "icones") suite.Children.Add(petites); b.SetResourceReference(FrameworkElement.StyleProperty, "Nav"); b.Height = 21; b.MinWidth = 29; b.Padding = new Thickness(6, 0, 6, 0); b.Margin = new Thickness(0); suite.Children.Add(b); } }
        Tasser();
        Eclaircir();       // sinon on lirait l'heure à travers la toile
      }; Ranger(); F.MouseRightButtonUp += (s, e) => { e.Handled = true; var m = new ContextMenu(); m.Items.Add(UI.Entree("Choisir la place des boutons…", () => Programme.OuvrirPrincipal("Disposition"))); foreach (var (nt, vt) in new[] { ("Barre pleine", 0), ("Barre à moitié transparente", 50), ("Barre transparente", 100) }) { int w = vt; var en = UI.Entree(nt, () => { Config.I.BarreClaire = w; Config.I.Ecrire(); Programme.BarresClaires(); }); en.IsChecked = Math.Abs(Config.I.BarreClaire - w) < 1; m.Items.Add(en); } Natif.SetForegroundWindow(UI.Poignee(F)); m.PlacementTarget = F; m.Placement = PlacementMode.MousePoint; m.IsOpen = true; };
      var fondu = new LinearGradientBrush { EndPoint = new Point(1, 0) }; fondu.GradientStops.Add(new GradientStop(Colors.Transparent, .2)); fondu.GradientStops.Add(new GradientStop(Colors.White, .5)); fondu.GradientStops.Add(new GradientStop(Colors.Transparent, .78)); toile.OpacityMask = fondu;
      // Le fond est une couche à part : il s'efface sans toucher aux boutons. Le dernier, presque invisible, garde les clics.
      var fond = new Plaque { Ombre = 0, IsHitTestVisible = false }; var couches = new Grid { Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)), Children = { fond, toile, tout, filet } }; Eclaircir = () => { double v = 1 - Math.Max(0, Math.Min(100, Config.I.BarreClaire)) / 100; fond.Opacity = filet.Opacity = v; toile.Opacity = (milieu.Children.Count > 0 ? .22 : 1) * v; }; Eclaircir(); fond.SetResourceReference(Border.BackgroundProperty, "Panneau"); filet.SetResourceReference(Shape.FillProperty, "Bord");
      F.Content = couches; // Windows a promis un appui et seul le relâché est arrivé : on fait le clic quand même
      bool promis = false; F.PreviewMouseLeftButtonDown += (s, e) => { promis = false; Aspiration.Noter("barre : appui"); };
      F.PreviewMouseLeftButtonUp += (s, e) => { if (!promis) return; promis = false; var b = e.OriginalSource as DependencyObject; while (b != null && !(b is Button)) b = b is System.Windows.Media.Visual ? System.Windows.Media.VisualTreeHelper.GetParent(b) : LogicalTreeHelper.GetParent(b); Aspiration.Noter("barre : appui perdu, rattrapé"); (b as Button)?.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); };
      F.Show(); System.Windows.Interop.HwndSource.FromHwnd(UI.Poignee(F)).AddHook((IntPtr x, int m, IntPtr w, IntPtr l, ref bool fait) => { if (m == 0x21 && (int)((long)l >> 16 & 0xFFFF) == 0x201) promis = true; return IntPtr.Zero; });
      place = new Place(F, true, () => E); Placer();
      t.Tick += (s, e) => { Horloge(); Etats(); }; Horloge(); Etats(); t.Start();
      Fenetres.Change += Suivre; Suivre(); Liaison.Change += AutreReseau;
    }
    void AutreReseau() => F.Dispatcher.BeginInvoke(new Action(Etats));
    public readonly Action Ranger; readonly List<(Touche t, StackPanel d)> rangees = new List<(Touche, StackPanel)>();
    readonly Rectangle filet = new Rectangle { Height = 1, VerticalAlignment = VerticalAlignment.Bottom, IsHitTestVisible = false };       // posé sur le fond de la barre : en bordure, le fond d'écran passait au travers
    /// <summary>Une touche dont tous les boutons sont cachés (batterie, veille) disparaît aussi.</summary>
    void Tasser() { foreach (var (t, d) in rangees) t.Visibility = d.Children.Cast<UIElement>().Any(x => x.Visibility == Visibility.Visible && x != petites || x == petites && petites.Children.Count > 0) ? Visibility.Visible : Visibility.Collapsed; }
    readonly StackPanel petites = new StackPanel { Orientation = Orientation.Horizontal }; readonly Button bFleche, bHeure; readonly TextBlock combien = UI.Texte("", 10.5, "SurAccent"); readonly Border pastille = new Border { CornerRadius = new CornerRadius(8), MinWidth = 16, Height = 16, Padding = new Thickness(4, 0, 4, 0), Margin = new Thickness(7, 0, 0, 0) };
    void Petites() { petites.Children.Clear(); foreach (var i in Plateau.Ranger(Plateau.Liste).barre) { var b = Plateau.Bouton(i, 16); b.SetResourceReference(FrameworkElement.StyleProperty, "Nav"); b.Height = 21; b.Width = 27; b.Padding = new Thickness(0); petites.Children.Add(b); if (!Config.I.IconesVives && b.Content is Image im) { var pale = Plateau.Pale(i.Image); im.Source = pale; b.MouseEnter += (s, e) => im.Source = i.Image; b.MouseLeave += (s, e) => im.Source = pale; } } Tasser(); }
    void Neuves() { int n = Notifs.Neuves; pastille.Visibility = n > 0 ? Visibility.Visible : Visibility.Collapsed; combien.HorizontalAlignment = HorizontalAlignment.Center; combien.Text = n > 99 ? "99+" : n.ToString(); System.Windows.Automation.AutomationProperties.SetHelpText(bHeure, n == 0 ? "" : n == 1 ? "1 nouvelle" : n + " nouvelles"); }
    Button eveil; void Veille() { eveil.Visibility = Eveil.Actif ? Visibility.Visible : Visibility.Collapsed; Tasser(); }
    public void Placer() { place.Reserver(Hauteur); UI.Placer(F, E, 0, 0, E.Taille.Width, Hauteur); }
    public void Refaire() { place.Refaire(); Placer(); }
    public void Fermer() { t.Stop(); Plateau.Change -= Petites; Notifs.Change -= Neuves; Notifs.Vu -= Neuves; Liaison.Change -= AutreReseau; Fenetres.Change -= Suivre; Eveil.Change -= Veille; Memo.Change -= Horloge; place.Liberer(); F.Close(); }
    void Suivre() { nom.Text = Fenetres.NomActif + (Fenetres.Active != IntPtr.Zero && Fenetres.Ouvertes.Any(f => f.H == Fenetres.Active) && Fenetres.Devant(Fenetres.Active) ? "  ·  devant" : ""); F.Visibility = Fenetres.PleinSur(E.M) ? Visibility.Hidden : Visibility.Visible; }

    static readonly System.Globalization.CultureInfo Fr = new System.Globalization.CultureInfo("fr-FR");
    readonly TextBlock rdv = UI.Texte("", 12.5); Button bRdv;
    public void Horloge() {
      var n = DateTime.Now; bool ag = Fonctions.Active("Agenda"); bRdv.Visibility = ag ? Visibility.Visible : Visibility.Collapsed; if (ag) { var p = Memo.Prochain(n.AddMinutes(-5), 12); rdv.Text = p is (Moment, DateTime) v ? v.t.ToString("H:mm") + " " + v.m.Titre : ""; rdv.Visibility = p == null ? Visibility.Collapsed : Visibility.Visible; }
      var d = n.ToString("ddd d MMM", Fr);
      heure.Text = char.ToUpper(d[0]) + d.Substring(1) + "   " + n.ToString("t", Fr);
      heure.ToolTip = null; Tasser();
      t.Interval = TimeSpan.FromMilliseconds(Math.Max(200, Math.Min(20000, 60020 - n.Second * 1000 - n.Millisecond)));
    }
    void Etats() {
      if (Natif.GetSystemPowerStatus(out var e) && e.Drapeau != 128 && e.Drapeau != 255 && e.Pourcent <= 100) {
        Eveil.Surveiller(e.Secteur == 1, e.Pourcent);
        bPile.Visibility = Visibility.Visible; pile.Text = e.Pourcent + " %"; jauge.Width = 20 * e.Pourcent / 100.0;
        jauge.SetResourceReference(Shape.FillProperty, "Texte");
        if (e.Secteur == 1) jauge.Fill = new SolidColorBrush(Color.FromRgb(0x30, 0xC7, 0x54)); else if (e.Pourcent <= 20) jauge.Fill = new SolidColorBrush(Color.FromRgb(0xF0, 0x46, 0x3C));
      } else bPile.Visibility = Visibility.Collapsed;
      Tasser(); var r = Centre.TypeReseau();
      if (r != etatReseau) { etatReseau = r; reseau.Content = UI.Icone(r, 17); }
    }

    void Derouler(Button b, ContextMenu m) {
      // La recherche ouverte rend le clavier au logiciel de derrière quand elle se détruit, et le menu se refermait avec elle : on attend qu'elle soit vraiment partie
      Aspiration.Noter("menu de la barre : demandé, devant " + Natif.Classe(Natif.GetForegroundWindow())); var h = UI.Poignee(F); Natif.SetForegroundWindow(h); Programme.FermerRecherche(); int t = Environment.TickCount, clic = t; m.Opened += (s, e) => Aspiration.Noter($"menu de la barre : ouvert en {Environment.TickCount - clic} ms"); m.Closed += (s, e) => { if (Environment.TickCount - t < 400) Aspiration.Noter("menu de la barre : vite refermé, devant " + Natif.Classe(Natif.GetForegroundWindow())); };
      F.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input, new Action(() => {
        if (Natif.GetForegroundWindow() != h && !Natif.SetForegroundWindow(h)) Aspiration.Noter("menu de la barre : Windows refuse le clavier");        // sans le clavier, un clic ailleurs ne refermerait pas le menu
        t = Environment.TickCount; m.PlacementTarget = b; m.Placement = PlacementMode.Bottom; m.HorizontalOffset = -6; m.IsOpen = true;
        // Il doit encore être là un instant après, sauf si on y a déjà choisi quelque chose
        bool choisi = false; m.AddHandler(MenuItem.ClickEvent, new RoutedEventHandler((s, e) => choisi = true)); var q = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(160) }; q.Tick += (s, e) => { q.Stop(); if (m.IsOpen || choisi || System.Windows.Input.Mouse.LeftButton == System.Windows.Input.MouseButtonState.Pressed) return; Aspiration.Noter("menu de la barre : rouvert"); Natif.SetForegroundWindow(h); m.IsOpen = true; }; q.Start();
      }));
    }
    static ContextMenu MenuPc() {
      var m = new ContextMenu(); void A(string t, Action a, string k = null) => m.Items.Add(UI.Entree(t, a, k));
      A("À propos de ce PC", () => Programme.OuvrirParametres("Ce PC"));
      A("Paramètres", () => Programme.OuvrirParametres(), Config.I.BureauActif ? "Win+I" : null);
      m.Items.Add(new Separator());
      A("Toutes les applications", Programme.OuvrirLanceur);
      A("Vue de toutes les fenêtres", () => Natif.Touches(0x5B, 0x09), "Win+Tab");
      A("Forcer à quitter…", Taches.Ouvrir, "Ctrl+Maj+Échap");
      m.Items.Add(new Separator());
      m.Items.Add(new MenuItem { Header = "Empêcher la veille", IsChecked = Eveil.Actif }); ((MenuItem)m.Items[m.Items.Count - 1]).Click += (s, e) => Eveil.Mettre(!Eveil.Actif);
      A("Verrouiller", () => Natif.LockWorkStation(), "Win+L");
      A("Mettre en veille", () => Natif.SetSuspendState(false, false, false));
      A("Redémarrer…", () => Confirmer("Redémarrer le PC maintenant ?", "/r /t 0"));
      A("Éteindre…", () => Confirmer("Éteindre le PC maintenant ?", "/s /t 0"));
      m.Items.Add(new Separator());
      A("Revenir au bureau Windows", Programme.Desactiver);
      return m;
    }
    static ContextMenu MenuFenetre() {
      var h = Fenetres.Active; var f = Fenetres.Ouvertes.FirstOrDefault(x => x.H == h); bool ok = f != null; var m = new ContextMenu();
      m.Items.Add(UI.Entree("Réduire", () => Fenetres.Reduire(h), "Win+↓", ok));
      m.Items.Add(UI.Entree(ok && Natif.IsZoomed(h) ? "Taille normale" : "Agrandir", () => Fenetres.Agrandir(h), "Win+↑", ok));
      m.Items.Add(UI.Entree("Moitié gauche", () => Fenetres.Ranger(h, true), "Win+←", ok));
      m.Items.Add(UI.Entree("Moitié droite", () => Fenetres.Ranger(h, false), "Win+→", ok));
      var d = UI.Entree("Toujours devant", () => Fenetres.Epingler(h), Programme.ToucheDevant, ok); d.IsChecked = ok && Fenetres.Devant(h); m.Items.Add(d);
      m.Items.Add(UI.Entree("Fenêtre suivante de l'appli", () => { Fenetres.Activer(h); var l = Fenetres.Ouvertes.Where(x => x.Cle == f.Cle).OrderBy(x => x.H.ToInt64()).ToList(); Fenetres.Activer(l[(l.FindIndex(x => x.H == h) + 1) % l.Count].H); }, "Alt+²", ok && Fenetres.Ouvertes.Count(x => x.Cle == f.Cle) > 1));
      m.Items.Add(UI.Entree("Où s'ouvre cette appli…", () => Places.Editer(Places.Cle(f.Cle), f.Appli?.Nom ?? Applis.NomExe(f.Exe)), null, ok));
      m.Items.Add(new Separator());
      m.Items.Add(UI.Entree("Fermer la fenêtre", () => Fenetres.Fermer(h), "Alt+F4", ok));
      m.Items.Add(UI.Entree("Quitter " + Fenetres.NomActif, () => { foreach (var x in Fenetres.Ouvertes.Where(x => x.Cle == f.Cle)) Fenetres.Fermer(x.H); }, null, ok));
      return m;
    }
    public static void Confirmer(string q, string args) { if (Message.Show(q + "\nEnregistre d'abord ce que tu as ouvert.", "Limpide", MessageBoxButton.OKCancel, MessageBoxImage.Question, args.StartsWith("/s") ? MessageBoxResult.OK : MessageBoxResult.Cancel) == MessageBoxResult.OK) Couper(args); }       // Entrée deux fois suffit pour éteindre
    public static void Couper(string args) { Aspiration.Noter("arrêt demandé : " + args); if (!Aspiration.Essai) Systeme("shutdown.exe", args); }
    static void Systeme(string exe, string args) { try { Process.Start(new ProcessStartInfo(System.IO.Path.Combine(Environment.SystemDirectory, exe), args) { UseShellExecute = true, WindowStyle = exe == "shutdown.exe" ? ProcessWindowStyle.Hidden : ProcessWindowStyle.Normal }); } catch (Exception e) { Journal.Note(exe, e); } }
  }
}
