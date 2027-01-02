using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Limpide {
  /// <summary>La toute première fois : quatre petites pages pour mettre Limpide à son goût, puis le bureau s'installe.</summary>
  sealed class Depart : Window {
    public static Depart Une; readonly ContentControl place = new ContentControl { Focusable = false }; readonly StackPanel points = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center }; readonly Button avant, apres; int ici; readonly bool premiere; bool fini;
    /// <summary>Au premier lancement, et seulement là. Les essais automatiques le demandent exprès.</summary>
    public static bool Voulu => Programme.Seul == null && !Config.I.Accueilli && !Config.I.BureauActif && !Aspiration.Essai;
    public static void Montrer() { if (Une == null) new Depart().Show(); Une.Activate(); Natif.SetForegroundWindow(UI.Poignee(Une)); }

    Depart() {
      Une = this; premiere = !Config.I.BureauActif; Title = "Bienvenue dans Limpide"; Width = 820; Height = Math.Min(620, SystemParameters.WorkArea.Height - 24); WindowStartupLocation = WindowStartupLocation.CenterScreen; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.CanMinimize; FontFamily = UI.Police; FontSize = 13; UseLayoutRounding = true; Icon = Programme.Logo;
      SetResourceReference(BackgroundProperty, "Fond"); SetResourceReference(ForegroundProperty, "Texte"); UI.Coins(this);
      Closed += (s, e) => { Une = null; if (!fini) { Config.I.Accueilli = true; Config.I.Ecrire(); if (premiere) Programme.OuvrirParametres(); } if (!fini || !premiere) Programme.FichiersFermes(); Memoire.Alleger(); };
      MouseLeftButtonDown += (s, e) => { if (e.ButtonState == MouseButtonState.Pressed) try { DragMove(); } catch (InvalidOperationException) { } };
      var g = new Grid(); g.Children.Add(Toile.Fondue(1, 0, .7, 1.4, .9)); var d = new DockPanel { Margin = new Thickness(36, 24, 36, 24) }; g.Children.Add(d); Content = g;
      var bas = new DockPanel { Margin = new Thickness(0, 18, 0, 0) }; DockPanel.SetDock(bas, Dock.Bottom); d.Children.Add(bas); apres = UI.Bouton("Continuer", Suite, "Principal"); apres.MinWidth = 130; apres.IsDefault = true; DockPanel.SetDock(apres, Dock.Right); bas.Children.Add(apres); avant = UI.Bouton("Retour", () => Aller(ici - 1), "Second"); avant.Margin = new Thickness(0, 0, 8, 0); DockPanel.SetDock(avant, Dock.Right); bas.Children.Add(avant); bas.Children.Add(points);
      var haut = new DockPanel(); DockPanel.SetDock(haut, Dock.Top); var fermer = UI.Bouton(UI.Icone("croix", 14, "Herite"), Close, "Nav"); fermer.Width = fermer.Height = 30; fermer.Padding = new Thickness(0); fermer.HorizontalAlignment = HorizontalAlignment.Right; System.Windows.Automation.AutomationProperties.SetName(fermer, "Plus tard"); fermer.ToolTip = "Plus tard"; haut.Children.Add(fermer); d.Children.Add(haut); d.Children.Add(Glisse.Poser(new ScrollViewer { Content = place, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false })); Aller(0);
    }
    void Suite() { if (ici < 3) { Aller(ici + 1); return; } fini = true; Config.I.Accueilli = true; Config.I.Ecrire(); Close(); if (premiere) Programme.Activer(); }
    void Aller(int n) {
      ici = Math.Max(0, Math.Min(3, n)); avant.Visibility = ici > 0 ? Visibility.Visible : Visibility.Collapsed; apres.Content = ici < 3 ? "Continuer" : premiere ? "C'est parti" : "Terminé"; System.Windows.Automation.AutomationProperties.SetName(apres, (string)apres.Content);
      points.Children.Clear(); for (int i = 0; i < 4; i++) { var p = new Border { Width = i == ici ? 22 : 8, Height = 8, CornerRadius = new CornerRadius(4), Margin = new Thickness(0, 0, 6, 0) }; p.SetResourceReference(Border.BackgroundProperty, i == ici ? "Accent" : "Eteint"); points.Children.Add(p); }
      var s = new StackPanel { Margin = new Thickness(0, 0, 10, 0) }; place.Content = s; if (ici == 0) Bonjour(s); else if (ici == 1) LeStyle(s); else if (ici == 2) LaBarre(s); else LesChoix(s);
    }
    static void Titre(StackPanel s, string t, string d) { var x = UI.Texte(t, 30, "Texte", true); x.FontFamily = UI.Titres; s.Children.Add(x); var y = UI.Texte(d, 14, "Gris"); y.Margin = new Thickness(0, 6, 0, 20); s.Children.Add(y); }

    void Bonjour(StackPanel s) {
      s.Children.Add(new Image { Source = Programme.Logo, Width = 96, Height = 96, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(-4, 4, 0, 14) }); Titre(s, "Bienvenue dans Limpide", "Quelques choix, et ton PC est à ton goût. Tout pourra se changer plus tard dans les Paramètres.");
      var g = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2, Margin = new Thickness(-5, 0, -5, 0) }; foreach (var (ic, t, d) in new[] { ("dock", "Un bureau plus simple", "Une barre en haut, un Dock en bas."), ("loupe", "Tout retrouver", "Alt + Espace cherche partout."), ("recopie", "Ton téléphone sur le PC", "iPhone ou Android."), ("retour", "Rien de définitif", "Tu reviens à Windows en un clic.") }) { var x = new DockPanel(); x.Children.Add(new Pastille(ic, 40) { Margin = new Thickness(0, 0, 13, 0) }); var m = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; m.Children.Add(UI.Texte(t, 14, "Texte", true)); var e = UI.Texte(d, 12.5, "Gris"); e.Margin = new Thickness(0, 2, 0, 0); m.Children.Add(e); x.Children.Add(m); var c = UI.Carte(x, 14); c.Margin = new Thickness(5); g.Children.Add(c); } s.Children.Add(g);
    }
    void LeStyle(StackPanel s) {
      Titre(s, "Choisis tes couleurs", "Clique pour essayer, ça change tout de suite."); var g = new WrapPanel { Margin = new Thickness(-5, 0, -5, 10) };
      foreach (var t in Theme.Tous) {
        var c = new StackPanel(); var r = new Grid { Height = 54 }; var b0 = new Border { CornerRadius = new CornerRadius(9), Background = Theme.Uni(t.Couleurs["Fond"]) }; r.Children.Add(b0); var bl = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; foreach (var k in new[] { "Accent", "Carte", "Texte" }) bl.Children.Add(new System.Windows.Shapes.Ellipse { Width = 20, Height = 20, Margin = new Thickness(3), Fill = Theme.Uni(t.Couleurs[k]) }); r.Children.Add(bl); c.Children.Add(r); var n = UI.Texte(t.Nom, 12.5, "Texte", t == Theme.Actuel); n.HorizontalAlignment = HorizontalAlignment.Center; n.Margin = new Thickness(0, 7, 0, 0); c.Children.Add(n);
        var b = UI.Bouton(c, () => { Config.I.Theme = t.Id; Config.I.Ecrire(); Theme.Appliquer(t.Id); var y = ((ScrollViewer)place.Parent).VerticalOffset; Aller(1); ((ScrollViewer)place.Parent).UpdateLayout(); ((ScrollViewer)place.Parent).ScrollToVerticalOffset(y); }, t == Theme.Actuel ? "ToucheClaire" : "Nav"); b.Width = 134; b.Height = 116; b.Padding = new Thickness(9, 7, 9, 7); b.Margin = new Thickness(4); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; System.Windows.Automation.AutomationProperties.SetName(b, "Thème " + t.Nom); if (t == Theme.Actuel) n.SetResourceReference(TextBlock.ForegroundProperty, "SurAccent"); g.Children.Add(b);
      } s.Children.Add(g);
      s.Children.Add(UI.Groupe(new UIElement[] { UI.Ligne(new Pastille("lune", 30), "Mode sombre", "Pour Windows et ses applis.", UI.Inter(Reglage.Sombre, v => Programme.Sombre(v), "Mode sombre")), UI.Ligne(new Pastille("palette", 30), "Icônes en couleur", null, UI.Inter(Config.I.Couleurs, v => { Config.I.Couleurs = v; Config.I.Ecrire(); }, "Icônes en couleur")) }));
    }
    void LaBarre(StackPanel s) {
      Titre(s, "La barre et le Dock", "La barre est en haut, le Dock en bas."); var c = Config.I; var tr = UI.Curseur(0, 100, c.BarreClaire, v => { c.BarreClaire = Math.Round(v); c.Ecrire(); Programme.BarresClaires(); }, "Transparence de la barre"); tr.Width = 200; var ta = UI.Curseur(44, 88, c.TailleDock, v => { c.TailleDock = Math.Round(v); c.Ecrire(); Programme.ChaqueDock(d => d.Placer()); }, "Taille du Dock"); ta.Width = 200;
      s.Children.Add(UI.Groupe(new UIElement[] { UI.Ligne(new Pastille("nuage", 30), "Transparence de la barre", "À droite, on ne voit plus que les boutons.", tr), UI.Ligne(new Pastille("dock", 30), "Taille du Dock", null, ta), UI.Ligne(new Pastille("cacher", 30), "Cacher le Dock tout seul", "Il revient quand la souris touche le bas de l'écran.", UI.Inter(c.DockAuto, v => { c.DockAuto = v; c.Ecrire(); Programme.ChaqueDock(d => d.Placer()); }, "Cacher le Dock tout seul")) }));
    }
    void LesChoix(StackPanel s) {
      Titre(s, "Ce que tu veux utiliser", "Ce qui est coupé ne consomme rien."); var l = new List<UIElement> { UI.Ligne(new Pastille("pouvoir", 30), "Ouvrir Limpide avec le PC", null, UI.Inter(premiere || Demarrage.Limpide, v => { demarrer = v; if (!premiere) Demarrage.Limpide = v; }, "Ouvrir Limpide avec le PC")) };
      foreach (var id in new[] { "Navigateur", "Fichiers", "Captures", "Agenda", "Envoi", "Magasin" }) { var f = Fonctions.ParId(id); if (f != null) l.Add(UI.Ligne(new Pastille(f.Ic, 30), f.Nom, f.Detail, UI.Inter(Fonctions.Active(id), v => Fonctions.Mettre(f, v), f.Nom))); } s.Children.Add(UI.Groupe(l));
    }
    static bool demarrer = true;
    /// <summary>Le choix fait ici, appliqué au moment de l'installation.</summary>
    public static bool AuDemarrage => demarrer;
  }
}
