using System;
using System.Collections.Generic;
using System.Data.OleDb;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Limpide {
  class Trouve { public string Titre, Detail, IdIcone, Trace; public int Note; public Action Ouvrir; }

  /// <summary>La recherche : applis, fichiers, réglages, calculs, web.</summary>
  class Recherche {
    readonly Window F = UI.Calque(false); readonly TextBox champ = new TextBox { BorderThickness = new Thickness(0), Background = System.Windows.Media.Brushes.Transparent, FontSize = 21, VerticalContentAlignment = VerticalAlignment.Center, FocusVisualStyle = null, MaxLength = 200 };
    readonly TextBlock vide = UI.Texte("Rechercher une appli, un fichier, un réglage…", 21, "Gris"); readonly ListBox liste = new ListBox { FocusVisualStyle = null, BorderThickness = new Thickness(0), Background = System.Windows.Media.Brushes.Transparent, Margin = new Thickness(8, 0, 8, 8), Visibility = Visibility.Collapsed };
    readonly DispatcherTimer attente = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(160) }; int tour; List<Trouve> directs = new List<Trouve>();

    static readonly (string nom, string mots, string uri)[] Pages = {
      ("Wi-Fi", "wifi internet reseau connexion", "ms-settings:network-wifi"), ("Bluetooth et appareils", "bluetooth casque manette souris", "ms-settings:bluetooth"), ("Écran", "ecran resolution luminosite echelle moniteur", "ms-settings:display"),
      ("Son", "son volume micro haut-parleur audio", "ms-settings:sound"), ("Batterie et alimentation", "batterie energie veille", "ms-settings:powersleep"), ("Fond d'écran", "fond ecran image personnalisation", "ms-settings:personalization-background"),
      ("Applications installées", "desinstaller supprimer applications programmes", "ms-settings:appsfeatures"), ("Applications par défaut", "navigateur par defaut ouvrir avec", "ms-settings:defaultapps"), ("Stockage", "stockage disque espace place", "ms-settings:storagesense"),
      ("Windows Update", "mise a jour update", "ms-settings:windowsupdate"), ("Imprimantes et scanners", "imprimante scanner imprimer", "ms-settings:printers"), ("Date et heure", "date heure fuseau", "ms-settings:dateandtime"),
      ("Langue et clavier", "langue clavier region azerty", "ms-settings:regionlanguage"), ("Comptes et mot de passe", "compte mot de passe code pin", "ms-settings:signinoptions"), ("Confidentialité", "confidentialite vie privee camera localisation", "ms-settings:privacy"),
      ("Notifications", "notifications ne pas deranger", "ms-settings:notifications"), ("Sécurité Windows", "antivirus securite virus pare-feu defender", "windowsdefender:") };
    static readonly (string nom, string mots, string ic, Action a)[] Ordres = {
      ("Verrouiller le PC", "verrouiller bloquer", "ecran", () => Natif.LockWorkStation()), ("Mettre en veille", "veille dormir", "lune", () => Natif.SetSuspendState(false, false, false)),
      ("Éteindre le PC", "eteindre arreter", "eclair", () => Barre.Confirmer("Éteindre le PC maintenant ?", "/s /t 0")), ("Redémarrer le PC", "redemarrer relancer", "retour", () => Barre.Confirmer("Redémarrer le PC maintenant ?", "/r /t 0")),
      ("Mode sombre ou clair", "mode sombre clair theme nuit", "lune", () => Programme.Sombre(!Reglage.Sombre)), ("Nettoyer le disque", "nettoyer menage espace temporaires", "balai", () => Programme.OuvrirPrincipal("Nettoyage")),
      ("Applications au démarrage", "demarrage lancement lent", "eclair", () => Programme.OuvrirPrincipal("Démarrage")),
      ("Fichiers", "fichiers explorateur dossiers documents telechargements", "dossier", () => Programme.OuvrirFichiers(null, true)),
      ("Navigateur", "navigateur internet web chrome site page", "navigateur", () => Programme.OuvrirNavigateur(null, true)),
      ("Navigation privée", "prive incognito navigateur", "monde", () => Programme.OuvrirNavigateur(null, true, true)),
      ("Trouver et réparer les problèmes", "probleme panne reparer bug plante lent diagnostic sante", "sante", () => Programme.OuvrirPrincipal("Problèmes")),
      ("Alléger Windows", "alleger leger lent rapide memoire ram optimiser", "plume", () => Programme.OuvrirPrincipal("Alléger")),
      ("Paramètres de Windows", "parametres reglages panneau configuration windows", "reglages", () => Programme.OuvrirParametres()),
      ("Météo", "meteo temps pluie temperature previsions soleil", "eclaircie", Programme.OuvrirMeteo),
      ("Recopie : l'écran du téléphone", "airplay iphone ipad mac android telephone mobile recopie ecran miroir apple", "recopie", () => Programme.OuvrirPrincipal("Recopie")),
      ("Empêcher ou permettre la veille", "veille eveille cafe telechargement film", "tasse", () => Eveil.Mettre(!Eveil.Actif)),
      ("Mettre à jour les logiciels", "mise a jour mettre update upgrade logiciels winget", "maj", () => Programme.OuvrirPrincipal("Mises à jour")),
      ("Mettre à jour les pilotes", "pilote pilotes driver drivers carte graphique nvidia amd intel son wifi bluetooth composant materiel", "puce", () => Programme.OuvrirPrincipal("Pilotes")),
      ("Gestes et raccourcis", "gestes coins actifs apercu accents alt glisser espace", "main", () => Programme.OuvrirPrincipal("Gestes")),
      ("Réglages avancés", "avance administrateur admin optimisation reparer edge widgets telemetrie memoire", "bouclier", () => Programme.OuvrirPrincipal("Avancé")),
      ("Choisir la place des boutons", "disposition boutons emplacement barre dock centre deplacer", "centre", () => Programme.OuvrirPrincipal("Disposition")), ("Choisir où s'ouvrent les applis", "fenetres taille place ouvrir position ecran applis", "fenetres", () => Programme.OuvrirPrincipal("Fenêtres")),
      ("Changer de thème", "theme couleur style apparence toile trou noir cafe maille jean pluie automne planche redless jeu aurore abysses cerisier sakura dunes marbre nebuleuse papier fond ecran wallpaper touches eclairage lumiere", "palette", () => Programme.OuvrirPrincipal("Thèmes")) };

    readonly Action ferme; bool fini;
    public Recherche(Action ferme) {
      this.ferme = ferme;
      F.Title = "Recherche Limpide";
      champ.SetResourceReference(Control.ForegroundProperty, "Texte"); champ.SetResourceReference(TextBox.CaretBrushProperty, "Accent");
      System.Windows.Automation.AutomationProperties.SetName(champ, "Rechercher");
      vide.IsHitTestVisible = false; vide.TextWrapping = TextWrapping.NoWrap; vide.Margin = new Thickness(3, 0, 0, 0);
      var haut = new DockPanel { Height = 58, Margin = new Thickness(20, 0, 20, 0) }; var ic = UI.Icone("loupe", 22, "Gris", 2); ic.Margin = new Thickness(0, 0, 12, 0);
      var g = new Grid(); g.Children.Add(vide); g.Children.Add(champ); haut.Children.Add(ic); haut.Children.Add(g);
      liste.ItemContainerStyle = (Style)Application.Current.Resources["Liste"]; ScrollViewer.SetHorizontalScrollBarVisibility(liste, ScrollBarVisibility.Disabled); ScrollViewer.SetVerticalScrollBarVisibility(liste, ScrollBarVisibility.Hidden);
      var s = new StackPanel(); s.Children.Add(haut); s.Children.Add(liste);
      var fond = new Plaque { BorderThickness = new Thickness(1), Child = Toile.Derriere(s, Toile.Fondue(1, 0, .55, 1, .62, 12)), VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(22, 10, 22, 30) }.Porter();
      fond.Arrondir(13); fond.SetResourceReference(Border.BackgroundProperty, "Menu"); fond.SetResourceReference(Border.BorderBrushProperty, "Bord");
      F.Content = fond;
      champ.TextChanged += (o, e) => { vide.Visibility = champ.Text == "" ? Visibility.Visible : Visibility.Hidden; Chercher(); };
      attente.Tick += (o, e) => { attente.Stop(); Fichiers(); };
      F.PreviewKeyDown += Touche; UI.Ailleurs(F, Fermer);
      liste.PreviewMouseLeftButtonUp += (o, e) => { if (ItemsControl.ContainerFromElement(liste, (DependencyObject)e.OriginalSource) is ListBoxItem i) { i.IsSelected = true; Ouvrir(); } };
    }
    public void Fermer() { if (fini) return; fini = true; attente.Stop(); tour++; F.Hide(); ferme(); F.Dispatcher.BeginInvoke(new Action(F.Close)); }       // rien ne reste en mémoire ; différé car on peut venir de Deactivated
    public void Montrer() {
      champ.Text = ""; F.Show();
      var ou = Moniteurs.Ici(); var e = ou.Taille; UI.Placer(F, ou, (e.Width - 704) / 2, e.Height * .18, 704, 560);
      F.Activate(); champ.Focus();
    }
    void Touche(object s, KeyEventArgs e) {
      int n = liste.Items.Count;
      if (e.Key == Key.Escape) { if (champ.Text != "") champ.Text = ""; else Fermer(); }
      else if (e.Key == Key.Down && n > 0) liste.SelectedIndex = (liste.SelectedIndex + 1) % n;
      else if (e.Key == Key.Up && n > 0) liste.SelectedIndex = (liste.SelectedIndex + n - 1) % n;
      else if (e.Key == Key.Enter) Ouvrir();
      else return;
      e.Handled = true;
    }
    void Ouvrir() { if (!(liste.SelectedItem is ListBoxItem i)) return; var t = (Trouve)i.Tag; Fermer(); t.Ouvrir(); }

    void Chercher() {
      tour++; attente.Stop();
      var brut = champ.Text.Trim(); var q = Applis.Simplifier(brut); var l = new List<Trouve>();
      if (q != "") {
        if (Calcul.Essayer(brut, out var v)) { var r = Math.Round(v, 10).ToString("#,0.##########"); l.Add(new Trouve { Titre = r, Detail = "Entrée pour copier", Trace = "calcul", Note = 200, Ouvrir = () => { try { Clipboard.SetText(r); } catch { } } }); }
        l.AddRange(Masquees.Visibles.Select(a => (a, n: Applis.Note(a.Cle, q))).Where(x => x.n > 0).OrderByDescending(x => x.n).ThenBy(x => x.a.Nom.Length).Take(5).Select(x => new Trouve { Titre = x.a.Nom, Detail = "Application", IdIcone = x.a.Id, Note = x.n, Ouvrir = () => Applis.Lancer(x.a.Id) }));
        if (q.Length > 2 && Fonctions.Active("Magasin")) l.AddRange(Rayons.Connus(brut).Where(p => q.Length > 3 || p.Cle == q).Where(p => !Masquees.Visibles.Any(a => Conseils.Plat(a.Nom).StartsWith(p.Cle))).Take(2).Select(p => new Trouve { Titre = p.Nom, Detail = "À installer, gratuit", Trace = "magasin", Note = p.Cle == Conseils.Plat(brut) ? 88 : 58, Ouvrir = () => Fonctions.Ouvrir("Magasin", p.Nom) }));       // l'appli qu'on cherche n'est pas là : on la propose
        if (q.Length > 1) {
          int N(string nom, string mots) => Math.Max(Applis.Note(Applis.Simplifier(nom), q) - 8, Applis.Note(mots, q) > 40 ? 60 : 0);
          l.AddRange(Ordres.Concat(Fonctions.Toutes.Where(f => f.Creer != null).Select(f => (nom: f.Nom, mots: f.Mots, ic: f.Ic, a: (Action)(() => Fonctions.Ouvrir(f.Id))))).Where(o => N(o.nom, o.mots) > 0 && !Fonctions.Toutes.Any(f => f.Groupe == "Applis" && o.nom.StartsWith(f.Nom == "Navigateur" ? "Navigat" : f.Nom) && !Fonctions.Active(f.Id))).Take(2).Select(o => new Trouve { Titre = o.nom, Detail = "Action", Trace = o.ic, Note = N(o.nom, o.mots), Ouvrir = o.a }));
          l.AddRange(Pages.Where(p => N(p.nom, p.mots) > 0).Take(3).Select(p => new Trouve { Titre = p.nom, Detail = "Réglage", Trace = "reglages", Note = N(p.nom, p.mots), Ouvrir = () => Applis.Lancer(p.uri) }));
          if (q.Length > 2) { var la = new HashSet<string>(l.Select(x => x.Titre)); l.AddRange(Parametres.Trouver(brut).Where(x => la.Add(x.nom)).Take(4).Select(x => new Trouve { Titre = x.nom, Detail = "Réglage", Trace = "reglages", Note = N(x.nom, "") > 0 ? N(x.nom, "") : 50, Ouvrir = () => Programme.OuvrirParametres(x.page) })); }
          attente.Start();
        }
        l = l.OrderByDescending(x => x.Note).Take(7).ToList();
      }
      directs = l; Montrer(l, brut);
    }
    async void Fichiers() {
      int t = tour; var brut = champ.Text.Trim();
      var f = await Task.Run(() => Indexes(brut));
      if (t == tour && f.Count > 0) Montrer(directs.Take(Math.Max(4, 8 - f.Count)).Concat(f).ToList(), brut);
    }
    /// <summary>Interroge l'index de recherche de Windows, donc réponse immédiate sans parcourir le disque.</summary>
    public static List<Trouve> Indexes(string texte) {
      var l = new List<Trouve>();
      var mots = new string(texte.Select(c => char.IsLetterOrDigit(c) ? c : ' ').ToArray()).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Take(5).ToList();
      if (mots.Count == 0) return l;
      try {
        using (var c = new OleDbConnection("Provider=Search.CollatorDSO;Extended Properties='Application=Windows'")) {
          c.Open();
          var sql = "SELECT TOP 5 System.ItemPathDisplay FROM SystemIndex WHERE SCOPE='file:' AND " + string.Join(" AND ", mots.Select(m => $"CONTAINS(System.FileName, '\"{m}*\"')")) + " ORDER BY System.DateModified DESC";
          using (var k = new OleDbCommand(sql, c)) using (var r = k.ExecuteReader()) while (r.Read()) {
            var p = r[0] as string; if (string.IsNullOrEmpty(p) || p.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) continue;
            l.Add(new Trouve { Titre = Path.GetFileName(p), Detail = Path.GetDirectoryName(p), IdIcone = p, Ouvrir = () => Applis.Lancer(p) });
          }
        }
      } catch (Exception e) { Debug.WriteLine(e.Message); }     // index coupé par l'utilisateur : la recherche marche sans les fichiers
      return l;
    }

    void Montrer(List<Trouve> l, string brut) {
      liste.Items.Clear();
      foreach (var t in l) {
        FrameworkElement im;
        if (t.IdIcone != null && Deguise.Dessin(t.IdIcone) is string de) im = Config.I.Couleurs ? new Pastille(de, 28) : (FrameworkElement)new Grid { Width = 28, Children = { UI.Icone(de, 22, "Herite") } };
        else if (t.IdIcone != null) { var i = new Image { Width = 28, Height = 28 }; System.Windows.Media.RenderOptions.SetBitmapScalingMode(i, System.Windows.Media.BitmapScalingMode.HighQuality); Applis.Icone(t.IdIcone, s => i.Source = s); im = i; }
        else im = Config.I.Couleurs ? new Pastille(t.Trace, 28) : (FrameworkElement)new Grid { Width = 28, Children = { UI.Icone(t.Trace, 21, "Herite") } };
        Ajouter(t, im);
      }
      if (brut.Length > 1 && Fonctions.Active("Magasin") && !l.Any(t => t.Note >= 90)) Ajouter(new Trouve { Titre = "Chercher « " + brut + " » dans le Magasin", Detail = "Applis à installer", Ouvrir = () => Fonctions.Ouvrir("Magasin", brut) }, new Grid { Width = 28, Children = { UI.Icone("magasin", 21, "Herite") } });
      if (brut != "") Ajouter(new Trouve { Titre = "Chercher « " + brut + " » sur le web", Detail = "Google", Ouvrir = () => Applis.Lancer("https://www.google.com/search?q=" + Uri.EscapeDataString(brut)) }, new Grid { Width = 28, Children = { UI.Icone("web", 21, "Herite") } });
      liste.Visibility = liste.Items.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
      if (liste.Items.Count > 0) liste.SelectedIndex = 0;
    }
    void Ajouter(Trouve t, FrameworkElement im) {
      var d = new DockPanel(); im.Margin = new Thickness(0, 0, 12, 0); d.Children.Add(im);
      var x = UI.Texte(t.Detail, 12, "Herite"); x.Opacity = .6; x.MaxWidth = 260; x.TextTrimming = TextTrimming.CharacterEllipsis; x.TextWrapping = TextWrapping.NoWrap; x.Margin = new Thickness(14, 0, 0, 0); DockPanel.SetDock(x, Dock.Right); d.Children.Add(x);
      var n = UI.Texte(t.Titre, 14.5, "Herite"); n.TextTrimming = TextTrimming.CharacterEllipsis; n.TextWrapping = TextWrapping.NoWrap; d.Children.Add(n);
      var i = new ListBoxItem { Content = d, Tag = t, Focusable = false }; System.Windows.Automation.AutomationProperties.SetName(i, t.Titre); liste.Items.Add(i);
    }
  }

  /// <summary>Toutes les applications, en grille plein écran.</summary>
  class Lanceur {
    readonly Window F = UI.Calque(false, true);       // opaque : une fenêtre transparente de tout l'écran se redessine en entier à chaque cran de molette
 readonly WrapPanel grille = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center }; readonly TextBox champ = new TextBox { BorderThickness = new Thickness(0), Background = System.Windows.Media.Brushes.Transparent, FontSize = 15, VerticalContentAlignment = VerticalAlignment.Center, FocusVisualStyle = null };
    List<Appli> base_; Button premier; readonly ScrollViewer defile;
    readonly Action ferme; bool fini, parti, occupe, croix; readonly List<Button> croixes = new List<Button>(); readonly Button ok;
    public Lanceur(Action ferme) {
      this.ferme = ferme;
      F.Title = "Toutes les applications";
      var vide = UI.Texte("Rechercher", 15, "Gris"); vide.IsHitTestVisible = false; vide.Margin = new Thickness(3, 0, 0, 0);
      System.Windows.Automation.AutomationProperties.SetName(champ, "Rechercher une application");
      var g = new Grid(); g.Children.Add(vide); g.Children.Add(champ); var d = new DockPanel(); var ic = UI.Icone("loupe", 16, "Texte", 2); ic.Margin = new Thickness(0, 0, 8, 0); d.Children.Add(ic); d.Children.Add(g);
      var b = new Rainure { Width = 280, Height = 36, BorderThickness = new Thickness(1), Padding = new Thickness(12, 0, 12, 0), Child = d, Margin = new Thickness(0, 54, 0, 26), HorizontalAlignment = HorizontalAlignment.Center };
      b.Arrondir(9); b.SetResourceReference(Border.BorderBrushProperty, "Gris"); b.SetResourceReference(Border.BackgroundProperty, "Creux"); champ.SetResourceReference(Control.ForegroundProperty, "Texte"); champ.SetResourceReference(TextBox.CaretBrushProperty, "Texte");
      DockPanel.SetDock(b, Dock.Top);
      defile = Glisse.Poser(new ScrollViewer { Content = grille, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(70, 0, 70, 30), FocusVisualStyle = null, Focusable = false });
      var t = new DockPanel { Background = System.Windows.Media.Brushes.Transparent }; F.SetResourceReference(Control.BackgroundProperty, "Fond"); t.Children.Add(b); t.Children.Add(defile);
      ok = UI.Bouton("OK", () => Croix(false), "Principal"); ok.Visibility = Visibility.Collapsed; ok.Height = 34; ok.MinWidth = 80; ok.Margin = new Thickness(0, 54, 70, 0); ok.HorizontalAlignment = HorizontalAlignment.Right; ok.VerticalAlignment = VerticalAlignment.Top; System.Windows.Automation.AutomationProperties.SetName(ok, "Terminer");
      t.MouseLeftButtonUp += (s, e) => { if (b.IsMouseOver) return; if (croix) Croix(false); else Fermer(); };
      var tt = new Grid(); tt.Children.Add(t); tt.Children.Add(ok); var photo = new Image { Stretch = Stretch.UniformToFill }; RenderOptions.SetBitmapScalingMode(photo, BitmapScalingMode.Linear); var voile = new Border { Opacity = .62 }; voile.SetResourceReference(Border.BackgroundProperty, "Fond"); var derriere = new Grid { IsHitTestVisible = false, CacheMode = new BitmapCache() }; derriere.Children.Add(photo); derriere.Children.Add(voile); derriere.Children.Add(Toile.Fondue(1, 0, .4, 1.7, .55));
      var tous = new Grid(); tous.Children.Add(derriere); tous.Children.Add(tt); F.Content = tous; System.Threading.Tasks.Task.Run(() => Fonds.Flou()).ContinueWith(x => { if (!fini && x.Result != null) photo.Source = x.Result; else voile.Opacity = .25; }, System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());
      champ.TextChanged += (s, e) => { vide.Visibility = champ.Text == "" ? Visibility.Visible : Visibility.Hidden; Filtrer(); };
      F.PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape) { if (croix) Croix(false); else if (champ.Text != "") champ.Text = ""; else Fermer(); e.Handled = true; } else if (e.Key == Key.Enter && !croix && champ.IsKeyboardFocused && champ.Text != "" && premier != null) { premier.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); e.Handled = true; } };
      UI.Ailleurs(F, () => { if (!occupe) Fermer(); });
    }
    public void Fermer() { if (fini) return; fini = true; F.Hide(); ferme(); Applis.Recharger(); F.Dispatcher.BeginInvoke(new Action(F.Close)); }       // les applis du Store ne passent pas par le menu Démarrer : on relit pour la prochaine fois. Rien ne reste en mémoire ; différé car on peut venir de Deactivated
    public void Montrer() {
      if (base_ != Applis.Toutes) Remplir();
      champ.Text = ""; Filtrer(); defile.ScrollToTop();
      var ou = Moniteurs.Ici(); var e = ou.Taille; new System.Windows.Interop.WindowInteropHelper(F).EnsureHandle(); UI.Placer(F, ou, 0, 0, e.Width, e.Height); F.Show(); UI.Placer(F, ou, 0, 0, e.Width, e.Height);       // à sa taille avant de se montrer : un seul dessin au lieu de deux
      F.Activate(); champ.Focus();
    }
    /// <summary>Les premières tout de suite, le reste pendant que la grille apparaît : elle s'ouvre aussi vite avec cent applis.</summary>
    void Remplir() {
      base_ = Applis.Toutes; grille.Children.Clear(); croixes.Clear(); var tous = Masquees.Visibles.ToList(); int fait = 0;
      void Suite(int n) { if (fini) return; var l = tous.Skip(fait).Take(n).ToList(); fait += l.Count; Ajouter(l); if (champ.Text != "") Filtrer(); if (croix) { croix = false; Croix(true); } if (fait < tous.Count) F.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => Suite(8))); else Proposer(); }
      Suite(24);
    }
    /// <summary>À la suite de tes applis : quelques-unes à installer, choisies pour ce PC.</summary>
    async void Proposer() {
      if (!Fonctions.Active("Magasin")) return; List<Conseils.Conseil> l; try { l = (await Conseils.Lire()).Where(c => !Magasin.La(c.P)).Take(4).ToList(); } catch (Exception e) { Journal.Note("conseils", e); return; } if (fini) return;
      foreach (var co in l) { var p = co.P;
        var s2 = new StackPanel(); var v = Magasin.Vignette(p, 78); v.Opacity = .8; s2.Children.Add(v); s2.Children.Add(new TextBlock { Text = p.Nom, Opacity = .55, FontSize = 12.5, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 9, 0, 0) }); var o = new TextBlock { Text = "Obtenir", FontSize = 11.5, FontWeight = FontWeights.SemiBold, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 2, 0, 0) }; o.SetResourceReference(TextBlock.ForegroundProperty, "Accent"); s2.Children.Add(o);
        var b = UI.Bouton(s2, () => { if (croix || parti) return; Fermer(); Fonctions.Ouvrir("Magasin", p.Nom); }); b.Width = 128; b.Height = 142; b.Padding = new Thickness(8, 0, 8, 0); b.ToolTip = co.Pourquoi; b.Tag = new Appli { Id = "", Nom = p.Nom, Cle = Applis.Simplifier(p.Nom) }; System.Windows.Automation.AutomationProperties.SetName(b, "Obtenir " + p.Nom); b.CacheMode = Image_(); grille.Children.Add(b);
      }
      if (champ.Text != "") Filtrer();
    }
    void Ajouter(List<Appli> l) {
      foreach (var a in l) {
        FrameworkElement i; if (Deguise.Dessin(a.Id) is string de) i = Pastille.Appli(de); else { var im = new Image(); i = im; System.Windows.Media.RenderOptions.SetBitmapScalingMode(im, System.Windows.Media.BitmapScalingMode.HighQuality); Applis.Icone(a.Id, s => im.Source = s); }
        var s2 = new StackPanel(); int n = grille.Children.Count; var to = new Touche { Width = 78, Height = 78, Retrait = .02, Fil = i is Image ? .8 : .35, Child = i }; Touche.SetOrigine(to, new Point(Toile.Coeur.X - 390 + n % 10 * 78, n / 10 % 5 * 80)); s2.Children.Add(to); var nom = new TextBlock { Text = a.Nom, Opacity = .9, FontSize = 12.5, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, TextWrapping = TextWrapping.Wrap, MaxHeight = 34, Margin = new Thickness(0, 9, 0, 0) }; s2.Children.Add(nom);
        var b = UI.Bouton(s2, () => {            // le temps de voir la touche s'enfoncer
          if (croix || parti) return; parti = true; to.Enfoncee = true;
          var att = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(130) }; att.Tick += (x, y) => { att.Stop(); Fermer(); Applis.Lancer(a.Id); }; att.Start();
        });
        b.MouseEnter += (x, y) => UI.Eclairer(nom, true); b.MouseLeave += (x, y) => UI.Eclairer(nom, false, .9);
        to.SetBinding(Touche.SurvoleeProperty, new System.Windows.Data.Binding("IsMouseOver") { Source = b }); to.SetBinding(Touche.EnfonceeProperty, new System.Windows.Data.Binding("IsPressed") { Source = b }); b.Width = 128; b.Height = 142; b.Padding = new Thickness(8, 0, 8, 0); b.Tag = a; b.ToolTip = a.Nom; System.Windows.Automation.AutomationProperties.SetName(b, a.Nom);
        var m = new ContextMenu(); m.Items.Add(UI.Entree("Garder dans le Dock", () => { if (Config.I.Dock != null && !Config.I.Dock.Contains(a.Id)) { Config.I.Dock.Add(a.Id); Config.I.Ecrire(); Fenetres.Relire(); } })); m.Items.Add(UI.Entree("Masquer cette appli", () => { Masquees.Mettre(a.Id, true); b.Visibility = Visibility.Collapsed; b.Tag = new Appli { Id = a.Id, Nom = a.Nom, Cle = "" }; })); b.ContextMenu = m;
        if (Desinstaller.Possible(a)) {
          async void Partir() {
            if (occupe) return; occupe = true; bool fait = false; try { fait = await Desinstaller.Lancer(a, F, seul => { b.Opacity = .35; b.IsEnabled = false; if (!seul) Fermer(); }); } finally { occupe = false; }       // un désinstalleur à questions ne doit pas rester caché derrière nous
            if (fini) return; if (fait) { b.Tag = new Appli { Id = a.Id, Nom = a.Nom, Cle = "" }; b.Visibility = Visibility.Collapsed; } else { b.Opacity = 1; b.IsEnabled = true; } F.Activate(); Natif.SetForegroundWindow(UI.Poignee(F)); champ.Focus();
          }
          m.Items.Add(UI.Entree("Désinstaller…", Partir)); var boite = new Grid { Width = 78, Height = 78, HorizontalAlignment = HorizontalAlignment.Center }; s2.Children.Remove(to); boite.Children.Add(to); s2.Children.Insert(0, boite);
          var x1 = UI.Bouton(UI.Icone("croix", 12, "Herite", 2.2), Partir, "ToucheClaire"); x1.Width = x1.Height = 26; x1.Padding = new Thickness(0); x1.Margin = new Thickness(-9, -9, 0, 0); x1.HorizontalAlignment = HorizontalAlignment.Left; x1.VerticalAlignment = VerticalAlignment.Top; x1.Focusable = false; x1.Visibility = Visibility.Collapsed; x1.Tag = boite; System.Windows.Automation.AutomationProperties.SetName(x1, "Désinstaller " + a.Nom); boite.Children.Add(x1); croixes.Add(x1);
        }
        int depuis = 0; var tenu = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(600) }; tenu.Tick += (x, y) => { tenu.Stop(); if (b.IsPressed) { Croix(true); b.ReleaseMouseCapture(); } }; b.PreviewMouseLeftButtonDown += (x, y) => { depuis = y.Timestamp; if (!croix) tenu.Start(); };
        b.PreviewMouseLeftButtonUp += (x, y) => { tenu.Stop(); if (!croix && b.IsPressed && y.Timestamp - depuis >= 600) { y.Handled = true; Croix(true); b.ReleaseMouseCapture(); } };       // PC occupé : l'heure du clic compte, pas celle où on le lit
        b.CacheMode = Image_(); grille.Children.Add(b);
      }
    }
    /// <summary>Chaque appli devient une image toute prête : défiler ne fait que les déplacer.</summary>
    static CacheMode Image_() => new BitmapCache(Math.Max(1, Moniteurs.Ici().K)) { SnapsToDevicePixels = true };
    /// <summary>Comme sur Mac : on reste appuyé, les applis tremblent, et une croix apparaît sur celles qu'on peut enlever.</summary>
    void Croix(bool oui) {
      if (croix == oui) return; croix = oui; ok.Visibility = oui ? Visibility.Visible : Visibility.Collapsed; int n = 0;
      foreach (var x in croixes) { x.Visibility = ok.Visibility; var g = (Grid)x.Tag; if (!oui || Config.I.Leger || !SystemParameters.ClientAreaAnimation) { g.RenderTransform = null; continue; } var r = new System.Windows.Media.RotateTransform(); g.RenderTransformOrigin = new Point(.5, .5); g.RenderTransform = r; r.BeginAnimation(System.Windows.Media.RotateTransform.AngleProperty, new System.Windows.Media.Animation.DoubleAnimation(-1.3, 1.3, TimeSpan.FromMilliseconds(130 + n++ % 4 * 12)) { AutoReverse = true, RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever }); }
    }
    void Filtrer() {
      var q = Applis.Simplifier(champ.Text); premier = null; int mieux = 0;
      foreach (Button b in grille.Children) { int n = q == "" ? 1 : Applis.Note(((Appli)b.Tag).Cle, q); b.Visibility = n > 0 && ((Appli)b.Tag).Cle != "" ? Visibility.Visible : Visibility.Collapsed; if (n > mieux) { mieux = n; premier = b; } }
    }
  }
}
