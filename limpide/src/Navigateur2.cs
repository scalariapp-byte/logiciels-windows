using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Limpide {
  sealed class Ensemble { public string Nom; public int Teinte; public bool Replie; public Button Touche; }

  // La suite du navigateur : groupes d'onglets, vue en grille, profils, mots de passe et NordPass.
  sealed partial class Navigateur {
    static Brush Peindre(int t) { var b = new SolidColorBrush(Profils.Teinte(t)); b.Freeze(); return b; }
    static readonly Brush encre = Encre(); static Brush Encre() { var b = new SolidColorBrush(Color.FromRgb(0x1B, 0x1D, 0x21)); b.Freeze(); return b; }

    // ---- Groupes ----
    IEnumerable<Ensemble> Groupes => onglets.Select(o => o.Groupe).Where(g => g != null).Distinct();
    /// <summary>Remet les onglets dans la rangée, chaque groupe d'un seul tenant derrière son étiquette.</summary>
    void Ranger() {
      var l = new List<Onglet>(); foreach (var o in onglets) if (!l.Contains(o)) { if (o.Groupe == null) l.Add(o); else l.AddRange(onglets.Where(x => x.Groupe == o.Groupe)); } onglets.Clear(); onglets.AddRange(l); rangee.Children.Clear(); Ensemble avant = null;
      foreach (var o in onglets) { if (o.Groupe != null && o.Groupe != avant) rangee.Children.Add(Etiquette(o.Groupe)); avant = o.Groupe; o.Ruban.Visibility = o.Groupe == null ? Visibility.Collapsed : Visibility.Visible; if (o.Groupe != null) o.Ruban.Background = Peindre(o.Groupe.Teinte); if (o.Groupe?.Replie != true) rangee.Children.Add(o.Touche); } Largeurs();
    }
    Button Etiquette(Ensemble g) {
      if (g.Touche == null) { g.Touche = UI.Bouton(null, () => Replier(g), "Plat"); g.Touche.Height = 24; g.Touche.Margin = new Thickness(0, 0, 4, 4); g.Touche.Padding = new Thickness(0); g.Touche.Focusable = false; WindowChrome.SetIsHitTestVisibleInChrome(g.Touche, true); g.Touche.MouseRightButtonUp += (s, e) => { MenuGroupe(g); e.Handled = true; }; }
      int n = onglets.Count(x => x.Groupe == g); var t = new TextBlock { Text = (string.IsNullOrEmpty(g.Nom) ? "Groupe" : g.Nom) + (g.Replie ? "  " + n : ""), FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = encre, MaxWidth = 130, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
      g.Touche.Content = new Border { Background = Peindre(g.Teinte), CornerRadius = new CornerRadius(7), Padding = new Thickness(9, 0, 9, 0), Height = 22, Child = t }; g.Touche.ToolTip = g.Replie ? "Déplier (" + n + " onglet" + (n > 1 ? "s" : "") + ")" : "Replier"; System.Windows.Automation.AutomationProperties.SetName(g.Touche, "Groupe " + g.Nom); return g.Touche;
    }
    void Replier(Ensemble g) { g.Replie = !g.Replie; if (g.Replie && ici?.Groupe == g) { var a = onglets.FirstOrDefault(x => x.Groupe?.Replie != true); if (a == null) Nouveau(null); else Choisir(a); } Ranger(); }
    void Grouper(Onglet o, Ensemble g) { o.Groupe = g; if (g != null) { onglets.Remove(o); int i = onglets.FindLastIndex(x => x.Groupe == g); onglets.Insert(i < 0 ? onglets.Count : i + 1, o); } Ranger(); }
    void NouveauGroupe(Onglet o) { var r = Fiche("Nouveau groupe", null, "Créer", new[] { ("Nom", "", false) }, Groupes.Count()); if (r == null) return; var g = new Ensemble { Nom = r.Value.v[0], Teinte = r.Value.t }; o.Groupe = g; Ranger(); }
    void MenuGroupe(Ensemble g) {
      var m = new ContextMenu(); m.Items.Add(UI.Entree(g.Replie ? "Déplier" : "Replier", () => Replier(g))); m.Items.Add(UI.Entree("Nouvel onglet dans le groupe", () => { g.Replie = false; var o = Nouveau(null, false); Grouper(o, g); Choisir(o); })); m.Items.Add(UI.Entree("Nom et couleur…", () => { var r = Fiche("Groupe", null, "Garder", new[] { ("Nom", g.Nom, false) }, g.Teinte); if (r == null) return; g.Nom = r.Value.v[0]; g.Teinte = r.Value.t; Ranger(); if (enGrille) Grille(); })); m.Items.Add(new Separator());
      m.Items.Add(UI.Entree("Dissoudre le groupe", () => { foreach (var o in onglets.Where(x => x.Groupe == g)) o.Groupe = null; Ranger(); if (enGrille) Grille(); })); m.Items.Add(UI.Entree("Fermer le groupe", () => FermerLot(onglets.Where(x => x.Groupe == g).ToList()))); m.Placement = PlacementMode.MousePoint; m.IsOpen = true;
    }

    // ---- Fermer et rouvrir plusieurs onglets d'un coup ----
    static Lieu Trace(Onglet o) => new Lieu { Url = o.Url, Titre = o.Titre, Groupe = o.Groupe == null ? null : o.Groupe.Nom ?? "", Teinte = o.Groupe?.Teinte ?? 0 };
    void FermerLot(List<Onglet> l) {
      if (l.Count == 0) return; var g = enGrille; var t = l.Where(o => o.Adresse.StartsWith("http")).Select(Trace).ToList(); if (t.Count > 0 && !prive) fermes.Push(t); foreach (var o in l) { onglets.Remove(o); Jeter(o); } if (l.Contains(ici)) ici = null;
      if (onglets.Count == 0) { Nouveau(null); return; } Ranger(); if (ici == null) Choisir(onglets.FirstOrDefault(o => o.Groupe?.Replie != true) ?? onglets[0]); if (g) Grille(); Memoire.Alleger();
    }
    void ToutFermer() => FermerLot(onglets.ToList());
    /// <summary>Rouvre des onglets avec leurs groupes. Chaque page ne se charge que lorsqu'on y va.</summary>
    List<Onglet> Remettre(List<Lieu> l) { var r = new List<Onglet>(); var g = new Dictionary<string, Ensemble>(); foreach (var x in l) { var o = Nouveau(x.Url, false); o.Nom.Text = o.Titre = x.Titre ?? o.Titre; if (x.Groupe != null) { var k = x.Groupe + "\n" + x.Teinte; if (!g.TryGetValue(k, out var e)) g[k] = e = Groupes.FirstOrDefault(y => y.Nom == x.Groupe && y.Teinte == x.Teinte) ?? new Ensemble { Nom = x.Groupe, Teinte = x.Teinte }; o.Groupe = e; } r.Add(o); } Ranger(); return r; }

    // ---- Tous les onglets, en grille ----
    bool enGrille;
    async void OuvrirGrille() { if (enGrille) { Choisir(ici); return; } await Photographier(ici); Grille(); }
    /// <summary>Une petite image de la page, gardée en mémoire seulement.</summary>
    async Task Photographier(Onglet o) { try { var c = o?.Vue?.CoreWebView2; if (c == null || o != ici || o.Dort || enGrille || o.Vue.Visibility != Visibility.Visible || WindowState == WindowState.Minimized) return; using (var m = new MemoryStream()) { await c.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Jpeg, m); if (m.Length == 0) return; m.Position = 0; var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelWidth = 220; b.StreamSource = m; b.EndInit(); b.Freeze(); o.Photo = b; } } catch { } }       // page partie entre-temps
    void Grille() {
      enGrille = true; idees.IsOpen = false; if (ici != null) Poser(ici, false); for (int i = page.Children.Count - 1; i >= 0; i--) if (!(page.Children[i] is WebView2)) page.Children.RemoveAt(i); Barrer();
      var s = new StackPanel { Margin = new Thickness(26, 18, 26, 30) }; var tete = new DockPanel { Margin = new Thickness(0, 0, 0, 6) }; var tf = UI.Bouton("Fermer tous les onglets", ToutFermer, "Second"); tf.Margin = new Thickness(10, 0, 0, 0); DockPanel.SetDock(tf, Dock.Right); tete.Children.Add(tf); var nv = UI.Bouton("Nouvel onglet", () => Nouveau(null), "Second"); nv.Margin = new Thickness(10, 0, 0, 0); DockPanel.SetDock(nv, Dock.Right); tete.Children.Add(nv); var l = new StackPanel(); TextBox q = null; var saisie = Saisie("Rechercher dans tes onglets", () => Remplir(), out q); tete.Children.Add(saisie); s.Children.Add(tete); s.Children.Add(l);
      void Remplir() {
        l.Children.Clear(); var m = Applis.Simplifier(q.Text).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); var t = onglets.Where(o => { var k = Applis.Simplifier(o.Titre ?? "") + " " + Toiles.Court(o.Adresse).ToLowerInvariant() + " " + Applis.Simplifier(o.Groupe?.Nom ?? ""); return m.All(k.Contains); }).ToList();
        foreach (var g in t.Select(o => o.Groupe).Distinct().OrderBy(x => x == null ? 1 : 0).ToList()) {
          if (g != null) { var h = new DockPanel { Margin = new Thickness(0, 14, 0, 6) }; var f = UI.Bouton("Fermer le groupe", () => FermerLot(onglets.Where(o => o.Groupe == g).ToList()), "Plat"); DockPanel.SetDock(f, Dock.Right); h.Children.Add(f); h.Children.Add(new System.Windows.Shapes.Ellipse { Width = 12, Height = 12, Fill = Peindre(g.Teinte), Margin = new Thickness(4, 0, 9, 0), VerticalAlignment = VerticalAlignment.Center }); h.Children.Add(UI.Texte(string.IsNullOrEmpty(g.Nom) ? "Groupe" : g.Nom, 14, "Texte", true)); h.MouseRightButtonUp += (a, e) => MenuGroupe(g); l.Children.Add(h); } else if (Groupes.Any()) { var h = UI.Texte("Autres onglets", 14, "Texte", true); h.Margin = new Thickness(4, 16, 0, 8); l.Children.Add(h); }
          var w = new WrapPanel(); foreach (var o in t.Where(x => x.Groupe == g)) w.Children.Add(Vignette(o)); l.Children.Add(w);
        }
        if (t.Count == 0) { var v = UI.Texte("Aucun onglet de ce nom", 13, "Gris"); v.HorizontalAlignment = HorizontalAlignment.Center; v.Margin = new Thickness(0, 40, 0, 0); l.Children.Add(v); }
      }
      q.PreviewKeyDown += (a, e) => { if (e.Key == Key.Escape) { Choisir(ici); e.Handled = true; } }; Remplir(); page.Children.Add(new ScrollViewer { Content = s, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }); Etat(); Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => q.Focus()));
    }
    Button Vignette(Onglet o) {
      var p = new DockPanel(); var h = new DockPanel { Height = 30 }; DockPanel.SetDock(h, Dock.Top); var x = new Border { Width = 24, Height = 24, Background = Brushes.Transparent, Child = UI.Icone("croix", 12, "Herite", 2), ToolTip = "Fermer" }; System.Windows.Automation.AutomationProperties.SetName(x, "Fermer " + o.Titre); x.PreviewMouseLeftButtonDown += (s, e) => { e.Handled = true; FermerLot(new List<Onglet> { o }); }; DockPanel.SetDock(x, Dock.Right); h.Children.Add(x);
      if (o.Dessin.Source != null) h.Children.Add(new Image { Source = o.Dessin.Source, Width = 16, Height = 16, Margin = new Thickness(2, 0, 8, 0) }); var t = UI.Texte(o.Titre, 12.5, "Herite"); t.TextWrapping = TextWrapping.NoWrap; t.TextTrimming = TextTrimming.CharacterEllipsis; h.Children.Add(t); p.Children.Add(h);
      var c = new Border { CornerRadius = new CornerRadius(6), Margin = new Thickness(0, 2, 0, 0), Height = 116 }; if (o.Photo != null) c.Background = new ImageBrush(o.Photo) { Stretch = Stretch.UniformToFill, AlignmentY = AlignmentY.Top }; else { c.SetResourceReference(Border.BackgroundProperty, "Champ"); var i = UI.Icone(o.Page == PReglages ? "reglages" : o.Page == PCles ? "cle" : o.Page == PFavoris ? "etoile" : o.Url == null && o.Page == null ? "plus" : "monde", 30, "Gris"); c.Child = i; } p.Children.Add(c);
      var f = UI.Carte(p, 8); f.Width = 196; f.Padding = new Thickness(8, 3, 8, 8); if (o == ici) { f.BorderThickness = new Thickness(2); f.SetResourceReference(Border.BorderBrushProperty, "Accent"); } var b = UI.Bouton(f, () => Choisir(o), "Plat"); b.Margin = new Thickness(0, 0, 6, 6); b.Padding = new Thickness(3); b.ToolTip = o.Url == null ? null : Toiles.Court(o.Url); b.MouseRightButtonUp += (s, e) => MenuOnglet(o); System.Windows.Automation.AutomationProperties.SetName(b, o.Titre ?? ""); return b;
    }
    static Border Saisie(string indice, Action change, out TextBox q) {
      var z = q = new TextBox { BorderThickness = new Thickness(0), Background = Brushes.Transparent, FontSize = 13.5, VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(6, 0, 6, 0) }; z.SetResourceReference(ForegroundProperty, "Texte"); z.SetResourceReference(TextBoxBase.CaretBrushProperty, "Accent"); System.Windows.Automation.AutomationProperties.SetName(z, indice);
      var i = UI.Texte(indice, 13.5, "Gris"); i.IsHitTestVisible = false; i.Margin = new Thickness(9, 0, 0, 0); var g = new Grid(); g.Children.Add(i); g.Children.Add(z); z.TextChanged += (a, e) => { i.Visibility = z.Text == "" ? Visibility.Visible : Visibility.Hidden; change(); }; var r = new Rainure { Height = 34, Child = g }.Arrondir(7); r.SetResourceReference(Border.BackgroundProperty, "Champ"); return r;
    }

    // ---- Petite fenêtre de questions ----
    (string[] v, int t)? Fiche(string titre, string detail, string ok, (string nom, string debut, bool secret)[] champs, int? teinte = null) {
      var w = new Window { Title = titre, Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner, WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, SizeToContent = SizeToContent.Height, Width = 400, ShowInTaskbar = false, FontFamily = UI.Police, UseLayoutRounding = true }; w.SetResourceReference(BackgroundProperty, "Fond"); w.SetResourceReference(ForegroundProperty, "Texte"); w.SourceInitialized += (s, e) => { int v = 2; try { Natif.DwmSetWindowAttribute(UI.Poignee(w), 33, ref v, 4); } catch { } };
      var p = new StackPanel { Margin = new Thickness(22) }; var h = UI.Texte(titre, 17, "Texte", true); h.Margin = new Thickness(0, 0, 0, 6); p.Children.Add(h); if (detail != null) p.Children.Add(UI.Texte(detail, 12.5, "Gris")); var l = new List<TextBox>(); int t = teinte ?? 0;
      foreach (var c in champs) { var n = UI.Texte(c.nom, 12.5, "Gris"); n.Margin = new Thickness(0, 12, 0, 4); p.Children.Add(n); var r = Saisie(c.nom, () => { }, out var q); ((TextBlock)((Grid)r.Child).Children[0]).Text = ""; q.Text = c.debut ?? ""; l.Add(q); var d = new DockPanel(); if (c.secret) { var i = UI.Bouton("Inventer", () => q.Text = Coffre.Inventer(), "Second"); i.Margin = new Thickness(8, 0, 0, 0); DockPanel.SetDock(i, Dock.Right); d.Children.Add(i); } d.Children.Add(r); p.Children.Add(d); }
      if (teinte != null) { var g = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 16, 0, 0) }; var e = new List<System.Windows.Shapes.Ellipse>(); void Marquer() { for (int k = 0; k < e.Count; k++) { e[k].StrokeThickness = k == t ? 3 : 0; } } for (int i = 0; i < Profils.Teintes.Length; i++) { int k = i; var x = new System.Windows.Shapes.Ellipse { Width = 26, Height = 26, Fill = Peindre(i) }; x.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "Texte"); e.Add(x); var b = UI.Bouton(x, () => { t = k; Marquer(); }, "Plat"); b.Padding = new Thickness(4); System.Windows.Automation.AutomationProperties.SetName(b, "Couleur " + (i + 1)); g.Children.Add(b); } t = ((t % e.Count) + e.Count) % e.Count; Marquer(); p.Children.Add(g); }
      var bas = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 20, 0, 0) }; var non = UI.Bouton("Annuler", () => w.DialogResult = false, "Second"); non.IsCancel = true; var oui = UI.Bouton(ok, () => w.DialogResult = true, "Principal"); oui.IsDefault = true; oui.Margin = new Thickness(8, 0, 0, 0); bas.Children.Add(non); bas.Children.Add(oui); p.Children.Add(bas);
      var bord = new Border { BorderThickness = new Thickness(1), Child = p }; bord.SetResourceReference(Border.BorderBrushProperty, "Bord"); w.Content = bord; w.MouseLeftButtonDown += (s, e) => { if (e.ButtonState == MouseButtonState.Pressed) w.DragMove(); }; w.Loaded += (s, e) => { if (l.Count > 0) { l[0].Focus(); l[0].SelectAll(); } }; return w.ShowDialog() == true ? (l.Select(x => x.Text.Trim()).ToArray(), t) : ((string[], int)?)null;
    }

    // ---- Profils ----
    static FrameworkElement Pastille(Profil p, double taille) { var t = new TextBlock { Text = p.Lettre, FontSize = taille * .52, FontWeight = FontWeights.SemiBold, Foreground = encre, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; return new Border { Width = taille, Height = taille, CornerRadius = new CornerRadius(taille / 2), Background = Peindre(p.Teinte), Child = t }; }
    void MenuProfils() {
      var m = new ContextMenu(); foreach (var p in Profils.I.Liste) { var e = UI.Entree(p.Nom + (string.IsNullOrEmpty(p.Mail) ? "" : "   " + p.Mail), () => OuvrirProfil(p)); e.IsChecked = p == profil; m.Items.Add(e); } m.Items.Add(new Separator());
      if (profil.Connexion != null) m.Items.Add(UI.Entree("Se connecter à " + profil.Mail, () => Nouveau(profil.Connexion))); m.Items.Add(UI.Entree("Modifier ce profil…", ModifierProfil)); m.Items.Add(UI.Entree("Ajouter un profil…", AjouterProfil)); if (profil.Cle != "") m.Items.Add(UI.Entree("Supprimer ce profil…", SupprimerProfil)); Deplier(m, boutonProfil);
    }
    static void OuvrirProfil(Profil p) { var n = Ouvertes.Cast<Navigateur>().LastOrDefault(x => x.profil == p && !x.prive); if (n != null) Fenetres.Activer(UI.Poignee(n)); else Programme.OuvrirNavigateur(null, true, false, p); }
    const string Explique = "Chaque profil a ses comptes, ses favoris, son historique et ses mots de passe à lui.";
    void AjouterProfil() { var r = Fiche("Ajouter un profil", Explique, "Créer", new[] { ("Nom", "", false), ("Adresse mail (facultatif)", "", false) }, Profils.I.Liste.Count); if (r == null) return; var v = r.Value.v; OuvrirProfil(Profils.I.Creer(v[0] != "" ? v[0] : v[1] != "" ? v[1].Split('@')[0] : "Profil " + (Profils.I.Liste.Count + 1), v[1], r.Value.t)); }
    void ModifierProfil() { var r = Fiche("Modifier le profil", null, "Garder", new[] { ("Nom", profil.Nom, false), ("Adresse mail (facultatif)", profil.Mail ?? "", false) }, profil.Teinte); if (r == null) return; if (r.Value.v[0] != "") profil.Nom = r.Value.v[0]; profil.Mail = r.Value.v[1]; profil.Teinte = r.Value.t; Profils.I.Ecrire(); foreach (Navigateur n in Ouvertes) n.Parer(); if (ici?.Url == null) Choisir(ici); }
    void Parer() { if (boutonProfil == null) return; boutonProfil.Content = Pastille(profil, 22); var n = "Profil : " + profil.Nom + (string.IsNullOrEmpty(profil.Mail) ? "" : " (" + profil.Mail + ")"); boutonProfil.ToolTip = n; System.Windows.Automation.AutomationProperties.SetName(boutonProfil, n); }
    void SupprimerProfil() {
      if (MessageBox.Show(this, "Supprimer le profil « " + profil.Nom + " » ?\nSes favoris, son historique, ses connexions et ses " + profil.Coffre.Cles.Count + " mots de passe seront effacés de ce PC, pour de bon.", "Navigateur", MessageBoxButton.OKCancel, MessageBoxImage.Warning, MessageBoxResult.Cancel) != MessageBoxResult.OK) return;
      var p = profil; var l = Ouvertes.Cast<Navigateur>().Where(x => x.profil == p).ToList(); if (Ouvertes.Count == l.Count) OuvrirProfil(Profils.I.Liste[0]); foreach (var n in l) { n.perdu = true; n.Close(); } Profils.I.Supprimer(p);
    }

    // ---- Connexions : la barre sous l'adresse ----
    [DataContract] sealed class Mot { [DataMember(Name = "quoi")] public string Quoi { get; set; } [DataMember(Name = "nom")] public string Nom { get; set; } [DataMember(Name = "mot")] public string Cache { get; set; } [DataMember(Name = "id")] public int Id { get; set; } [DataMember(Name = "textes")] public string[] Textes { get; set; } [DataMember(Name = "taille")] public int Taille { get; set; } [DataMember(Name = "fond")] public string Fond { get; set; } }
    /// <summary>Ce que dit la page. Le site est celui que le moteur annonce, jamais celui que la page prétend être.</summary>
    async void Ecouter(Onglet o, CoreWebView2 c, CoreWebView2WebMessageReceivedEventArgs e) {
      try {
        var t = e.TryGetWebMessageAsString(); if (t == null || t.Length > (o.Traduit != null ? 200000 : 4000) || t.Length == 0 || t[0] != '{') return; Mot m; using (var s = new MemoryStream(Encoding.UTF8.GetBytes(t))) m = (Mot)new DataContractJsonSerializer(typeof(Mot)).ReadObject(s); if (m.Quoi == "traduire") { if (o.Traduit != null && m.Textes != null) Rendre(o, c, m.Id, m.Textes); return; } if (m.Quoi == "lecture") { if (m.Taille >= 14 && m.Taille <= 34 && new[] { "sombre", "sepia", "clair" }.Contains(m.Fond)) { Livre.Lettres = m.Taille; Livre.Papier = m.Fond; noter.Stop(); noter.Start(); } return; } var u = e.Source; if (!Livre.MotsDePasse || !Coffre.Sure(u)) return;
        if (m.Quoi == "champ") { if (profil.Coffre.Pour(u).Count > 0 && !o.SansBarre) { o.Comptes = true; Barrer(); } }
        else if (m.Quoi == "mot" && !prive && profil.Coffre.Neuve(u, m.Nom, m.Cache)) { o.Attente = (u, m.Nom ?? "", m.Cache); var a = o.Attente; await Task.Delay(essai ? 300 : 1200); if (o.Attente.Equals(a)) { o.AttenteVue = true; Barrer(); } await Task.Delay(60000); if (o.Attente.Equals(a)) { o.Attente = default; o.AttenteVue = false; Barrer(); } }
      } catch (Exception x) { if (!(x is ArgumentException)) Journal.Note("connexion", x); }
    }
    void Barrer() {
      var o = ici; barre.Child = null; barre.Visibility = Visibility.Collapsed; if (o?.Url == null || enGrille) return; var p = new DockPanel { Height = 40, Margin = new Thickness(12, 0, 8, 0) }; void F(Action a) { var x = Petit("croix", "Fermer", a); DockPanel.SetDock(x, Dock.Right); p.Children.Add(x); }
      Button B(string t, Action a, string st = "Touche") { var b = UI.Bouton(new TextBlock { Text = t, MaxWidth = 240, TextTrimming = TextTrimming.CharacterEllipsis }, a, st); b.Height = 28; b.Padding = new Thickness(12, 0, 12, 0); b.Margin = new Thickness(6, 0, 0, 0); b.Focusable = false; System.Windows.Automation.AutomationProperties.SetName(b, t); return b; } var ic = UI.Icone("cle", 17, "Gris"); ic.Margin = new Thickness(0, 0, 10, 0);
      if (o.Info != null) { F(() => { o.Info = null; Barrer(); }); var il = UI.Icone("langue", 17, "Gris"); il.Margin = ic.Margin; p.Children.Add(il); if (o.Traduit != null) { var b = B("Voir l'original", Traduire); DockPanel.SetDock(b, Dock.Right); p.Children.Add(b); } p.Children.Add(UI.Texte(o.Info, 13));
      } else if (o.AttenteVue && o.Attente.mot != null) {
        var (u, nom, mot) = o.Attente; void Fini() { o.Attente = default; o.AttenteVue = false; Barrer(); } F(Fini); var d = new StackPanel { Orientation = Orientation.Horizontal }; DockPanel.SetDock(d, Dock.Right); d.Children.Add(B("Garder", () => { try { profil.Coffre.Garder(u, nom, mot); } catch (Exception e) { Journal.Note("coffre", e); MessageBox.Show(this, "Pas réussi à le garder : " + e.Message, "Navigateur"); } Fini(); }, "ToucheClaire")); d.Children.Add(B("Jamais ici", () => { profil.Coffre.Taire(u); Fini(); })); p.Children.Add(d); p.Children.Add(ic); var t = UI.Texte("Garder le mot de passe" + (nom == "" ? "" : " de " + nom) + " pour " + Coffre.Site(u) + " ?", 13); t.TextWrapping = TextWrapping.NoWrap; t.TextTrimming = TextTrimming.CharacterEllipsis; p.Children.Add(t);
      } else if (o.Comptes) {
        var l = profil.Coffre.Pour(o.Url); if (l.Count == 0) return; F(() => { o.Comptes = false; o.SansBarre = true; Barrer(); }); p.Children.Add(ic); p.Children.Add(UI.Texte("Se connecter avec", 13)); var d = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var k in l.Take(3)) d.Children.Add(B(k.Nom == "" ? "le mot de passe gardé" : k.Nom, () => Remplir(o, k), "ToucheClaire")); if (l.Count > 3) d.Children.Add(B("Autres…", () => OuvrirCles(Coffre.Site(o.Url)))); p.Children.Add(d);
      } else return; barre.Child = p; barre.Visibility = Visibility.Visible;
    }
    /// <summary>Remplit après un clic seulement, et la page revérifie son propre nom : elle a pu changer entre-temps.</summary>
    async void Remplir(Onglet o, Cle k) {
      try { var c = o.Vue?.CoreWebView2; if (c == null || !Coffre.Sure(c.Source) || Coffre.Site(c.Source) != k.Site) return; var t = Encoding.UTF8.GetString(Pieces.Lire("remplir.js")).Replace("__ARGS__", Json(k.Site) + "," + Json(k.Nom) + "," + Json(k.Mot)); if (await c.ExecuteScriptAsync(t) == "true") { o.Comptes = false; Barrer(); o.Vue?.Focus(); } } catch (Exception e) { Journal.Note("connexion", e); }
    }
    static string Json(string t) { using (var m = new MemoryStream()) { new DataContractJsonSerializer(typeof(string)).WriteObject(m, t ?? ""); return Encoding.UTF8.GetString(m.ToArray()).Replace("\u2028", "\\u2028").Replace("\u2029", "\\u2029"); } }

    // ---- La page des mots de passe ----
    string cherche = "";
    void OuvrirCles(string filtre = "") { cherche = filtre; OuvrirPage(PCles); }
    void LesCles() {
      var cf = profil.Coffre; var s = new StackPanel { Width = 680, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 22, 0, 30) }; var l = new StackPanel(); TextBox q = null; s.Children.Add(Saisie("Chercher un site ou un compte", () => Remplir(), out q)); var h = new WrapPanel { Margin = new Thickness(0, 12, 0, 4) }; foreach (var x in new[] { ("Ajouter", (Action)(() => Modifier(null))), ("Importer", ImporterCles), ("Sauvegarder", SauverCles), ("Relier NordPass", OuvrirNordPass) }) { var b = UI.Bouton(x.Item1, x.Item2, "Second"); b.Margin = new Thickness(0, 0, 8, 0); h.Children.Add(b); } s.Children.Add(h);
      var n = UI.Texte("Chiffrés par Windows avec ta session, sur ce PC seulement.", 12, "Gris"); n.Margin = new Thickness(4, 4, 0, 8); s.Children.Add(n); if (cf.Illisible) { var a = UI.Texte("Le coffre de ce profil ne s'ouvre pas avec cette session de Windows. Il sera mis de côté, pas effacé.", 13, "Texte", true); a.Margin = new Thickness(4, 0, 0, 8); s.Children.Add(a); } s.Children.Add(l);
      async void Modifier(Cle k) { if (k != null && !await Coffre.Autoriser()) return; var r = Fiche(k == null ? "Ajouter un mot de passe" : "Modifier", null, "Garder", new[] { ("Site", k?.Site ?? "", false), ("Identifiant ou adresse mail", k?.Nom ?? "", false), ("Mot de passe", k?.Mot ?? "", true) }); if (r == null) return; var v = r.Value.v; var st = Coffre.Site(v[0]); if (st == "" || v[2] == "") { MessageBox.Show(this, "Il faut au moins un site (par exemple youtube.com) et un mot de passe.", "Navigateur"); return; } try { if (k == null) cf.Garder(v[0], v[1], v[2]); else cf.Changer(k, st, v[1], v[2]); } catch (Exception e) { Journal.Note("coffre", e); MessageBox.Show(this, "Pas réussi : " + e.Message, "Navigateur"); } Remplir(); }
      void Remplir() {
        l.Children.Clear(); var m = Applis.Simplifier(q.Text).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); var t = cf.Cles.Where(x => { var z = x.Site + " " + Applis.Simplifier(x.Nom); return m.All(z.Contains); }).OrderBy(x => x.Site).ThenBy(x => x.Nom).ToList();
        if (t.Count == 0) { var v = UI.Texte(m.Length > 0 ? "Rien trouvé" : "Rien ici pour l'instant. Le navigateur te proposera de garder tes mots de passe quand tu te connecteras.", 13, "Gris"); v.TextAlignment = TextAlignment.Center; v.Margin = new Thickness(0, 36, 0, 0); l.Children.Add(v); return; }
        l.Children.Add(UI.Groupe(t.Take(200).Select(k => { var p = new StackPanel { Orientation = Orientation.Horizontal }; void B(string nom, Action a) { var b = UI.Bouton(nom, a, "Touche"); b.Height = 28; b.Padding = new Thickness(10, 0, 10, 0); b.Margin = new Thickness(4, 0, 0, 0); System.Windows.Automation.AutomationProperties.SetName(b, nom + ", " + k.Site); p.Children.Add(b); } B("Copier", async () => { if (await Coffre.Autoriser()) Coffre.Copier(k.Mot); }); B("Voir", () => Modifier(k)); B("Ouvrir", () => Nouveau("https://" + k.Site, true, ici)); B("Retirer", () => { if (MessageBox.Show(this, "Retirer le mot de passe de " + k.Site + " ?", "Navigateur", MessageBoxButton.OKCancel, MessageBoxImage.Warning, MessageBoxResult.Cancel) == MessageBoxResult.OK) { cf.Retirer(k); Remplir(); } }); return (UIElement)UI.Ligne(null, k.Site, k.Nom, p); }))); if (t.Count > 200) { var v = UI.Texte("Et " + (t.Count - 200) + " autres : cherche par nom.", 12.5, "Gris"); v.Margin = new Thickness(4, 10, 0, 0); l.Children.Add(v); }
      }
      q.Text = cherche; cherche = ""; Remplir(); page.Children.Add(new ScrollViewer { Content = s, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }); Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => q.Focus()));
    }
    void ImporterCles() {
      var d = new Microsoft.Win32.OpenFileDialog { Title = "Une sauvegarde de Limpide, ou le fichier CSV de NordPass, Chrome, Edge ou Firefox", Filter = "Mots de passe|*.limpide;*.csv" }; if (d.ShowDialog(this) != true) return;
      try { if (new FileInfo(d.FileName).Length > 20000000) throw new InvalidDataException("fichier trop gros"); if (ReprendreCles(File.ReadAllBytes(d.FileName))) return; var (pris, non) = profil.Coffre.Importer(File.ReadAllText(d.FileName)); if (pris < 0) { MessageBox.Show(this, "Ce fichier ne contient pas de mots de passe que je sache lire.", "Navigateur"); return; } if (ici?.Page == PCles) Choisir(ici); if (pris == 0) { MessageBox.Show(this, "Aucun mot de passe dans ce fichier.", "Navigateur"); return; }
        if (MessageBox.Show(this, pris + " mots de passe ajoutés." + (non > 0 ? " " + non + " lignes laissées (notes, cartes, sans site)." : "") + "\n\nCe fichier les contient en clair : n'importe qui peut l'ouvrir. L'effacer maintenant ?\n" + d.FileName, "Navigateur", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes) File.Delete(d.FileName); } catch (Exception e) { Journal.Note("coffre", e); MessageBox.Show(this, "Pas réussi : " + e.Message, "Navigateur"); }
    }

    // ---- NordPass : son extension officielle, reprise de Chrome, Edge ou Brave où l'utilisateur l'a installée ----
    static string Lisible(string f) { try { return File.Exists(f) && new FileInfo(f).Length < 2000000 ? File.ReadAllText(f) : ""; } catch { return ""; } }
    static string Extrait(string json, string motif) { var m = System.Text.RegularExpressions.Regex.Match(json, motif); return m.Success ? m.Groups[1].Value : null; }
    internal static string NomExtension(string d) { var j = Lisible(Path.Combine(d, "manifest.json")); var n = Extrait(j, "(?m)^\\s*(?:\\{\\s*)?\"name\"\\s*:\\s*\"([^\"]+)\"") ?? Extrait(j, "\"name\"\\s*:\\s*\"([^\"]+)\""); if (n != null && n.StartsWith("__MSG_")) { var k = System.Text.RegularExpressions.Regex.Escape(n.Substring(6).TrimEnd('_')); var g = Extrait(j, "\"default_locale\"\\s*:\\s*\"([A-Za-z_]+)\"") ?? "en"; n = Extrait(Lisible(Path.Combine(d, "_locales", g, "messages.json")), "(?i)\"" + k + "\"\\s*:\\s*\\{[^}]*?\"message\"\\s*:\\s*\"([^\"]+)\""); } return n ?? ""; }
    static string TrouverNordPass() {
      var b = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData); string mieux = null; var v = new Version(0, 0);
      foreach (var n in new[] { @"Google\Chrome", @"Microsoft\Edge", @"BraveSoftware\Brave-Browser", @"Vivaldi" }) try { var u = Path.Combine(b, n, "User Data"); if (!Directory.Exists(u)) continue; foreach (var p in Directory.GetDirectories(u)) { var x = Path.Combine(p, "Extensions"); if (!Directory.Exists(x)) continue; foreach (var i in Directory.GetDirectories(x)) foreach (var d in Directory.GetDirectories(i)) if (NomExtension(d).StartsWith("NordPass") && Version.TryParse(Path.GetFileName(d).Split('_')[0], out var w) && w > v) { v = w; mieux = d; } } } catch (Exception e) { Journal.Note("nordpass", e); } return mieux;
    }
    static void Copier(string de, string vers) { Directory.CreateDirectory(vers); foreach (var f in Directory.GetFiles(de)) File.Copy(f, Path.Combine(vers, Path.GetFileName(f)), true); foreach (var d in Directory.GetDirectories(de)) if (Path.GetFileName(d) != "_metadata") Copier(d, Path.Combine(vers, Path.GetFileName(d))); }       // « _metadata » est réservé aux magasins : le moteur refuserait le dossier
    async void OuvrirNordPass() {
      Onglet o = null; try {
        var d = TrouverNordPass(); var la = Path.Combine(Moteur.Dossier, "NordPass"); string ou = Directory.Exists(la) ? Directory.GetDirectories(la).OrderByDescending(x => x).FirstOrDefault(x => File.Exists(Path.Combine(x, "manifest.json"))) : null;
        if (d == null && ou == null) { if (MessageBox.Show(this, "Installe d'abord l'extension NordPass dans Edge ou Chrome, puis reviens cliquer ici : Limpide la reprendra toute seule.\n\nOuvrir sa page dans Edge ?\n\n(Autre solution : dans NordPass, exporte tes mots de passe en CSV, puis « Importer ».)", "NordPass", MessageBoxButton.OKCancel, MessageBoxImage.Information) == MessageBoxResult.OK) Applis.Lancer("microsoft-edge:https://microsoftedge.microsoft.com/addons/search/nordpass"); return; }
        if (d != null) { var c0 = Path.Combine(la, Path.GetFileName(d)); if (!File.Exists(Path.Combine(c0, "complet"))) { await Task.Run(() => Copier(d, c0)); File.WriteAllText(Path.Combine(c0, "complet"), ""); } ou = c0; }
        o = Nouveau("about:blank"); CoreWebView2 c = null; for (int i = 0; i < 100 && (c == null || o.Charge); i++) { await Task.Delay(100); c = o.Vue?.CoreWebView2; } if (c == null || !onglets.Contains(o)) return;
        var e = (await c.Profile.GetBrowserExtensionsAsync()).FirstOrDefault(x => x.Name.StartsWith("NordPass")); if (e == null || Lisible(Path.Combine(profil.Dossier, "nordpass.txt")) != ou) { e = await c.Profile.AddBrowserExtensionAsync(ou); Directory.CreateDirectory(profil.Dossier); File.WriteAllText(Path.Combine(profil.Dossier, "nordpass.txt"), ou); } if (!e.IsEnabled) await e.EnableAsync(true); profil.NordPass = true; Profils.I.Ecrire();
        var j = Lisible(Path.Combine(ou, "manifest.json")); var pg = Extrait(j, "\"default_popup\"\\s*:\\s*\"([^\"]+)\"") ?? Extrait(j, "\"options_page\"\\s*:\\s*\"([^\"]+)\""); if (pg == null) throw new InvalidDataException("l'extension n'a pas de page à ouvrir"); Aller(o, "chrome-extension://" + e.Id + "/" + pg.Replace("\\/", "/").TrimStart('/'));
      } catch (Exception e) { Journal.Note("nordpass", e); if (o != null && onglets.Contains(o) && onglets.Count > 1) Fermer(o); MessageBox.Show(this, "NordPass n'a pas pu se relier : " + e.Message + "\n\nTu peux quand même apporter tes mots de passe : dans NordPass, exporte-les en CSV, puis « Importer ».", "NordPass"); }
    }

    /// <summary>Un favori ajouté à la main, depuis la page d'accueil.</summary>
    void AjouterRaccourci() { var r = Fiche("Ajouter un raccourci", null, "Ajouter", new[] { ("Nom", "", false), ("Adresse", "", false) }); if (r == null) return; var u = Toiles.Comprendre(r.Value.v[1], null); if (u == null || Toiles.Cherche(u) != null) { MessageBox.Show(this, "Cette adresse n'est pas bonne. Écris-la comme youtube.com", "Navigateur"); return; } Livre.Favoris.RemoveAll(x => x.Url == u); Livre.Favoris.Add(new Lieu { Url = u, Titre = r.Value.v[0] != "" ? r.Value.v[0] : Coffre.Site(u) }); Livre.Ecrire(); Choisir(ici); }
  }
}
