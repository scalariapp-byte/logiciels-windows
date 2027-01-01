using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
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
  /// <summary>Un onglet. Endormi ou rangé, il ne garde presque rien : son adresse, son titre, son icône.</summary>
  sealed class Onglet { public string Url, Titre, Cible; public WebView2 Vue; public DateTime Quitte = DateTime.Now; public bool Dort, Garder, Ecrit, Charge, Tombe, Reglages, Historique; public readonly List<string> Scripts = new List<string>(); public int Coupes, Descentes; public Button Touche; public TextBlock Nom; public Image Dessin; public string Adresse => Url ?? ""; }

  /// <summary>Le navigateur de Limpide. Une page d'accueil vide ne lance même pas le moteur ; un onglet quitté s'endort au bout d'une minute et rend sa mémoire au bout d'une demi-heure.</summary>
  sealed class Navigateur : Window {
    static List<Window> Ouvertes => Programme.Navigateurs; static readonly bool essai = Environment.GetEnvironmentVariable("LIMPIDE_ESSAI") != null; static int Dodo => essai ? 5 : Carnet.I.Dodo == 0 ? int.MaxValue : Carnet.I.Dodo * 60; static int Range => essai ? 25 : Carnet.I.Range == 0 ? int.MaxValue : Carnet.I.Range * 60;       // en secondes
    readonly bool prive; readonly List<Onglet> onglets = new List<Onglet>(); readonly Stack<string> fermes = new Stack<string>(); Onglet ici; CoreWebView2ControllerOptions choix;
    readonly StackPanel rangee = new StackPanel { Orientation = Orientation.Horizontal }; readonly Grid page = new Grid(), tout = new Grid(); readonly DockPanel haut, outils; readonly Border cadre;
    readonly TextBox champ = new TextBox { BorderThickness = new Thickness(0), Background = Brushes.Transparent, FontSize = 13.5, VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(6, 0, 6, 0) }; readonly TextBlock alerte = UI.Texte("Pas sécurisé", 12, "Gris", true), coupes = UI.Texte("", 11.5, "Herite");
    readonly Popup idees = new Popup { Placement = PlacementMode.Bottom, AllowsTransparency = true, StaysOpen = true }; readonly StackPanel listeIdees = new StackPanel(); List<Lieu> proposes = new List<Lieu>(); int vise = -1; bool tape;
    readonly Button arriere, avant, relire, etoile, filtre; readonly Border trait = new Border { Height = 2, VerticalAlignment = VerticalAlignment.Bottom, Visibility = Visibility.Collapsed }; readonly DispatcherTimer veille = new DispatcherTimer { Interval = TimeSpan.FromSeconds(essai ? 3 : 15) }, noter = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };

    public Navigateur(string url, bool prive = false) {
      this.prive = prive; Title = "Navigateur"; Width = 1120; Height = 740; MinWidth = 560; MinHeight = 360; FontFamily = UI.Police; UseLayoutRounding = true; Icon = Programme.Logo; WindowStartupLocation = Ouvertes.Count == 0 ? WindowStartupLocation.CenterScreen : WindowStartupLocation.Manual; if (Ouvertes.Count > 0) { Left = Ouvertes.Last().Left + 28; Top = Ouvertes.Last().Top + 28; }
      SetResourceReference(BackgroundProperty, "Fond"); SetResourceReference(ForegroundProperty, "Texte"); WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 42, CornerRadius = new CornerRadius(0), GlassFrameThickness = new Thickness(0, 0, 0, 1), ResizeBorderThickness = new Thickness(6), UseAeroCaptionButtons = false });
      SourceInitialized += (s, e) => { int v = 2; try { Natif.DwmSetWindowAttribute(UI.Poignee(this), 33, ref v, 4); } catch { } }; Ouvertes.Add(this);

      haut = new DockPanel { Height = 42, Margin = new Thickness(12, 6, 10, 0) }; var feux = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 10, 0) }; foreach (var b in Principal.Feux(this)) feux.Children.Add(b); haut.Children.Add(feux);
      if (prive) { var p = UI.Texte("Privé", 12.5, "Gris", true); p.Margin = new Thickness(0, 0, 10, 0); haut.Children.Add(p); }
      var neuf = Petit("plus", "Nouvel onglet (Ctrl+T)", () => Nouveau(null)); DockPanel.SetDock(neuf, Dock.Right); haut.Children.Add(neuf); haut.Children.Add(rangee); haut.SizeChanged += (s, e) => Largeurs();

      outils = new DockPanel { Height = 40, Margin = new Thickness(10, 2, 10, 4) }; arriere = Petit("gauche", "Précédent", () => { if (ici?.Vue?.CoreWebView2?.CanGoBack == true) ici.Vue.GoBack(); }); avant = Petit("droite", "Suivant", () => { if (ici?.Vue?.CoreWebView2?.CanGoForward == true) ici.Vue.GoForward(); }); relire = Petit("retour", "Recharger", Recharger); foreach (var b in new[] { arriere, avant, relire }) outils.Children.Add(b);
      var menu = Petit("points", "Menu", Menu); etoile = Petit("etoile", "Garder en favori (Ctrl+D)", Favori); filtre = Petit("bouclier", "Pubs et pistage", MenuFiltre); foreach (var b in new[] { menu, etoile, filtre }) { b.Margin = new Thickness(3, 0, 0, 0); DockPanel.SetDock(b, Dock.Right); outils.Children.Add(b); }
      var fp = new StackPanel { Orientation = Orientation.Horizontal }; fp.Children.Add(UI.Icone("bouclier", 17, "Herite")); fp.Children.Add(coupes); filtre.Content = fp; filtre.Width = double.NaN; filtre.MinWidth = 32; filtre.Padding = new Thickness(7, 0, 7, 0);
      champ.SetResourceReference(ForegroundProperty, "Texte"); champ.SetResourceReference(TextBoxBase.CaretBrushProperty, "Accent"); System.Windows.Automation.AutomationProperties.SetName(champ, "Adresse ou recherche"); var indice = UI.Texte("Chercher, ou taper une adresse", 13.5, "Gris"); indice.IsHitTestVisible = false; indice.Margin = new Thickness(9, 0, 0, 0); alerte.Margin = new Thickness(10, 0, 0, 0); alerte.Visibility = Visibility.Collapsed;
      var g = new Grid(); g.Children.Add(indice); g.Children.Add(champ); var ch = new DockPanel(); ch.Children.Add(alerte); ch.Children.Add(g); var creux = new Rainure { Height = 32, Margin = new Thickness(5, 0, 2, 0), Child = ch }.Arrondir(7); creux.SetResourceReference(Border.BackgroundProperty, "Champ"); outils.Children.Add(creux);

      trait.SetResourceReference(Border.BackgroundProperty, "Accent"); cadre = new Border { Margin = new Thickness(5, 0, 5, 5), Child = page }; var d = new DockPanel(); var t = new Grid(); t.Children.Add(outils); t.Children.Add(trait); DockPanel.SetDock(haut, Dock.Top); DockPanel.SetDock(t, Dock.Top); d.Children.Add(haut); d.Children.Add(t); d.Children.Add(cadre); tout.Children.Add(d); Content = tout;

      var fi = new Border { Padding = new Thickness(5), BorderThickness = new Thickness(1), Child = listeIdees }.Arrondir(8); fi.SetResourceReference(Border.BackgroundProperty, "Menu"); fi.SetResourceReference(Border.BorderBrushProperty, "Bord"); idees.Child = fi; idees.PlacementTarget = creux;
      champ.TextChanged += (s, e) => { indice.Visibility = champ.Text == "" ? Visibility.Visible : Visibility.Hidden; if (champ.IsKeyboardFocused && tape) Proposer(); }; champ.PreviewMouseLeftButtonUp += (s, e) => { if (!idees.IsOpen && champ.SelectionLength == champ.Text.Length) Proposer(true); }; champ.PreviewTextInput += (s, e) => tape = true; champ.GotKeyboardFocus += (s, e) => { if (ici != null && champ.Text == Toiles.Court(ici.Adresse)) champ.Text = ici.Adresse; champ.Dispatcher.BeginInvoke(new Action(champ.SelectAll)); }; champ.LostKeyboardFocus += (s, e) => { idees.IsOpen = false; tape = false; Montrer(); };
      champ.PreviewKeyDown += (s, e) => {
        if (e.Key == Key.Enter) { var u = vise >= 0 && vise < proposes.Count ? proposes[vise].Url : Toiles.Comprendre(champ.Text, Carnet.I.Chercheur, Carnet.I.Epure); idees.IsOpen = false; if (u != null) { if (Keyboard.Modifiers == ModifierKeys.Alt) Nouveau(u); else Aller(ici, u); } e.Handled = true; }
        else if (e.Key == Key.Escape) { if (idees.IsOpen) idees.IsOpen = false; else { champ.Text = ici?.Adresse ?? ""; champ.SelectAll(); } e.Handled = true; } else if ((e.Key == Key.Down || e.Key == Key.Up) && !idees.IsOpen) { Proposer(true); e.Handled = true; } else if ((e.Key == Key.Down || e.Key == Key.Up) && idees.IsOpen) { vise = Math.Max(-1, Math.Min(proposes.Count - 1, vise + (e.Key == Key.Down ? 1 : -1))); Dessiner(); e.Handled = true; } else if (e.Key == Key.Back || e.Key == Key.Delete) tape = true;
      };
      PreviewKeyDown += Raccourcis; veille.Tick += (s, e) => Endormir(); veille.Start(); noter.Tick += (s, e) => { noter.Stop(); Carnet.I.Ecrire(); }; Deactivated += (s, e) => idees.IsOpen = false; LocationChanged += (s, e) => idees.IsOpen = false;
      StateChanged += (s, e) => { Ajuster(); if (ici != null) { if (WindowState == WindowState.Minimized) Poser(ici, false); else Reveiller(ici); } }; Activated += (s, e) => { if (ici?.Vue != null && !champ.IsKeyboardFocused) ici.Vue.Focus(); };
      Closing += (s, e) => { if (!prive) { var l = onglets.Where(o => o.Adresse.StartsWith("http")).Select(o => new Lieu { Url = o.Url, Titre = o.Titre }).ToList(); if (l.Count > 0) Carnet.I.Dernier = l; } noter.Stop(); Carnet.I.Ecrire(); };
      Closed += (s, e) => { veille.Stop(); Ouvertes.Remove(this); foreach (var o in onglets) Jeter(o); onglets.Clear(); page.Children.Clear(); if (Ouvertes.Count == 0) Carnet.Oublier(); Programme.FichiersFermes(); Memoire.Alleger(); };
      Nouveau(url); if (url == null && !prive && Carnet.I.Reprendre && Ouvertes.Count == 1 && Carnet.I.Dernier.Count > 0) Reprendre(Carnet.I.Dernier);
    }
    static Button Petit(string ic, string nom, Action a) { var b = UI.Bouton(UI.Icone(ic, 17, "Herite"), a, "Touche"); b.Width = b.Height = 32; b.Padding = new Thickness(0); b.Margin = new Thickness(0, 0, 3, 0); b.ToolTip = nom; b.Focusable = false; System.Windows.Automation.AutomationProperties.SetName(b, nom); WindowChrome.SetIsHitTestVisibleInChrome(b, true); return b; }

    // ---- Onglets ----
    Onglet Nouveau(string url, bool devant = true, Onglet apres = null) {
      var o = new Onglet { Url = url, Titre = url == null ? "Nouvel onglet" : Toiles.Hote(url) }; var c = new DockPanel { LastChildFill = true }; var x = new Border { Width = 20, Height = 20, Background = Brushes.Transparent, Child = UI.Icone("croix", 12, "Herite", 2), ToolTip = "Fermer (Ctrl+W)" }; System.Windows.Automation.AutomationProperties.SetName(x, "Fermer l'onglet"); x.PreviewMouseLeftButtonDown += (s, e) => { e.Handled = true; Fermer(o); }; DockPanel.SetDock(x, Dock.Right); c.Children.Add(x);
      o.Dessin = new Image { Visibility = Visibility.Collapsed, Width = 16, Height = 16, Margin = new Thickness(0, 0, 7, 0) }; c.Children.Add(o.Dessin); o.Nom = UI.Texte(o.Titre, 12.5, "Herite"); o.Nom.TextWrapping = TextWrapping.NoWrap; o.Nom.TextTrimming = TextTrimming.CharacterEllipsis; c.Children.Add(o.Nom);
      o.Touche = UI.Bouton(c, () => Choisir(o), "Touche"); o.Touche.Height = 32; o.Touche.Margin = new Thickness(0, 0, 3, 0); o.Touche.Padding = new Thickness(9, 0, 4, 0); o.Touche.HorizontalContentAlignment = HorizontalAlignment.Stretch; o.Touche.Focusable = false; WindowChrome.SetIsHitTestVisibleInChrome(o.Touche, true); o.Touche.MouseDown += (s, e) => { if (e.ChangedButton == MouseButton.Middle) { Fermer(o); e.Handled = true; } }; o.Touche.MouseRightButtonUp += (s, e) => { MenuOnglet(o); e.Handled = true; };
      int i = apres == null ? onglets.Count : onglets.IndexOf(apres) + 1; onglets.Insert(i, o); rangee.Children.Insert(i, o.Touche); Largeurs(); if (devant || ici == null) Choisir(o); return o;
    }
    void Largeurs() { double l = haut.ActualWidth - 150 - (prive ? 50 : 0); if (l <= 0 || onglets.Count == 0) return; var w = Math.Max(38, Math.Min(210, l / onglets.Count - 3)); foreach (var o in onglets) { o.Touche.Width = w; o.Nom.Visibility = w < 62 ? Visibility.Collapsed : Visibility.Visible; } }
    void Choisir(Onglet o) {
      if (ici != null && ici != o) { ici.Touche.SetResourceReference(StyleProperty, "Touche"); Poser(ici, false); } ici = o; o.Touche.SetResourceReference(StyleProperty, "ToucheClaire"); champ.Text = Toiles.Court(o.Adresse);
      for (int i = page.Children.Count - 1; i >= 0; i--) if (!(page.Children[i] is WebView2)) page.Children.RemoveAt(i);
      if (o.Tombe) { Erreur("Cette page s'est arrêtée", "Le reste du navigateur va bien.", "Recharger", () => { o.Tombe = false; Aller(o, o.Url); }); Etat(); return; }
      if (o.Reglages && o.Url == null) { LesReglages(); Etat(); return; }
      if (o.Historique && o.Url == null) { LHistorique(); Etat(); return; }
      if (o.Url == null) { Accueil(); Etat(); Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => champ.Focus())); return; } Reveiller(o); Etat(); Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => { if (ici == o) { Focus(); o.Vue?.Focus(); } }));       // sinon le clavier resterait dans l'onglet fermé
    }
    void Fermer(Onglet o) { int i = onglets.IndexOf(o); if (i < 0) return; if (o.Url != null && !prive) fermes.Push(o.Url); onglets.RemoveAt(i); rangee.Children.Remove(o.Touche); Jeter(o); if (onglets.Count == 0) { Close(); return; } Largeurs(); if (ici == o) { ici = null; Choisir(onglets[Math.Min(i, onglets.Count - 1)]); } }
    void Jeter(Onglet o) { var v = o.Vue; o.Vue = null; o.Scripts.Clear(); o.Dort = false; o.Charge = false; o.Descentes = 0; if (v != null) { page.Children.Remove(v); try { v.Dispose(); } catch (Exception e) { Journal.Note("onglet", e); } } }
    /// <summary>Caché, un onglet demande peu de mémoire tout de suite ; le sommeil vient ensuite.</summary>
    void Poser(Onglet o, bool vu) { if (!vu) o.Quitte = DateTime.Now; var v = o.Vue; if (v == null) return; v.Visibility = vu ? Visibility.Visible : Visibility.Collapsed; try { if (v.CoreWebView2 != null) v.CoreWebView2.MemoryUsageTargetLevel = vu ? CoreWebView2MemoryUsageTargetLevel.Normal : CoreWebView2MemoryUsageTargetLevel.Low; } catch (Exception e) { Journal.Note("onglet", e); } }
    void Reveiller(Onglet o) { if (o != ici || WindowState == WindowState.Minimized) return; if (o.Vue == null) { if (o.Url != null && !o.Tombe) Aller(o, o.Url); return; } if (o.Dort) { o.Dort = false; try { o.Vue.CoreWebView2.Resume(); } catch { } } Poser(o, true); }
    async void Endormir() {
      foreach (var o in onglets.ToList()) try {
        var c = o.Vue?.CoreWebView2; if (c == null || o == ici && WindowState != WindowState.Minimized || o.Garder || o.Descentes > 0 || o.Charge) continue; var depuis = (DateTime.Now - o.Quitte).TotalSeconds;
        if (!o.Dort && depuis > Dodo && !c.IsDocumentPlayingAudio) {
          o.Ecrit = await c.ExecuteScriptAsync("[...document.querySelectorAll('input,textarea,[contenteditable=true]')].some(e=>e.type!='hidden'&&(e.isContentEditable?e.textContent.trim()!='':e.type=='checkbox'||e.type=='radio'?e.checked!=e.defaultChecked:e.value!=e.defaultValue))") != "false";
          if (o == ici && WindowState != WindowState.Minimized || o.Vue?.CoreWebView2 != c) continue; o.Dort = await c.TrySuspendAsync(); if (o == ici && WindowState != WindowState.Minimized) Reveiller(o);
        } else if (o.Dort && depuis > Range && !o.Ecrit) { Jeter(o); Memoire.Alleger(); }       // rouvert à la même adresse quand on y revient ; jamais si un texte y est commencé
      } catch (Exception e) { if (!(e is ObjectDisposedException)) Journal.Note("sommeil", e); }
    }

    // ---- Pages ----
    async void Aller(Onglet o, string url, CoreWebView2NewWindowRequestedEventArgs demande = null, CoreWebView2Deferral attend = null) {
      if (o == null) { attend?.Complete(); return; } o.Url = o.Cible = url; o.Tombe = o.Reglages = o.Historique = false; if (o.Vue == null && (o.Titre == null || o.Titre == "Nouvel onglet" || o.Titre == "Réglages" || o.Titre == "Historique")) o.Nom.Text = o.Titre = Toiles.Hote(url); if (o == ici) { for (int i = page.Children.Count - 1; i >= 0; i--) if (!(page.Children[i] is WebView2)) page.Children.RemoveAt(i); champ.Text = Toiles.Court(url); }
      try {
        if (o.Vue == null) {
          if (!Moteur.Present()) { attend?.Complete(); if (o == ici) SansMoteur(); return; }
          var env = await Moteur.Ouvrir(); if (!onglets.Contains(o) || o.Vue != null) { attend?.Complete(); return; }
          if (choix == null) { choix = env.CreateCoreWebView2ControllerOptions(); choix.IsInPrivateModeEnabled = prive; }
          var v = new WebView2 { DefaultBackgroundColor = Fond() }; o.Vue = v; page.Children.Add(v); await v.EnsureCoreWebView2Async(env, choix); if (o.Vue != v) { attend?.Complete(); return; } Suivre(o, v.CoreWebView2, env); await Scripter(o); if (o.Vue != v) { attend?.Complete(); return; } if (o != ici) Poser(o, false);
          if (demande != null) { demande.NewWindow = v.CoreWebView2; demande.Handled = true; attend.Complete(); return; }
        }
        if (o.Dort) { o.Dort = false; o.Vue.CoreWebView2.Resume(); } if (o == ici) { Poser(o, true); o.Vue.Focus(); } o.Vue.CoreWebView2.Navigate(o.Url);
      } catch (Exception e) { try { attend?.Complete(); } catch { } Journal.Note("navigateur", e); Jeter(o); choix = null; if (o == ici) Erreur("Cette page ne s'ouvre pas", e.Message, "Réessayer", () => Aller(o, url)); }
    }
    static System.Drawing.Color Fond() { var c = (Application.Current.Resources["Fond"] as SolidColorBrush)?.Color ?? Colors.Black; return System.Drawing.Color.FromArgb(255, c.R, c.G, c.B); }
    void Suivre(Onglet o, CoreWebView2 c, CoreWebView2Environment env) {
      Accorder(c); c.Settings.IsReputationCheckingRequired = true;
      c.PermissionRequested += (s, e) => { if (e.PermissionKind == CoreWebView2PermissionKind.Notifications && Carnet.I.SansAvis) { e.State = CoreWebView2PermissionState.Deny; e.SavesInProfile = false; } };       // caméra, micro, position : le moteur demande toujours
      foreach (var p in Toiles.Pubs) foreach (var m in new[] { "*://" + p + "/*", "*://*." + p + "/*" }) c.AddWebResourceRequestedFilter(m, CoreWebView2WebResourceContext.All, CoreWebView2WebResourceRequestSourceKinds.All);       // le moteur ne nous demande rien pour tout le reste
      c.WebResourceRequested += (s, e) => { if (e.Request.Uri == o.Cible || !Filtre(o.Url) || !Toiles.Bloque(e.Request.Uri, o.Url)) return; e.Response = env.CreateWebResourceResponse(null, 403, "Bloqué", ""); o.Coupes++; if (o == ici) coupes.Text = "  " + o.Coupes; };
      c.ContentLoading += (s, e) => { if (o.Vue != null) o.Vue.DefaultBackgroundColor = System.Drawing.Color.White; };       // sombre en attendant la page, puis blanc comme partout : beaucoup de sites écrivent en noir sans choisir de fond
      c.NavigationStarting += (s, e) => { o.Cible = e.Uri; o.Charge = true; o.Coupes = 0; Etat(); }; c.SourceChanged += (s, e) => { o.Url = c.Source; if (o == ici && !champ.IsKeyboardFocused) champ.Text = Toiles.Court(o.Url); Etat(); if (!e.IsNewDocument) Plustard(c); }; c.HistoryChanged += (s, e) => Etat();
      c.NavigationCompleted += (s, e) => { o.Charge = false; if (e.IsSuccess || e.HttpStatusCode > 0) Retenir(c); Etat(); };
      c.DocumentTitleChanged += (s, e) => { o.Titre = c.DocumentTitle; if (!prive) Carnet.I.Nommer(c.Source, o.Titre); o.Nom.Text = o.Titre; o.Touche.ToolTip = o.Titre; Etat(); };
      c.FaviconChanged += async (s, e) => { try { if (string.IsNullOrEmpty(c.FaviconUri)) { o.Dessin.Source = null; o.Dessin.Visibility = Visibility.Collapsed; return; } using (var f = await c.GetFaviconAsync(CoreWebView2FaviconImageFormat.Png)) { if (f == null) return; var m = new MemoryStream(); await f.CopyToAsync(m); if (m.Length == 0) return; m.Position = 0; var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelWidth = 32; b.StreamSource = m; b.EndInit(); b.Freeze(); o.Dessin.Source = b; o.Dessin.Visibility = Visibility.Visible; } } catch { } };
      c.NewWindowRequested += (s, e) => { var att = e.GetDeferral(); e.Handled = true; var n = Nouveau(null, false, o); n.Titre = Toiles.Hote(e.Uri); n.Nom.Text = n.Titre; n.Url = e.Uri; Aller(n, e.Uri, e, att); if (Keyboard.Modifiers != ModifierKeys.Control) Choisir(n); };       // relié à la page d'origine : les connexions « avec Google » en ont besoin
      c.WindowCloseRequested += (s, e) => Dispatcher.BeginInvoke(new Action(() => Fermer(o))); c.ContainsFullScreenElementChanged += (s, e) => { if (o == ici) Plein(c.ContainsFullScreenElement); };
      c.DownloadStarting += (s, e) => { o.Descentes++; var fini = false; e.DownloadOperation.StateChanged += (q, w) => { if (!fini && e.DownloadOperation.State != CoreWebView2DownloadState.InProgress) { fini = true; o.Descentes--; } }; };
      c.ProcessFailed += (s, e) => { if (e.ProcessFailedKind != CoreWebView2ProcessFailedKind.RenderProcessExited && e.ProcessFailedKind != CoreWebView2ProcessFailedKind.BrowserProcessExited) return; if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.BrowserProcessExited) choix = null; Dispatcher.BeginInvoke(new Action(() => { if (!onglets.Contains(o)) return; Jeter(o); o.Tombe = true; if (o == ici) Choisir(o); })); };
    }
    void Retenir(CoreWebView2 c) { if (prive) return; Carnet.I.Visiter(c.Source, c.DocumentTitle); noter.Stop(); noter.Start(); }
    /// <summary>YouTube et d'autres changent de page sans rien recharger : on attend que le titre suive.</summary>
    async void Plustard(CoreWebView2 c) { try { var u = c.Source; await Task.Delay(1500); if (c.Source == u) Retenir(c); } catch { } }       // onglet fermé entre-temps
    void Accorder(CoreWebView2 c) { c.Settings.IsPasswordAutosaveEnabled = c.Settings.IsGeneralAutofillEnabled = !prive && Carnet.I.MotsDePasse; c.Profile.PreferredTrackingPreventionLevel = Carnet.I.Strict ? CoreWebView2TrackingPreventionLevel.Strict : CoreWebView2TrackingPreventionLevel.Balanced; }
    /// <summary>Pose ou retire le refus des cookies et l'allègement des moteurs de recherche, pour les pages suivantes.</summary>
    async Task Scripter(Onglet o) { var c = o.Vue?.CoreWebView2; if (c == null) return; foreach (var x in o.Scripts) c.RemoveScriptToExecuteOnDocumentCreated(x); o.Scripts.Clear(); foreach (var x in new[] { (Carnet.I.Refuser, "cookies.js"), (Carnet.I.Epure, "epure.js") }) if (x.Item1) o.Scripts.Add(await c.AddScriptToExecuteOnDocumentCreatedAsync(Moteur.Script(x.Item2))); }
    static async void Appliquer() { Carnet.I.Ecrire(); foreach (Navigateur n in Ouvertes.ToList()) { foreach (var o in n.onglets.ToList()) try { if (o.Vue?.CoreWebView2 != null) { n.Accorder(o.Vue.CoreWebView2); await n.Scripter(o); } } catch (Exception e) { Journal.Note("réglages", e); } n.Etat(); } }
    void Recharger() { var o = ici; if (o?.Url == null) return; if (o.Vue?.CoreWebView2 == null) Aller(o, o.Url); else if (o.Charge) o.Vue.Stop(); else o.Vue.Reload(); }
    void Montrer() { if (ici != null) champ.Text = Toiles.Court(ici.Adresse); }
    void Etat() {
      var c = ici?.Vue?.CoreWebView2; arriere.IsEnabled = c?.CanGoBack == true; avant.IsEnabled = c?.CanGoForward == true; relire.IsEnabled = ici?.Url != null; trait.Visibility = ici?.Charge == true ? Visibility.Visible : Visibility.Collapsed; Title = (ici == null || ici.Url == null && !ici.Reglages && !ici.Historique ? "" : ici.Titre + " – ") + "Navigateur";
      coupes.Text = ici?.Coupes > 0 ? "  " + ici.Coupes : ""; filtre.Opacity = Filtre(ici?.Url) ? 1 : .45; bool fav = ici?.Url != null && Carnet.I.EstFavori(ici.Url); etoile.SetResourceReference(StyleProperty, fav ? "ToucheClaire" : "Touche"); etoile.IsEnabled = ici?.Url != null;
      var u = ici?.Adresse ?? ""; alerte.Visibility = u.StartsWith("http:") && Toiles.Hote(u) != "localhost" && Toiles.Hote(u) != "127.0.0.1" ? Visibility.Visible : Visibility.Collapsed;
    }

    // ---- Ce qui s'affiche sans le moteur ----
    void Accueil() {
      var s = new StackPanel { Width = 560, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 70, 0, 30) }; if (prive) { var t = UI.Texte("Navigation privée", 20, "Texte", true); t.Margin = new Thickness(0, 0, 0, 6); s.Children.Add(t); s.Children.Add(UI.Texte("Rien n'est gardé sur ce PC après la fermeture. Les sites et ton fournisseur d'accès te voient quand même.", 13, "Gris")); }
      else {
        var w = new WrapPanel(); foreach (var f in Carnet.I.Favoris.Take(16)) { var t = UI.Texte(f.Titre, 13, "Herite", true); t.TextWrapping = TextWrapping.NoWrap; t.TextTrimming = TextTrimming.CharacterEllipsis; var h = UI.Texte(Toiles.Court(f.Url).Split('/')[0], 11.5, "Herite"); h.Opacity = .65; h.TextWrapping = TextWrapping.NoWrap; h.TextTrimming = TextTrimming.CharacterEllipsis; var p = new StackPanel(); p.Children.Add(t); p.Children.Add(h); var b = UI.Bouton(p, () => Aller(ici, f.Url), "Touche"); b.Width = 134; b.Height = 58; b.Margin = new Thickness(0, 0, 6, 6); b.Padding = new Thickness(11, 0, 8, 0); b.HorizontalContentAlignment = HorizontalAlignment.Left; b.MouseRightButtonUp += (q, e) => { var m = new ContextMenu(); m.Items.Add(UI.Entree("Retirer des favoris", () => { Carnet.I.Favoris.Remove(f); Carnet.I.Ecrire(); Choisir(ici); })); m.IsOpen = true; }; w.Children.Add(b); }
        if (w.Children.Count == 0) { var t = UI.Texte("Tes favoris s'afficheront ici. Ajoute une page avec l'étoile.", 13, "Gris"); t.TextAlignment = TextAlignment.Center; s.Children.Add(t); } else s.Children.Add(w);
        if (Carnet.I.Recherches.Count > 0) { var h = UI.Texte("Recherches récentes", 13, "Gris", true); h.Margin = new Thickness(9, 22, 0, 5); s.Children.Add(h); foreach (var r in Carnet.I.Recherches.Take(6)) s.Children.Add(Trace(r, () => Aller(ici, r.Url), () => { Carnet.I.Retirer(r); Choisir(ici); })); }
        var d = Carnet.I.Dernier; if (d.Count > 0 && onglets.Count == 1 && Ouvertes.Count == 1) { var b = UI.Bouton(d.Count == 1 ? "Rouvrir l'onglet de la dernière fois" : "Rouvrir les " + d.Count + " onglets de la dernière fois", () => Reprendre(d), "Second"); b.HorizontalAlignment = HorizontalAlignment.Center; b.Margin = new Thickness(0, 24, 0, 0); s.Children.Add(b); }       // chaque page ne se charge que lorsqu'on y va
      }
      page.Children.Add(new ScrollViewer { Content = s, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false });
    }
    void Reprendre(List<Lieu> d) { var vide = ici; foreach (var l in d.ToList()) { var n = Nouveau(l.Url, false); n.Titre = l.Titre; n.Nom.Text = l.Titre ?? n.Nom.Text; } Choisir(onglets[1]); Fermer(vide); }
    void Erreur(string titre, string detail, string action, Action a) { var s = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, MaxWidth = 440 }; var t = UI.Texte(titre, 18, "Texte", true); var d = UI.Texte(detail, 13, "Gris"); t.TextAlignment = d.TextAlignment = TextAlignment.Center; d.Margin = new Thickness(0, 6, 0, 16); var b = UI.Bouton(action, a, "Principal"); b.HorizontalAlignment = HorizontalAlignment.Center; foreach (var e in new UIElement[] { t, d, b }) s.Children.Add(e); page.Children.Add(s); }
    void SansMoteur() => Erreur("Il manque le moteur web", "Ce Windows n'a pas WebView2, le moteur de Microsoft. Il est gratuit et se met à jour tout seul.", "Installer", async () => { var o = ici; for (int i = page.Children.Count - 1; i >= 0; i--) page.Children.RemoveAt(i); var t = UI.Texte("Installation…", 15, "Gris"); t.HorizontalAlignment = HorizontalAlignment.Center; page.Children.Add(t); bool ok = false; try { ok = await MisesAJour.Ajouter("Microsoft.EdgeWebView2Runtime"); } catch (Exception e) { Journal.Note("moteur", e); } page.Children.Remove(t); if (ok || Moteur.Present()) Aller(o, o.Url); else Erreur("Pas réussi", "Vérifie ta connexion, puis réessaie.", "Réessayer", () => Aller(o, o.Url)); });

    // ---- Réglages ----
    void OuvrirReglages() { var d = onglets.FirstOrDefault(x => x.Reglages); if (d != null) { Choisir(d); return; } var o = ici?.Url == null && ici != null ? ici : Nouveau(null, false); o.Reglages = true; o.Nom.Text = o.Titre = "Réglages"; Choisir(o); }
    void LesReglages() {
      var c = Carnet.I; var s = new StackPanel { Width = 620, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 18, 0, 30) };
      void T(string t) { var x = UI.Texte(t, 15, "Texte", true); x.Margin = new Thickness(4, 18, 0, 8); s.Children.Add(x); } void G(params UIElement[] l) => s.Children.Add(UI.Groupe(l));
      UIElement I(string t, string d, bool v, Action<bool> f) => UI.Ligne(null, t, d, UI.Inter(v, x => { f(x); Appliquer(); }, t));
      UIElement Choix(string t, string d, (string nom, bool oui, Action a)[] l) { var p = new StackPanel { Orientation = Orientation.Horizontal }; var b = new List<Button>(); foreach (var x in l) { Button k = null; k = UI.Bouton(x.nom, () => { x.a(); Appliquer(); foreach (var y in b) y.SetResourceReference(StyleProperty, y == k ? "ToucheClaire" : "Touche"); }, x.oui ? "ToucheClaire" : "Touche"); k.Height = 30; k.Padding = new Thickness(11, 0, 11, 0); k.Margin = new Thickness(4, 0, 0, 0); System.Windows.Automation.AutomationProperties.SetName(k, t + " : " + x.nom); b.Add(k); p.Children.Add(k); } return UI.Ligne(null, t, d, p); }
      (string, bool, Action)[] Min(int v, Action<int> f, params int[] l) => l.Select(n => (n == 0 ? "Jamais" : n + " min", v == n, (Action)(() => f(n)))).ToArray();
      T("Tranquillité"); G(I("Refuser les cookies", "Clique sur « Refuser » à ta place. Sans bouton pour refuser, la question reste affichée.", c.Refuser, v => c.Refuser = v), I("Bloquer les pubs et le pistage", "Les pages se chargent aussi plus vite.", !c.PasDeFiltre, v => c.PasDeFiltre = !v), I("Protection renforcée", "Bloque plus de pistage, mais certains sites peuvent mal marcher.", c.Strict, v => c.Strict = v), I("Refuser les notifications des sites", "Ils ne te poseront plus la question.", c.SansAvis, v => c.SansAvis = v));
      T("Légèreté"); G(Choix("Endormir un onglet après", "Il ne travaille plus, sauf s'il joue du son ou télécharge.", Min(c.Dodo, n => c.Dodo = n, 1, 5, 15, 0)), Choix("Libérer sa mémoire après", "Il se recharge quand tu y reviens. Jamais si tu y as commencé un texte.", Min(c.Range, n => c.Range = n, 10, 30, 60, 0)), I("Pas de vidéo qui démarre toute seule", "Un clic suffit pour lancer. Change à la prochaine ouverture.", c.SansLecture, v => c.SansLecture = v));
      T("Général"); G(Choix("Recherche avec", null, Toiles.Chercheurs.Select(x => (x.nom, (c.Chercheur ?? Toiles.Chercheurs[0].url) == x.url, (Action)(() => c.Chercheur = x.url))).ToArray()), I("Résultats simplifiés", "Sur Google, DuckDuckGo, Bing et Qwant : sans promos, IA ni onglets peu utiles. Les annonces sont repliées, un bouton les affiche.", c.Epure, v => c.Epure = v), I("Rouvrir mes onglets au démarrage", "Chaque page ne se charge que lorsque tu y vas.", c.Reprendre, v => c.Reprendre = v), I("Proposer de garder les mots de passe", "Ils restent sur ce PC, protégés par Windows.", c.MotsDePasse, v => c.MotsDePasse = v));
      var bas = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 20, 0, 0) }; bas.Children.Add(UI.Bouton("Effacer les traces…", Effacer, "Second")); var li = UI.Bouton("Licence du moteur", () => MessageBox.Show(this, Moteur.Licence, "Microsoft WebView2")); li.Margin = new Thickness(10, 0, 0, 0); bas.Children.Add(li); s.Children.Add(bas);
      page.Children.Add(new ScrollViewer { Content = s, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false });
    }

    // ---- Propositions ----
    void Proposer(bool recent = false) { proposes = Carnet.I.Proposer(recent ? "" : champ.Text); vise = -1; Dessiner(); idees.IsOpen = proposes.Count > 0; }
    void Dessiner() { listeIdees.Children.Clear(); listeIdees.Width = Math.Max(300, ((FrameworkElement)idees.PlacementTarget).ActualWidth - 12); for (int i = 0; i < proposes.Count; i++) { var l = proposes[i]; listeIdees.Children.Add(Trace(l, () => { idees.IsOpen = false; Aller(ici, l.Url); }, () => { Carnet.I.Retirer(l); proposes.Remove(l); vise = -1; if (proposes.Count == 0) idees.IsOpen = false; else Dessiner(); }, i == vise)); } }
    /// <summary>Une recherche ou une page, avec une croix pour l'oublier.</summary>
    static Button Trace(Lieu l, Action ouvrir, Action oublier, bool vise = false, string heure = null) {
      var p = new DockPanel(); var fav = Carnet.I.Favoris.Contains(l); var ic = UI.Icone(l.Mots ? "loupe" : fav ? "etoile" : "monde", 15, "Herite"); ic.Opacity = .7; ic.Margin = new Thickness(0, 0, 10, 0); p.Children.Add(ic);
      if (!fav) { var x = new Border { Width = 24, Height = 24, Background = Brushes.Transparent, Child = UI.Icone("croix", 11, "Herite", 2), Opacity = .6, ToolTip = "Oublier" }; System.Windows.Automation.AutomationProperties.SetName(x, "Oublier"); x.PreviewMouseLeftButtonDown += (s, e) => { e.Handled = true; oublier(); }; DockPanel.SetDock(x, Dock.Right); p.Children.Add(x); }
      if (heure != null) { var h = UI.Texte(heure, 11.5, "Herite"); h.Opacity = .55; h.Margin = new Thickness(8, 0, 6, 0); DockPanel.SetDock(h, Dock.Right); p.Children.Add(h); }
      var t = new TextBlock { FontSize = 13, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center }; t.Inlines.Add(string.IsNullOrEmpty(l.Titre) ? Toiles.Court(l.Url) : l.Titre); if (!l.Mots && !string.IsNullOrEmpty(l.Titre)) { var u = new System.Windows.Documents.Run("   " + Toiles.Court(l.Url)) { FontSize = 11.5 }; t.Inlines.Add(u); t.ToolTip = l.Url; } p.Children.Add(t);
      var b = UI.Bouton(p, ouvrir, vise ? "ToucheClaire" : "Plat"); b.Height = 32; b.Focusable = false; b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.Padding = new Thickness(9, 0, 5, 0); System.Windows.Automation.AutomationProperties.SetName(b, l.Titre ?? l.Url); return b;
    }

    // ---- Historique ----
    void OuvrirHistorique() { var d = onglets.FirstOrDefault(x => x.Historique); if (d != null) { Choisir(d); return; } var o = ici != null && ici.Url == null && !ici.Reglages ? ici : Nouveau(null, false); o.Historique = true; o.Nom.Text = o.Titre = "Historique"; Choisir(o); }
    void LHistorique() {
      var s = new StackPanel { Width = 680, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 22, 0, 30) }; var q = new TextBox { BorderThickness = new Thickness(0), Background = Brushes.Transparent, FontSize = 13.5, VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(6, 0, 6, 0) }; q.SetResourceReference(ForegroundProperty, "Texte"); q.SetResourceReference(TextBoxBase.CaretBrushProperty, "Accent"); System.Windows.Automation.AutomationProperties.SetName(q, "Chercher dans l'historique");
      var ind = UI.Texte("Chercher dans l'historique", 13.5, "Gris"); ind.IsHitTestVisible = false; ind.Margin = new Thickness(9, 0, 0, 0); var g = new Grid(); g.Children.Add(ind); g.Children.Add(q); var cr = new Rainure { Height = 34, Child = g }.Arrondir(7); cr.SetResourceReference(Border.BackgroundProperty, "Champ"); s.Children.Add(cr); var l = new StackPanel(); s.Children.Add(l); int max = 100;
      void Remplir() {
        l.Children.Clear(); var m = Applis.Simplifier(q.Text).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); var t = Carnet.I.Recherches.Concat(Carnet.I.Visites).Where(x => { var k = Applis.Simplifier(x.Titre ?? "") + " " + Toiles.Court(x.Url).ToLowerInvariant(); return m.All(k.Contains); }).OrderByDescending(x => x.Vu).ToList(); DateTime? jour = null;
        foreach (var x in t.Take(max)) { if (jour != x.Vu.Date) { jour = x.Vu.Date; var n = (DateTime.Today - jour.Value).Days; var h = UI.Texte(n == 0 ? "Aujourd'hui" : n == 1 ? "Hier" : jour.Value.ToString("dddd d MMMM", new System.Globalization.CultureInfo("fr-FR")), 13, "Texte", true); h.Margin = new Thickness(9, 18, 0, 5); l.Children.Add(h); } l.Children.Add(Trace(x, () => Nouveau(x.Url, true, ici), () => { Carnet.I.Retirer(x); Remplir(); }, false, x.Vu.ToString("HH:mm"))); }
        if (t.Count == 0) { var v = UI.Texte(m.Length > 0 ? "Rien trouvé" : "Tes recherches et les sites visités apparaîtront ici.", 13, "Gris"); v.TextAlignment = TextAlignment.Center; v.Margin = new Thickness(0, 40, 0, 0); l.Children.Add(v); } else if (t.Count > max) { var b = UI.Bouton("Voir plus", () => { max += 200; Remplir(); }, "Second"); b.HorizontalAlignment = HorizontalAlignment.Center; b.Margin = new Thickness(0, 16, 0, 0); l.Children.Add(b); }
      }
      q.TextChanged += (a, e) => { ind.Visibility = q.Text == "" ? Visibility.Visible : Visibility.Hidden; max = 100; Remplir(); }; Remplir(); page.Children.Add(new ScrollViewer { Content = s, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }); Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => q.Focus()));
    }

    // ---- Menus ----
    static bool Filtre(string url) => !Carnet.I.PasDeFiltre && !Carnet.I.SansFiltre.Contains(Toiles.Hote(url));
    void Favori() { var o = ici; if (o?.Url == null) return; var f = Carnet.I.Favoris; if (f.RemoveAll(x => x.Url == o.Url) == 0) f.Add(new Lieu { Url = o.Url, Titre = o.Titre }); Carnet.I.Ecrire(); Etat(); }
    void Deplier(ContextMenu m, UIElement sous) { m.PlacementTarget = sous; m.Placement = PlacementMode.Bottom; m.IsOpen = true; }
    void MenuFiltre() {
      var m = new ContextMenu(); var h = Toiles.Hote(ici?.Url); var c = Carnet.I; m.Items.Add(UI.Entree(ici?.Coupes > 0 ? ici.Coupes + " demande" + (ici.Coupes > 1 ? "s" : "") + " de pub ou de pistage bloquée" + (ici.Coupes > 1 ? "s" : "") : "Rien de bloqué sur cette page", () => { }, null, false)); m.Items.Add(new Separator());
      if (h != "") { var s = UI.Entree("Protéger sur " + h, () => { if (!c.SansFiltre.Remove(h)) c.SansFiltre.Add(h); Appliquer(); Recharger(); }); s.IsChecked = !c.SansFiltre.Contains(h); s.IsEnabled = !c.PasDeFiltre; m.Items.Add(s); } var t = UI.Entree("Bloquer pubs et pistage partout", () => { c.PasDeFiltre = !c.PasDeFiltre; Appliquer(); Recharger(); }); t.IsChecked = !c.PasDeFiltre; m.Items.Add(t); var k = UI.Entree("Refuser les cookies", () => { c.Refuser = !c.Refuser; Appliquer(); Recharger(); }); k.IsChecked = c.Refuser; m.Items.Add(k); Deplier(m, filtre);
    }
    void MenuOnglet(Onglet o) { var m = new ContextMenu(); m.Items.Add(UI.Entree("Recharger", () => { Choisir(o); Recharger(); }, "F5", o.Url != null)); m.Items.Add(UI.Entree("Dupliquer", () => Nouveau(o.Url, true, o), null, o.Url != null)); var g = UI.Entree("Ne jamais endormir", () => o.Garder = !o.Garder); g.IsChecked = o.Garder; m.Items.Add(g); m.Items.Add(new Separator()); m.Items.Add(UI.Entree("Fermer", () => Fermer(o), "Ctrl+W")); m.Items.Add(UI.Entree("Fermer les autres", () => { Choisir(o); foreach (var x in onglets.Where(x => x != o).ToList()) Fermer(x); }, null, onglets.Count > 1)); m.Placement = PlacementMode.MousePoint; m.IsOpen = true; }
    void Menu() {
      var m = new ContextMenu(); var c = ici?.Vue?.CoreWebView2; void A(string t, Action a, string k = null, bool ok = true) => m.Items.Add(UI.Entree(t, a, k, ok));
      A("Nouvel onglet", () => Nouveau(null), "Ctrl+T"); A("Nouvelle fenêtre", () => Programme.OuvrirNavigateur(null, true), "Ctrl+N"); A("Nouvelle fenêtre privée", () => Programme.OuvrirNavigateur(null, true, true), "Ctrl+Maj+N"); A("Rouvrir l'onglet fermé", Rouvrir, "Ctrl+Maj+T", fermes.Count > 0); m.Items.Add(new Separator());
      A("Historique", OuvrirHistorique, "Ctrl+H"); A("Téléchargements", () => c.OpenDefaultDownloadDialog(), "Ctrl+J", c != null); A("Imprimer…", () => c.ShowPrintUI(), "Ctrl+P", c != null); A("Ouvrir dans le navigateur de Windows", () => Applis.Lancer(ici.Url), null, ici?.Adresse.StartsWith("http") == true); m.Items.Add(new Separator());
      A("Réglages", OuvrirReglages, "Ctrl+,"); Deplier(m, (UIElement)outils.Children[3]);
    }
    async void Effacer() {
      if (MessageBox.Show(this, "Effacer l'historique, les recherches, les cookies et les fichiers gardés par les sites ?\nTu devras te reconnecter à tes comptes. Les favoris et les mots de passe restent.", "Navigateur", MessageBoxButton.OKCancel, MessageBoxImage.Warning, MessageBoxResult.Cancel) != MessageBoxResult.OK) return;
      Carnet.I.Visites.Clear(); Carnet.I.Recherches.Clear(); Carnet.I.Dernier.Clear(); fermes.Clear(); Carnet.I.Ecrire(); File.Delete(Path.Combine(Moteur.Dossier, "carnet.json.avant")); var c = onglets.Select(o => o.Vue?.CoreWebView2).FirstOrDefault(x => x != null);
      if (c == null) { var d = Path.Combine(Moteur.Dossier, "Donnees"); MessageBox.Show(this, Directory.Exists(d) ? "Historique effacé. Pour les cookies, ouvre d'abord un site, puis recommence." : "C'est fait.", "Navigateur"); return; }
      try { await c.Profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.AllSite | CoreWebView2BrowsingDataKinds.DiskCache | CoreWebView2BrowsingDataKinds.BrowsingHistory | CoreWebView2BrowsingDataKinds.DownloadHistory); MessageBox.Show(this, "C'est fait.", "Navigateur"); } catch (Exception e) { Journal.Note("effacer", e); MessageBox.Show(this, "Pas réussi : " + e.Message, "Navigateur"); }
    }
    void Rouvrir() { if (fermes.Count > 0) Nouveau(fermes.Pop()); }

    void Raccourcis(object s, KeyEventArgs e) {
      var k = e.Key == Key.System ? e.SystemKey : e.Key; var m = Keyboard.Modifiers; bool c = m == ModifierKeys.Control, cm = m == (ModifierKeys.Control | ModifierKeys.Shift); e.Handled = true; int i = onglets.IndexOf(ici), n = onglets.Count;
      if (c && k == Key.T) Nouveau(null); else if (c && (k == Key.W || k == Key.F4)) Fermer(ici); else if (cm && k == Key.T) Rouvrir(); else if (c && k == Key.N) Programme.OuvrirNavigateur(null, true); else if (cm && k == Key.N) Programme.OuvrirNavigateur(null, true, true); else if (c && k == Key.L || m == ModifierKeys.Alt && k == Key.D || k == Key.F6) { champ.Focus(); champ.SelectAll(); } else if (c && k == Key.D) Favori(); else if (c && k == Key.OemComma) OuvrirReglages(); else if (c && k == Key.H) OuvrirHistorique();
      else if (c && k == Key.Tab) Choisir(onglets[(i + 1) % n]); else if (cm && k == Key.Tab) Choisir(onglets[(i + n - 1) % n]); else if (c && k >= Key.D1 && k <= Key.D9) Choisir(onglets[k == Key.D9 ? n - 1 : Math.Min(n - 1, k - Key.D1)]); else if (k == Key.F5 && m == 0) Recharger(); else if (m == ModifierKeys.Alt && k == Key.Left && arriere.IsEnabled) ici.Vue.GoBack(); else if (m == ModifierKeys.Alt && k == Key.Right && avant.IsEnabled) ici.Vue.GoForward(); else e.Handled = false;
    }

    // ---- Plein écran et fenêtre agrandie ----
    bool plein; WindowState dAvant;
    void Plein(bool oui) {
      if (oui == plein) return; plein = oui; haut.Visibility = outils.Visibility = oui ? Visibility.Collapsed : Visibility.Visible;
      if (oui) { dAvant = WindowState; WindowState = WindowState.Normal; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; WindowState = WindowState.Maximized; } else { ResizeMode = ResizeMode.CanResize; WindowStyle = WindowStyle.SingleBorderWindow; WindowState = dAvant; } Ajuster();
    }
    /// <summary>Agrandie, Windows fait déborder la fenêtre de l'écran : on rentre ce qui dépasse, pour ne pas couper la page.</summary>
    void Ajuster() {
      cadre.Margin = plein ? new Thickness(0) : WindowState == WindowState.Maximized ? new Thickness(0) : new Thickness(5, 0, 5, 5); if (WindowState != WindowState.Maximized) { tout.Margin = new Thickness(0); return; }
      Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => { if (WindowState != WindowState.Maximized) return; var h = UI.Poignee(this); var i = new Natif.MONITORINFO { cbSize = Marshal.SizeOf(typeof(Natif.MONITORINFO)) }; if (!Natif.GetWindowRect(h, out var r) || !Natif.GetMonitorInfo(Natif.MonitorFromWindow(h, 2), ref i)) return; var z = plein ? i.rcMonitor : i.rcWork; double k = VisualTreeHelper.GetDpi(this).DpiScaleX; tout.Margin = new Thickness(Math.Max(0, z.Left - r.Left) / k, Math.Max(0, z.Top - r.Top) / k, Math.Max(0, r.Right - z.Right) / k, Math.Max(0, r.Bottom - z.Bottom) / k); }));
    }
  }
}
