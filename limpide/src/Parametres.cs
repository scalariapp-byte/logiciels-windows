using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Limpide {
  /// <summary>Tous les réglages de Windows au même endroit : l'essentiel se règle ici, le reste s'ouvre à la bonne page.</summary>
  sealed partial class Parametres : Window {
    public static Parametres Une; readonly ScrollViewer vue = Glisse.Poser(new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }); internal ScrollViewer Cadre => vue; readonly List<Button> onglets = new List<Button>(); readonly TextBox champ; string page; int tour; readonly DispatcherTimer attente = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
    /// <summary>Une entrée du menu. Plusieurs pages proches se rangent en onglets, pour que la liste reste courte.</summary>
    sealed class Groupe { public string Nom, Ic, Titre; public (string page, string dit)[] Pages; }
    static Groupe E(string titre, string nom, string ic, params (string, string)[] pages) => new Groupe { Titre = titre, Nom = nom, Ic = ic, Pages = pages.Length > 0 ? pages : new[] { (nom, nom) } };
    static readonly Groupe[] Groupes = {
      E("", "Accueil", "accueil"),
      E("Mon PC", "Réseau et Bluetooth", "wifi"), E("Mon PC", "Écran et son", "ecran"), E("Mon PC", "Souris et clavier", "clavier", ("Souris et clavier", "Souris et clavier"), ("Clavier magnétique", "Clavier magnétique")), E("Mon PC", "Applications", "magasin", ("Applications", "Désinstaller"), ("Démarrage", "Au démarrage")), E("Mon PC", "Veille et batterie", "lune"), E("Mon PC", "Imprimantes", "imprimante"), E("Mon PC", "Date et heure", "horloge"), E("Mon PC", "Confidentialité", "bouclier"), E("Mon PC", "Accessibilité", "acces"),
      E("Mon style", "Thèmes et couleurs", "palette", ("Thèmes", "Thèmes"), ("Apparence", "Windows")), E("Mon style", "Barre, Dock et fenêtres", "dock", ("Bureau", "Bureau"), ("Disposition", "Boutons"), ("Fenêtres", "Place des applis"), ("Masquer", "Masquer"), ("Gestes", "Gestes")), E("Mon style", "Fonctionnalités", "grille"), E("Mon style", "Recopie", "recopie"),
      E("En forme", "Entretien", "sante", ("Problèmes", "Problèmes"), ("Faire de la place", "Faire de la place"), ("Mises à jour", "Mises à jour"), ("Pilotes", "Pilotes")), E("En forme", "Accélérer", "eclair", ("Améliorer Windows", "L'essentiel"), ("Alléger", "Alléger"), ("Ce qui consomme", "Ce qui consomme"), ("Windows", "Un par un"), ("Avancé", "Avancé")), E("En forme", "Ce PC", "disque"), E("En forme", "Revenir en arrière", "retour"), E("En forme", "Réglages rares", "dossier") };
    /// <summary>D'anciens noms, et ceux qu'emploient la recherche et les autres fenêtres.</summary>
    static readonly Dictionary<string, string> Aussi = new Dictionary<string, string> { ["Essentiel"] = "Accueil", ["Nettoyage"] = "Faire de la place", ["Fenêtres et boutons"] = "Fenêtres", ["Tout le reste"] = "Réglages rares", ["Entretien"] = "Problèmes", ["Accélérer"] = "Améliorer Windows", ["Thèmes et couleurs"] = "Thèmes", ["Barre, Dock et fenêtres"] = "Bureau" };
    /// <summary>Paramètres.exe, sans Limpide : pas de bureau à régler.</summary>
    static bool Montre(string p) => Programme.Seul == null || !new[] { "Bureau", "Disposition", "Masquer", "Gestes", "Fonctionnalités", "Recopie" }.Contains(p);
    readonly List<Groupe> siens = Groupes.Where(g => g.Pages.Any(p => Montre(p.page))).ToList(); Principal pretees; Principal Pretees => pretees ?? (pretees = new Principal(this));
    static Groupe Chez(string p) => Groupes.FirstOrDefault(g => g.Pages.Any(x => x.page == p));

    public Parametres() {
      Une = this; Title = "Paramètres"; Width = 1020; Height = Math.Min(830, SystemParameters.WorkArea.Height - 24); MinWidth = 760; MinHeight = 520; WindowStartupLocation = WindowStartupLocation.CenterScreen; FontFamily = UI.Police; FontSize = 13; UseLayoutRounding = true; Icon = Programme.Logo; WindowStyle = WindowStyle.None; SetResourceReference(BackgroundProperty, "Fond"); SetResourceReference(ForegroundProperty, "Texte");
      WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 44, CornerRadius = new CornerRadius(0), GlassFrameThickness = new Thickness(0, 0, 0, 1), ResizeBorderThickness = new Thickness(6), UseAeroCaptionButtons = false }); UI.Coins(this);
      var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(246) }); g.ColumnDefinitions.Add(new ColumnDefinition()); UI.Borner(this); StateChanged += (s, e) => { g.Margin = new Thickness(WindowState == WindowState.Maximized ? 7 : 0); if (WindowState == WindowState.Minimized) Memoire.Alleger(); };
      var flanc = new Border(); flanc.SetResourceReference(Border.BackgroundProperty, "Flanc"); var f = new DockPanel(); flanc.Child = f; g.Children.Add(flanc); var feux = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(14, 15, 0, 0) }; foreach (var b in Principal.Feux(this)) feux.Children.Add(b); DockPanel.SetDock(feux, Dock.Top); f.Children.Add(feux);
      champ = new TextBox { BorderThickness = new Thickness(0), Background = Brushes.Transparent, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(4, 0, 6, 0) }; champ.SetResourceReference(ForegroundProperty, "Texte"); champ.SetResourceReference(System.Windows.Controls.Primitives.TextBoxBase.CaretBrushProperty, "Accent"); System.Windows.Automation.AutomationProperties.SetName(champ, "Chercher un réglage");
      var indice = UI.Texte("Chercher un réglage", 13, "Gris"); indice.IsHitTestVisible = false; indice.Margin = new Thickness(7, 0, 0, 0); var q = new Grid(); q.Children.Add(indice); q.Children.Add(champ); var ch = new DockPanel(); var loupe = UI.Icone("loupe", 14, "Gris", 2); loupe.Margin = new Thickness(9, 0, 0, 0); ch.Children.Add(loupe); ch.Children.Add(q); var creux = new Rainure { Height = 32, Child = ch, Margin = new Thickness(10, 14, 10, 8) }.Arrondir(7); creux.SetResourceReference(Border.BackgroundProperty, "Champ"); DockPanel.SetDock(creux, Dock.Top); f.Children.Add(creux);
      var menu = new StackPanel { Margin = new Thickness(10, 0, 10, 10) }; f.Children.Add(new ScrollViewer { Content = menu, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false });
      string titre = ""; foreach (var p in siens) { if (p.Titre != titre) { titre = p.Titre; var r = UI.Texte(titre, 11.5, "Gris", true); r.Margin = new Thickness(10, 11, 0, 4); menu.Children.Add(r); } var l = new StackPanel { Orientation = Orientation.Horizontal }; l.Children.Add(new Pastille(p.Ic, 22)); var t = UI.Texte(p.Nom, 13.5, "Herite"); t.Margin = new Thickness(10, 0, 0, 0); l.Children.Add(t); var b = UI.Bouton(l, () => { champ.Text = ""; Aller(p.Pages.First(x => Montre(x.page)).page); }, "Touche"); b.Height = 32; b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Padding = new Thickness(7, 0, 6, 0); b.Margin = new Thickness(0, 0, 0, 1); System.Windows.Automation.AutomationProperties.SetName(b, p.Nom); onglets.Add(b); menu.Children.Add(b); }
      var toile = Toile.Fondue(1, 0, .5, 1.25, .75); Grid.SetColumn(toile, 1); g.Children.Add(toile); Grid.SetColumn(vue, 1); g.Children.Add(vue); Content = g;
      champ.TextChanged += (s, e) => { indice.Visibility = champ.Text == "" ? Visibility.Visible : Visibility.Hidden; attente.Stop(); attente.Start(); }; attente.Tick += (s, e) => { attente.Stop(); if (champ.Text.Trim() == "") { if (cherche) Aller(page); } else Chercher(champ.Text); };
      PreviewKeyDown += (s, e) => { if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control) { champ.Focus(); champ.SelectAll(); e.Handled = true; } else if (e.Key == Key.Escape && champ.Text != "") { champ.Text = ""; e.Handled = true; } else if (e.Key == Key.W && Keyboard.Modifiers == ModifierKeys.Control) Close(); };
      Closed += (s, e) => { Une = null; pretees?.Close(); tour++; attente.Stop(); Programme.FichiersFermes(); Memoire.Alleger(); }; Aller("Accueil"); Places.Suivre(this, Disposition.DockId("Parametres"));
    }

    bool cherche;
    public void Aller(string nom) {
      if (Aussi.TryGetValue(nom ?? "", out var vrai)) nom = vrai; var g = Chez(nom); if (g == null || !Montre(nom)) { nom = "Accueil"; g = Groupes[0]; }
      page = nom; cherche = false; tour++; for (int i = 0; i < onglets.Count; i++) onglets[i].SetResourceReference(StyleProperty, siens[i] == g ? "ToucheClaire" : "Nav"); var s = Feuille(g.Nom, g.Ic);
      var freres = g.Pages.Where(x => Montre(x.page)).ToList(); if (freres.Count > 1) { var h = UI.Choix(freres.Select(x => (x.page, x.dit, x.page == nom, new Action(() => Aller(x.page))))); h.Margin = new Thickness(0, 0, 0, 20); s.Children.Add(h); }
      switch (nom) {
        case "Accueil": Essentiel(s); break; case "Écran et son": EcranSon(s); break; case "Réseau et Bluetooth": Reseau(s); break; case "Apparence": Apparence(s); break; case "Souris et clavier": Souris(s); break; case "Clavier magnétique": { int ce = tour; Keyz.Page(s, this, () => ce == tour); break; }
        case "Faire de la place": Inutile.Page(s, () => this); break; case "Veille et batterie": LaVeille(s); break; case "Applications": Applications(s); break; case "Confidentialité": Confidentialite(s); break; case "Ce PC": CePC(s); break; case "Réglages rares": Rares(s); break; case "Imprimantes": Imprimantes(s); break; case "Date et heure": DateHeure(s); break; case "Accessibilité": Accessibilite(s); break;
        case "Améliorer Windows": s.Children.Add(Optimiser.Carte(() => this, Rafraichir)); break; case "Ce qui consomme": Pretees.Remplir("Accueil", s); break; default: Pretees.Remplir(nom, s); break;
      }
    }
    public void Rafraichir() => Refaire(page);
    // ---- Simple d'abord, tout le reste à un clic ----
    [System.Runtime.Serialization.DataContract] class Vue { [System.Runtime.Serialization.DataMember] public bool Tout; }
    static Vue vueChoisie; static Vue LaVue => vueChoisie ?? (vueChoisie = Registre2.Lire<Vue>("parametres")); readonly HashSet<string> ouverts = new HashSet<string>(); bool deplier;
    /// <summary>Des options de plus, repliées. Leur contenu n'est construit que si on l'ouvre.</summary>
    void Plus(StackPanel s, string titre, Action<StackPanel> contenu) {
      var cle = page + "|" + titre; var dedans = new StackPanel { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 10, 0, 0) }; bool fait = false; var fl = UI.Icone("droite", 15, "Gris"); fl.RenderTransformOrigin = new Point(.5, .5); var d = new DockPanel(); fl.Margin = new Thickness(0, 0, 10, 0); d.Children.Add(fl); d.Children.Add(UI.Texte(titre, 13.5));
      Button b = null; void Mettre(bool oui) { if (oui && !fait) { fait = true; contenu(dedans); } dedans.Visibility = oui ? Visibility.Visible : Visibility.Collapsed; fl.RenderTransform = new RotateTransform(oui ? 90 : 0); if (oui) ouverts.Add(cle); else ouverts.Remove(cle); System.Windows.Automation.AutomationProperties.SetHelpText(b, oui ? "Ouvert" : "Fermé"); }
      b = UI.Bouton(d, () => Mettre(dedans.Visibility != Visibility.Visible), "Plat"); b.SetResourceReference(BackgroundProperty, "Champ"); b.Height = 42; b.Padding = new Thickness(13, 0, 13, 0); b.HorizontalContentAlignment = HorizontalAlignment.Left; b.HorizontalAlignment = HorizontalAlignment.Stretch; b.Margin = new Thickness(0, 16, 0, 0); System.Windows.Automation.AutomationProperties.SetName(b, titre); s.Children.Add(b); s.Children.Add(dedans); if (LaVue.Tout || deplier || ouverts.Contains(cle)) Mettre(true);
    }
    void Essentiel(StackPanel s) {
      if (Programme.Seul == null) s.Children.Add(Principal.Bienvenue());
      var l = new List<UIElement>(); if (Son.Niveau is double n && n >= 0) { l.Add(Q("Volume", null, 0, 100, n, v => Son.Niveau = v, "son")); l.Add(Appareil("Le son sort par", true)); } l.Add(I("Mode sombre", null, Reglage.Sombre, v => Reglage.Sombre = v, "lune")); l.Add(Delai("Éteindre l'écran après", true, SystemParameters.PowerLineStatus != PowerLineStatus.Offline, "Accueil")); var ondes = new StackPanel { Margin = new Thickness(0, 12, 0, 0) }; s.Children.Add(ondes); Radios(ondes); var g = new StackPanel { Margin = new Thickness(0, 12, 0, 0) }; G(g, l.ToArray()); var lum = new StackPanel(); g.Children.Insert(0, lum); Lum(lum); s.Children.Add(g);
      R(s, "Que veux-tu faire ?"); var w = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2, Margin = new Thickness(-5, -3, -5, 0) };
      void V(string ic, string t, string d, string ou) { var x = new DockPanel(); x.Children.Add(new Pastille(ic, 40) { Margin = new Thickness(0, 0, 13, 0) }); var m = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; m.Children.Add(UI.Texte(t, 14, "Texte", true)); var e = UI.Texte(d, 12, "Gris"); e.Margin = new Thickness(0, 2, 0, 0); m.Children.Add(e); x.Children.Add(m); var c = UI.Carte(x, 13); var b = UI.Bouton(c, () => Aller(ou)); b.Padding = new Thickness(0); b.Margin = new Thickness(5); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; System.Windows.Automation.AutomationProperties.SetName(b, t); w.Children.Add(b); }
      V("palette", "Changer les couleurs", "Thèmes et fonds d'écran", "Thèmes"); V("eclair", "Accélérer mon PC", "En un clic", "Améliorer Windows"); V("balai", "Faire de la place", "Nettoyer le disque", "Faire de la place"); V("magasin", "Désinstaller un programme", "Sans rien laisser traîner", "Applications"); V("sante", "Quelque chose ne va pas", "Trouver et réparer", "Problèmes"); V("bouclier", "Caméra, micro et position", "Qui a le droit de s'en servir", "Confidentialité"); s.Children.Add(w);
    }
    void Refaire(string nom) { if (Aussi.TryGetValue(nom, out var v)) nom = v; if (page == nom && champ.Text.Trim() == "") { var h = vue.VerticalOffset; Aller(nom); vue.UpdateLayout(); vue.ScrollToVerticalOffset(h); } }
    StackPanel Feuille(string titre, string ic = null) { var s = new StackPanel { Margin = new Thickness(36, 30, 36, 36), MaxWidth = 740 }; var t = UI.Texte(titre, 30, "Texte", true); t.FontFamily = UI.Titres; var h = new DockPanel { Margin = new Thickness(0, 0, 0, 18) }; if (ic != null) h.Children.Add(new Pastille(ic, 46) { Margin = new Thickness(0, 0, 15, 0) }); h.Children.Add(t); s.Children.Add(h); vue.Content = s; vue.ScrollToTop(); return s; }
    static void R(StackPanel s, string t) { var x = UI.Texte(t, 14, "Texte", true); x.Margin = new Thickness(2, 22, 0, 9); s.Children.Add(x); }
    static void G(StackPanel s, params UIElement[] l) { s.Children.Add(UI.Groupe(l.Where(x => x != null))); }
    static UIElement I(string t, string d, bool oui, Action<bool> a, string ic = null) => UI.Ligne(Im(ic), t, d, UI.Inter(oui, v => { try { a(v); } catch (Exception e) { Journal.Note(t, e); } }, t));
    static UIElement B(string t, string d, string b, Action a) { var k = UI.Bouton(b, a, "Second"); System.Windows.Automation.AutomationProperties.SetName(k, t); return UI.Ligne(null, t, d, k); }
    /// <summary>Un choix parmi plusieurs, dans un menu.</summary>
    static UIElement C(string t, string d, string actuel, Func<IEnumerable<(string nom, bool oui, Action a)>> l) { Button k = null; k = UI.Bouton(new TextBlock { Text = actuel, MaxWidth = 250, TextTrimming = TextTrimming.CharacterEllipsis }, () => { var m = new ContextMenu { MaxHeight = 460 }; foreach (var x in l()) { var e = UI.Entree(x.nom, x.a); e.IsChecked = x.oui; m.Items.Add(e); } m.PlacementTarget = k; m.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom; m.IsOpen = true; }, "Second"); System.Windows.Automation.AutomationProperties.SetName(k, t + " : " + actuel); return UI.Ligne(null, t, d, k); }
    static UIElement Im(string ic) => ic == null ? null : new Pastille(ic, 28);
    static UIElement Q(string t, string d, double min, double max, double v, Action<double> a, string ic = null) { var k = UI.Curseur(min, max, v, a, t); k.Width = 210; return UI.Ligne(Im(ic), t, d, k); }
    static void Lignes(StackPanel s, IEnumerable<Annuaire.Page> l) => G(s, l.Select(p => B(p.Nom, null, "Ouvrir", () => Annuaire.Ouvrir(p, true))).ToArray());

    // ---- Chercher partout ----
    static readonly (string nom, string mots, string page)[] Ici = {
      ("Mettre Windows à jour", "mise a jour update windows logiciels version recente", "Mises à jour"),
      ("Tout optimiser en un clic", "rapide lent leger ameliorer accelerer rame bloque", "Améliorer Windows"),
      ("Action d'une touche selon la profondeur", "clavier magnetique dks appui leger fond g-lab keyz titanium hall", "Clavier magnétique"), ("Profondeur de déclenchement des touches", "clavier magnetique actionnement sensibilite rapide", "Clavier magnétique"), ("Changer le rôle d'une touche", "clavier remapper touche remplacer macro", "Clavier magnétique"),
      ("Volume", "son fort", "Écran et son"), ("Haut-parleurs ou casque", "sortie son audio", "Écran et son"), ("Micro utilisé", "entree son", "Écran et son"), ("Luminosité", "ecran sombre", "Écran et son"), ("Définition et fréquence de l'écran", "resolution hz fluide moniteur", "Écran et son"),
      ("Allumer ou couper le Wi-Fi", "internet sans fil", "Réseau et Bluetooth"), ("Allumer ou couper le Bluetooth", "casque manette", "Réseau et Bluetooth"), ("Adresse IP", "reseau dns box", "Réseau et Bluetooth"), ("Mode sombre", "clair nuit couleur", "Apparence"), ("Fond d'écran", "image bureau", "Apparence"), ("Transparence et animations", "effets lent", "Apparence"), ("Thème et couleurs", "theme joli touches style fond", "Thèmes"),
      ("Vitesse de la souris", "curseur pointeur precision acceleration", "Souris et clavier"), ("Molette", "souris defilement lignes", "Souris et clavier"), ("Double-clic", "souris rapide", "Souris et clavier"), ("Souris pour gaucher", "bouton inverser", "Souris et clavier"), ("Répétition du clavier", "touche rapide", "Souris et clavier"), ("Éteindre l'écran", "veille minutes batterie", "Veille et batterie"), ("Mettre en veille", "dormir batterie minutes", "Veille et batterie"),
      ("Désinstaller un programme", "supprimer enlever application", "Applications"), ("Programmes au démarrage", "lancement lent lance tout seul", "Démarrage"), ("Faire de la place sur le disque", "nettoyer menage plein gros fichiers doubles vieux temporaires corbeille inutile", "Faire de la place"), ("Où s'ouvrent les applis", "fenetre taille place position ecran", "Fenêtres"), ("Caméra, micro et position", "webcam autoriser vie privee", "Confidentialité"), ("Nom et matériel du PC", "processeur memoire version disque", "Ce PC"),
      ("Taille du texte et des fenêtres", "echelle zoom grand petit agrandir lisible", "Écran et son"), ("Imprimante", "imprimer scanner papier file attente", "Imprimantes"), ("Fuseau horaire", "heure date pays decalage", "Date et heure"), ("Heure sur 24 heures", "horloge format", "Date et heure"), ("Taille du curseur", "souris pointeur gros visible", "Accessibilité"), ("Touches rémanentes", "maj cinq fois bip majuscule", "Accessibilité"), ("Animations de Windows", "effets mouvement", "Accessibilité"),
      ("Dock : taille, loupe et masquage", "barre bas disparait cacher icones", "Bureau"), ("Bureau Limpide", "activer desactiver barre taches", "Bureau"), ("Petites icônes près de l'horloge", "barre systeme notification", "Bureau"), ("Notifications", "avis ne pas deranger centre", "Bureau"), ("Place des boutons", "barre dock centre controle deplacer modifier", "Disposition"), ("Cacher une appli", "masquer invisible", "Masquer"), ("Coins de l'écran et gestes", "raccourcis accents apercu espace alt", "Gestes"), ("Empêcher la veille", "eveille film", "Gestes"), ("Activer ou couper une fonction", "fonctionnalite option", "Fonctionnalités"),
      ("Écran du téléphone sur le PC", "recopie airplay iphone android miroir", "Recopie"), ("Trouver et réparer un problème", "panne bug plante erreur marche bleu", "Problèmes"), ("Mettre à jour les logiciels", "mise update version", "Mises à jour"), ("Mettre à jour les pilotes", "driver carte graphique nvidia amd", "Pilotes"), ("Ce qui consomme la mémoire", "ram processeur gourmand lourd lent rame", "Ce qui consomme"), ("Alléger Windows", "services inutile telemetrie", "Alléger"), ("Remettre Windows comme avant", "annuler origine defaut retour", "Revenir en arrière") };
    internal static bool Existe(string p) => Chez(p) != null; internal static IEnumerable<string> Recherches => Ici.Select(x => x.page);
    /// <summary>Tous les réglages qui répondent à ces mots, pour la recherche du bureau aussi.</summary>
    internal static List<(string nom, string page)> Trouver(string t) { List<(string, string)> L(Func<string, string, string, bool> va) => Ici.Where(x => Montre(x.page) && va(t, x.nom, x.mots)).Select(x => (x.nom, x.page)).Concat(Reglage.Tous.Where(x => va(t, x.Titre, x.Detail)).Select(x => (x.Titre, "Windows"))).Concat(Avance.Tous.Where(x => va(t, x.Titre, x.Detail)).Select(x => (x.Titre, "Avancé"))).Distinct().OrderBy(x => va(t, x.Item1, "") ? 0 : 1).ToList(); var l = L(Annuaire.Va); return l.Count > 0 ? l : L(Annuaire.Presque); }
    void Chercher(string t) {
      tour++; cherche = true; var s = Feuille("Recherche", "loupe"); foreach (var b in onglets) b.SetResourceReference(StyleProperty, "Nav"); var l = Trouver(t); var w = Annuaire.Tout.Where(p => Annuaire.Ici(p) == null && Annuaire.Va(t, p.Nom, p.Mots)).ToList();
      if (l.Count > 0) G(s, l.Select(x => { var g = Chez(x.page); var k = UI.Bouton("Voir", () => { champ.Text = ""; attente.Stop(); deplier = true; try { Aller(x.page); } finally { deplier = false; } }, "Second"); System.Windows.Automation.AutomationProperties.SetName(k, x.nom); return (UIElement)UI.Ligne(Im(g.Ic), x.nom, g.Nom, k); }).ToArray()); if (w.Count > 0) { R(s, "Réglages rares, chez Windows"); Lignes(s, w); } if (l.Count + w.Count == 0) s.Children.Add(UI.Carte(UI.Texte("Rien trouvé. Essaie un mot plus simple, comme « son » ou « imprimante ».", 13.5, "Gris")));
    }
    /// <summary>Ce qui ne sert presque jamais et n'a pas d'équivalent ici. Ces pages-là s'ouvrent chez Windows.</summary>
    void Rares(StackPanel s) {
      var t = UI.Texte("Des réglages très rares, que Limpide ne sait pas encore faire. Ce sont les seuls qui ouvrent une fenêtre de Windows.", 13.5, "Gris"); t.Margin = new Thickness(0, -6, 0, 0); t.LineHeight = 20; s.Children.Add(t);
      foreach (var g in Annuaire.Tout.Where(p => Annuaire.Ici(p) == null).GroupBy(p => p.Groupe)) Plus(s, g.Key, x => Lignes(x, g)); Plus(s, "Les pages de Windows refaites ici", x => Lignes(x, Annuaire.Tout.Where(p => Annuaire.Ici(p) != null)));
      R(s, "Affichage"); G(s, I("Toujours tout déplier", "Montre toutes les options sur chaque page.", LaVue.Tout, v => { LaVue.Tout = v; Registre2.Ecrire("parametres", LaVue); ouverts.Clear(); }));
    }

    // ---- Écran et son ----
    void EcranSon(StackPanel s) {
      R(s, "Son"); var n = Son.Niveau; if (n < 0) s.Children.Add(UI.Carte(UI.Texte("Aucune carte son trouvée.", 13.5, "Gris"))); else G(s, Q("Volume", null, 0, 100, n, v => Son.Niveau = v), Appareil("Haut-parleurs ou casque", true), Appareil("Micro", false));
      R(s, "Écran"); var lu = new StackPanel(); s.Children.Add(lu); Lum(lu); Grossir(s);
      Plus(s, "Définition et fréquence", s2 => {foreach (var e in Ecrans.Lister()) { if (!(Ecrans.Actuel(e.ecran) is Ecrans.Mode a)) continue; var modes = Ecrans.Modes(e.ecran); var g = UI.Groupe(new[] { C(e.nom + (e.principal ? "" : " (second écran)"), "Nombre de points affichés", a.L + " × " + a.H, () => modes.GroupBy(m => (m.L, m.H)).Select(x => (x.Key.L + " × " + x.Key.H, x.Key.L == a.L && x.Key.H == a.H, (Action)(() => Essayer(e.ecran, a, x.OrderBy(m => Math.Abs(m.Hz - a.Hz)).First()))))), C("Fréquence", "Plus elle est haute, plus c'est fluide.", a.Hz + " Hz", () => modes.Where(m => m.L == a.L && m.H == a.H).Select(m => (m.Hz + " Hz", m.Hz == a.Hz, (Action)(() => Essayer(e.ecran, a, m))))) }); g.Margin = new Thickness(0, 0, 0, 10); s2.Children.Add(g); } });
     
    }
    void Lum(StackPanel lu) { int ce = tour; Task.Run(() => Lumiere.Lire()).ContinueWith(t => { if (ce == tour && t.Result >= 0) { int? veut = null; var d = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) }; d.Tick += (a, b) => { d.Stop(); if (veut is int x) Task.Run(() => Lumiere.Mettre(x)); }; G(lu, Q("Luminosité", null, 0, 100, t.Result, v => { veut = (int)v; d.Stop(); d.Start(); })); lu.Margin = new Thickness(0, 0, 0, 10); } }, TaskScheduler.FromCurrentSynchronizationContext()); }
    UIElement Appareil(string t, bool sortie) { var l = Appareils.Lister(sortie); if (l.Count == 0) return UI.Ligne(null, t, "Aucun appareil branché", null); return C(t, null, l.FirstOrDefault(x => x.choisi).nom ?? "Choisir", () => l.Select(x => (x.nom, x.choisi, (Action)(() => { if (!Appareils.Choisir(x.id)) Message.Show(this, "Windows a refusé cet appareil.", "Paramètres"); Refaire(page); })))); }
    /// <summary>Sans réponse en 15 secondes, l'écran revient comme avant : un mauvais choix peut le rendre noir.</summary>
    void Essayer(string ecran, Ecrans.Mode avant, Ecrans.Mode m) {
      if (m.L == avant.L && m.H == avant.H && m.Hz == avant.Hz) return; if (!Ecrans.Mettre(ecran, m, false)) { Message.Show(this, "Cet écran ne l'accepte pas.", "Paramètres"); return; } int reste = 15; bool garde = false; var d = UI.Texte("", 13, "Gris"); void Dire() => d.Text = "Sinon, retour comme avant dans " + reste + " secondes."; Dire();
      var w = new Window { Title = "Garder cet affichage ?", Owner = this, WindowStartupLocation = WindowStartupLocation.CenterScreen, WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, SizeToContent = SizeToContent.Height, Width = 380, Topmost = true, ShowInTaskbar = false, FontFamily = UI.Police }; w.SetResourceReference(BackgroundProperty, "Fond"); var p = new StackPanel { Margin = new Thickness(22) }; var h = UI.Texte(w.Title, 17, "Texte", true); h.Margin = new Thickness(0, 0, 0, 6); p.Children.Add(h); p.Children.Add(d);
      var bas = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 20, 0, 0) }; var non = UI.Bouton("Revenir", w.Close, "Second"); non.IsCancel = true; var oui = UI.Bouton("Garder", () => { garde = true; w.Close(); }, "Principal"); oui.Margin = new Thickness(8, 0, 0, 0); bas.Children.Add(non); bas.Children.Add(oui); p.Children.Add(bas); w.Content = p; var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }; t.Tick += (s, e) => { if (--reste <= 0) w.Close(); else Dire(); }; t.Start(); w.ShowDialog(); t.Stop(); Ecrans.Mettre(ecran, garde ? m : avant, true); Refaire("Écran et son");
    }

    // ---- Réseau et Bluetooth ----
    void Reseau(StackPanel s) {
      var r = Centre.TypeReseau(); var on = new StackPanel(); s.Children.Add(on); R(s, "Connexion"); G(s, UI.Ligne(null, "Internet", null, UI.Texte(r == "wifi" ? "Par Wi-Fi" : r == "cable" ? "Par câble" : "Pas connecté", 13, "Gris")), B("Choisir un Wi-Fi", null, "Ouvrir", () => Programme.OuvrirReseau(null))); var l = new List<UIElement>();
      try { var n = NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(x => x.OperationalStatus == OperationalStatus.Up && x.NetworkInterfaceType != NetworkInterfaceType.Loopback && x.GetIPProperties().GatewayAddresses.Count > 0); if (n != null) { var p = n.GetIPProperties(); string Ip(IEnumerable<System.Net.IPAddress> a) => string.Join(", ", a.Where(x => x.AddressFamily == AddressFamily.InterNetwork).Select(x => x.ToString()).Distinct()); void Lig(string t, string v) { if (v == "") return; var b = UI.Bouton(v, () => { try { Clipboard.SetText(v); } catch { } }, "Plat"); b.ToolTip = "Copier"; l.Add(UI.Ligne(null, t, null, b)); } Lig("Adresse de ce PC", Ip(p.UnicastAddresses.Select(x => x.Address))); Lig("Adresse de la box", Ip(p.GatewayAddresses.Select(x => x.Address))); Lig("Serveurs DNS", Ip(p.DnsAddresses)); } } catch (Exception e) { Journal.Note("réseau", e); }
      if (l.Count > 0) Plus(s, "Adresses", x => G(x, l.ToArray())); Radios(on);
    }
    async void Radios(StackPanel on) {
      int ce = tour; try { var o = await Ondes.Lister(); if (ce != tour || o.Count == 0) return; G(on, o.Select(x => { CheckBox c = null; c = UI.Inter(x.oui, async v => { c.IsEnabled = false; bool ok = false; try { ok = await Ondes.Mettre(x.genre, v); } catch (Exception e) { Journal.Note("ondes", e); } if (!ok) UI.Fixer(c, !v); c.IsEnabled = true; }, x.genre); return (UIElement)UI.Ligne(UI.Icone(x.genre == "Wi-Fi" ? "wifi" : "bluetooth", 20), x.genre, null, c); }).ToArray()); } catch (Exception e) { Journal.Note("ondes", e); }
    }

    // ---- Apparence ----
    void Apparence(StackPanel s) {
      const string P = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"; int V(string k, string n, int d) { using (var x = Registry.CurrentUser.OpenSubKey(k)) return x?.GetValue(n) is int i ? i : d; } void M(string k, string n, int v) { using (var x = Registry.CurrentUser.CreateSubKey(k)) x.SetValue(n, v, RegistryValueKind.DWord); }
      G(s, I("Mode sombre", "Windows, ses applis et les sites qui le suivent.", Reglage.Sombre, v => Reglage.Sombre = v), I("Transparence", "La couper allège un peu la carte graphique.", V(P, "EnableTransparency", 1) != 0, v => M(P, "EnableTransparency", v ? 1 : 0)), B("Fond d'écran", "Une image de ton PC.", "Choisir…", () => { var d = new OpenFileDialog { Title = "Choisir un fond d'écran", Filter = "Images|*.jpg;*.jpeg;*.png;*.bmp;*.webp;*.heic" }; if (d.ShowDialog(this) == true && !Gestuelle.Fond(d.FileName)) Message.Show(this, "Windows n'a pas pu utiliser cette image.", "Paramètres"); }), Reglage.Windows11 ? C("Icônes de la barre des tâches", null, V(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarAl", 1) == 1 ? "Au centre" : "À gauche", () => new[] { ("Au centre", 1), ("À gauche", 0) }.Select(x => (x.Item1, V(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarAl", 1) == x.Item2, (Action)(() => { M(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarAl", x.Item2); Refaire("Apparence"); })))) : null);
      
    }

    // ---- Souris et clavier ----
    void Souris(StackPanel s) {
      R(s, "Souris"); G(s, Q("Vitesse", null, 1, 20, Gestuelle.Vitesse, v => Gestuelle.Vitesse = (int)Math.Round(v)), Q("Molette", "Lignes à chaque cran", 1, 15, Math.Min(15, Gestuelle.Molette), v => Gestuelle.Molette = (int)Math.Round(v))); Plus(s, "Plus de réglages pour la souris", x => G(x, I("Accélération", "Le curseur va plus loin si tu bouges vite. Beaucoup de joueurs la coupent.", Gestuelle.Precision, v => Gestuelle.Precision = v), Q("Double-clic", "À droite, il faut cliquer plus vite.", 200, 900, 1100 - Gestuelle.DoubleClic, v => Gestuelle.DoubleClic = 1100 - (int)v), I("Pour gaucher", "Échange les deux boutons.", Gestuelle.Gaucher, v => Gestuelle.Gaucher = v)));
      Plus(s, "Clavier", x => G(x, Q("Départ de la répétition", "Le temps avant qu'une touche gardée enfoncée se répète. À droite, c'est plus court.", 0, 3, 3 - Gestuelle.Attente, v => Gestuelle.Attente = 3 - (int)Math.Round(v)), Q("Vitesse de répétition", null, 0, 31, Gestuelle.Repetition, v => Gestuelle.Repetition = (int)Math.Round(v))));
    }

    // ---- Veille ----
    void LaVeille(StackPanel s) {
      bool pile = (SystemParameters.PowerLineStatus == PowerLineStatus.Offline) || Portable(); UIElement L(string t, bool ecran, bool sect) => Delai(t, ecran, sect, "Veille et batterie");
      R(s, pile ? "Sur secteur" : "Quand je n'y touche pas"); G(s, L("Éteindre l'écran après", true, true), L("Mettre en veille après", false, true)); if (pile) { R(s, "Sur batterie"); G(s, L("Éteindre l'écran après ", true, false), L("Mettre en veille après ", false, false)); }
    }
    UIElement Delai(string t, bool ecran, bool sect, string ou) {
      string Dit(int m) => m < 0 ? "?" : m == 0 ? "Jamais" : m < 60 ? m + " minutes" : m % 60 == 0 ? m / 60 + (m == 60 ? " heure" : " heures") : m + " minutes";
      var a = Veille.Lire(ecran, sect); return C(t, null, Dit(a), () => new[] { 1, 2, 5, 10, 15, 20, 30, 45, 60, 120, 300, 0 }.Select(m => (m == 1 ? "1 minute" : Dit(m), m == a, (Action)(() => { if (!Veille.Mettre(ecran, sect, m)) Message.Show(this, "Windows a refusé ce réglage sur ce PC.", "Paramètres"); Refaire(ou); })))); }
    static bool Portable() { try { return Natif.GetSystemPowerStatus(out var p) && (p.Drapeau & 128) == 0; } catch { return false; } }

    // ---- Applications ----
    async void Applications(StackPanel s) {
      var q = new TextBox { BorderThickness = new Thickness(0), Background = Brushes.Transparent, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(8, 0, 8, 0) }; q.SetResourceReference(ForegroundProperty, "Texte"); q.SetResourceReference(System.Windows.Controls.Primitives.TextBoxBase.CaretBrushProperty, "Accent"); System.Windows.Automation.AutomationProperties.SetName(q, "Filtrer les programmes"); var fi = UI.Texte("Chercher un programme", 13, "Gris"); fi.IsHitTestVisible = false; fi.Margin = new Thickness(11, 0, 0, 0); var qg = new Grid(); qg.Children.Add(fi); qg.Children.Add(q); var r = new Rainure { Height = 34, Child = qg, Margin = new Thickness(0, 0, 0, 12) }.Arrondir(7); r.SetResourceReference(Border.BackgroundProperty, "Champ");
      var l = new StackPanel(); s.Children.Add(r); s.Children.Add(l); l.Children.Add(UI.Texte("Lecture des programmes…", 13, "Gris")); int ce = tour; var (tous, avec) = await Task.Run(() => { var t = Installe.Lister(); return (t, new HashSet<string>(t.Select(x => x.Image).Where(x => x.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && File.Exists(x)))); }); if (ce != tour) return;
      void Remplir() {
        l.Children.Clear(); var v = tous.Where(x => q.Text.Trim() == "" || Annuaire.Va(q.Text, x.Nom, x.Editeur)).ToList(); var n = UI.Texte(v.Count + (v.Count > 1 ? " programmes" : " programme") + ". Ceux du Microsoft Store s'enlèvent depuis la grille des applis, avec un clic droit.", 12.5, "Gris"); n.Margin = new Thickness(4, 0, 0, 10); l.Children.Add(n); if (v.Count == 0) return;
        G(l, v.Select(x => { var i = new Image { Width = 28, Height = 28 }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); if (avec.Contains(x.Image)) Applis.Icone(x.Image, src => i.Source = src); var b = UI.Bouton("Désinstaller", null, "Second"); b.Click += async (o, e) => { b.IsEnabled = false; b.Content = "…"; if (await Limpide.Desinstaller.Lancer(x, this)) { tous.Remove(x); Remplir(); } else { b.IsEnabled = true; b.Content = "Désinstaller"; } }; System.Windows.Automation.AutomationProperties.SetName(b, "Désinstaller " + x.Nom); return (UIElement)UI.Ligne(i, x.Nom, string.Join(" · ", new[] { x.Editeur, x.Version, x.Poids > 0 ? Nettoyage.Lisible(x.Poids) : "" }.Where(y => y != "")), b); }).ToArray());
      }
      q.TextChanged += (a, b) => { fi.Visibility = q.Text == "" ? Visibility.Visible : Visibility.Hidden; Remplir(); }; Remplir();
    }

    // ---- Confidentialité ----
    void Confidentialite(StackPanel s) {
      var n = UI.Texte("Ce que les applis peuvent utiliser. Le changement vaut pour les applis ouvertes ensuite.", 13.5, "Gris"); n.Margin = new Thickness(0, -6, 0, 16); s.Children.Add(n); G(s, new[] { ("webcam", "Caméra"), ("microphone", "Micro"), ("location", "Position"), ("contacts", "Contacts"), ("appointments", "Calendrier"), ("userNotificationListener", "Lire tes notifications") }.Select(x => I(x.Item2, null, Acces.Lire(x.Item1), v => Acces.Mettre(x.Item1, v))).ToArray());
      var t = Reglage.Tous.Where(x => x.Titre.Contains("pistage") || x.Titre.Contains("publicités")).ToList(); if (t.Count > 0) { R(s, "Microsoft"); var note = new StackPanel(); G(s, t.Select(x => (UIElement)UI.Ligne(null, x.Titre, x.Detail, Principal.Essayer(x, note))).ToArray()); }
    }

    // ---- Ce PC ----
    async void CePC(StackPanel s) {
      var l = new StackPanel(); s.Children.Add(l); int ce = tour; var v = await Task.Run(() => {
        var r = new List<(string, string)> { ("Nom", Environment.MachineName) }; string W(string cl, string ch) { try { using (var q = new System.Management.ManagementObjectSearcher("SELECT " + ch + " FROM " + cl)) return string.Join(", ", q.Get().Cast<System.Management.ManagementObject>().Select(o => (o[ch] ?? "").ToString().Trim()).Where(x => x != "").Distinct()); } catch { return ""; } } void A(string a, string b) { if (b != "") r.Add((a, b)); }
        A("Windows", W("Win32_OperatingSystem", "Caption").Replace("Microsoft ", "") + " (" + Environment.OSVersion.Version.Build + ")"); A("Modèle", (W("Win32_ComputerSystem", "Manufacturer") + " " + W("Win32_ComputerSystem", "Model")).Trim()); A("Processeur", W("Win32_Processor", "Name")); A("Carte graphique", W("Win32_VideoController", "Name")); if (ulong.TryParse(W("Win32_ComputerSystem", "TotalPhysicalMemory"), out var m)) A("Mémoire", Math.Round(m / 1073741824.0) + " Go"); foreach (var d in DriveInfo.GetDrives()) try { if (d.DriveType == DriveType.Fixed && d.IsReady) A("Disque " + d.Name.TrimEnd('\\'), Nettoyage.Lisible(d.AvailableFreeSpace) + " libres sur " + Nettoyage.Lisible(d.TotalSize)); } catch { } return r; }); if (ce != tour) return; G(l, v.Select(x => { var t = UI.Texte(x.Item2, 13, "Gris"); t.MaxWidth = 400; t.TextAlignment = TextAlignment.Right; return (UIElement)UI.Ligne(null, x.Item1, null, t); }).ToArray());
      var c = UI.Bouton("Copier ces informations", () => { try { Clipboard.SetText(string.Join("\r\n", v.Select(x => x.Item1 + " : " + x.Item2))); } catch { } }, "Second"); c.HorizontalAlignment = HorizontalAlignment.Left; c.Margin = new Thickness(0, 12, 0, 0); l.Children.Add(c);
    }
  }
}
