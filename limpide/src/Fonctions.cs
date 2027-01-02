using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;

namespace Limpide {
  /// <summary>Ce que Limpide sait faire, avec un interrupteur pour chaque chose. Une fonction coupée ne tourne pas et n'apparaît nulle part.</summary>
  class Fonction { public string Id, Nom, Detail, Mots = "", Ic, Groupe; public Func<string, Atelier> Creer; public Action Ouvrir; public Func<string, bool> Direct; public Func<bool> Lire; public Action<bool> Mettre; }

  static class Fonctions {
    static Fonction A(string id, string nom, string ic, string detail, string mots, Func<string, Atelier> creer = null, Action ouvrir = null, Func<string, bool> direct = null) => new Fonction { Id = id, Nom = nom, Ic = ic, Detail = detail, Mots = mots, Groupe = "Applis", Creer = creer, Ouvrir = ouvrir, Direct = direct };
    static Fonction G(string nom, string detail, Func<Config, bool> lire, Action<Config, bool> mettre) => new Fonction { Id = nom, Nom = nom, Detail = detail, Groupe = "Bureau", Lire = () => lire(Config.I), Mettre = v => { mettre(Config.I, v); Config.I.Ecrire(); Gestes.Regler(); Programme.ChaqueDock(d => d.Relire()); } };
    public static readonly Fonction[] Toutes = {
      A("Envoi", "Envoi", "envoi", "Photos, fichiers et textes entre ton téléphone (iPhone ou Android) et ce PC.", "telephone iphone android airdrop partager photo fichier qr", q => new Envoi(q)),
      A("Captures", "Captures", "capture", "Photo ou vidéo de l'écran, annotations, et copie du texte d'une image.", "capture ecran screenshot texte image ocr video enregistrer", q => new Captures(q), direct: Captures.Direct),
      A("Agenda", "Agenda", "agenda", "Notes, rappels et calendrier, gardés sur ce PC.", "note rappel calendrier rendez-vous agenda memo", q => new Agenda(q)),
      A("Apercu", "Aperçu", "signer", "Annoter, signer, assembler et convertir des PDF et des images.", "apercu pdf signer signature annoter assembler fusionner convertir recadrer image", q => new Visionneuse(q)),
      A("Sauvegarde", "Sauvegarde", "sauvegarde", "Une copie de tes dossiers sur un disque externe, avec les anciennes versions.", "sauvegarde sauvegarder copie time machine disque externe version perdu", q => new Sauvegarde(q)),
      A("Piles", "Piles", "piles", "Le bureau rangé par type de fichier.", "piles ranger bureau trier fichiers", q => new Piles(q)),
      A("Concentration", "Concentration", "concentration", "Couper les notifications au travail, en jeu ou la nuit.", "concentration ne pas deranger notifications calme travail nuit silence", q => new Concentration(q)),
      A("Raccourcis", "Raccourcis", "raccourcis", "Plusieurs actions en un clic.", "raccourcis automatiser actions enchainer", q => new LesRaccourcis(q), direct: Chaines.Direct),
      A("Magasin", "Magasin", "magasin", "Trouver une appli dans le Microsoft Store et sur GitHub.", "magasin store installer telecharger logiciel application github boutique", q => new Magasin(q)),
      A("Fichiers", "Fichiers", "dossier", "L'explorateur léger de Limpide.", "", null, () => Programme.OuvrirFichiers()),
      A("Navigateur", "Navigateur", "navigateur", "Le navigateur qui bloque pubs et pistage.", "", null, () => Programme.OuvrirNavigateur()),
      A("Meteo", "Météo", "eclaircie", "Le temps qu'il fait et les prévisions.", "", null, () => Programme.OuvrirMeteo()),
      A("Taches", "Tâches", "taches", "Voir ce qui ralentit et l'arrêter, même quand le PC rame. Ctrl + Maj + Échap.", "gestionnaire taches processus lent rame bloque forcer quitter processeur memoire", null, Taches.Ouvrir),
      A("Parametres", "Paramètres", "reglages", "Tous les réglages de Windows au même endroit.", "", null, () => Programme.OuvrirParametres()),
      A("Entretien", "Entretien", "sante", "Trouver et réparer les problèmes, alléger, nettoyer.", "", null, () => Programme.OuvrirPrincipal("Problèmes")),
      A("Recopie", "Recopie", "recopie", "L'écran du téléphone sur ce PC, Android ou iPhone.", "", null, () => Programme.OuvrirPrincipal("Recopie")),
      new Fonction { Id = "Applis de Windows habillées", Nom = "Applis de Windows habillées", Detail = "Elles prennent les icônes et les couleurs de Limpide. Rien n'est modifié dans Windows.", Groupe = "Bureau", Lire = () => Config.I.Deguiser, Mettre = Deguise.Regler },
      new Fonction { Id = "Centre de notifications", Nom = "Centre de notifications", Detail = "Un clic sur l'heure : tes notifications et le mois. Coupé, celui de Windows s'ouvre.", Groupe = "Bureau", Lire = () => Config.I.CentreNotifs, Mettre = v => { Config.I.CentreNotifs = v; Config.I.Ecrire(); Programme.Veilleurs(); } },
      new Fonction { Id = "Petites icônes", Nom = "Petites icônes", Detail = "Discord, VPN, antivirus : dans la barre du haut. Coupé, la flèche montre la barre de Windows.", Groupe = "Bureau", Lire = () => Config.I.PetitesIcones, Mettre = v => { Config.I.PetitesIcones = v; Config.I.Ecrire(); Programme.Veilleurs(); Programme.RangerBarre(); } },
      G("Aperçu avec Espace", "Voir un fichier sans l'ouvrir.", c => c.Apercu, (c, v) => c.Apercu = v), G("Accents par appui long", "Garde une lettre enfoncée pour choisir é, è, ê.", c => c.Accents, (c, v) => c.Accents = v), G("Déplacer avec Alt", "Alt + glisser, n'importe où dans une fenêtre.", c => c.AltGlisser, (c, v) => c.AltGlisser = v),
      G("Coins de l'écran", "La souris dans un coin montre les fenêtres ou le bureau.", c => c.LesCoins.Any(x => x != "rien"), (c, v) => c.Coins = v ? "rien,rien,fenetres,bureau" : "rien,rien,rien,rien"), G("Fenêtres aspirées dans le Dock", "Une fenêtre réduite plonge dans sa touche.", c => c.Aspirer, (c, v) => c.Aspirer = v),
      G("Miniatures dans le Dock", "Les fenêtres réduites restent visibles en petit.", c => c.Miniatures, (c, v) => c.Miniatures = v), G("Effet de loupe", "Les icônes du Dock grossissent sous la souris.", c => c.Loupe, (c, v) => c.Loupe = v),
    };
    public static Fonction ParId(string id) => Toutes.FirstOrDefault(f => f.Id == id);
    /// <summary>Une appli ouverte par son propre .exe marche toujours : on l'a voulue.</summary>
    public static bool Active(string id) { var f = ParId(id); return f == null || (f.Lire != null ? f.Lire() : Programme.Seul == id || !Config.I.Coupees.Contains(id)); }
    public static void Mettre(Fonction f, bool oui) {
      if (f.Mettre != null) { f.Mettre(oui); return; } var c = Config.I; c.Coupees.RemoveAll(x => x == f.Id); if (!oui) c.Coupees.Add(f.Id); var d = f.Id == "Fichiers" ? ":fichiers" : f.Id == "Navigateur" ? ":navigateur" : null;
      if (f.Id == "Fichiers") c.NosFichiers = oui; if (d != null && c.Dock != null) { c.Dock.Remove(d); if (oui) c.Dock.Insert(0, d); } c.Ecrire(); if (!oui && f.Id == "Concentration" && Calme.E.Actif != null) Calme.Mettre(null); if (!oui) Ouvertes.Where(w => w.Id == f.Id).ToList().ForEach(w => w.Close()); Gestes.Regler(); Programme.ChaqueDock(d => d.Relire()); Programme.RangerBarre(); Programme.Veilleurs();
    }

    // ---- Les fenêtres des petites applis ----
    public static readonly List<Atelier> Ouvertes = new List<Atelier>();
    public static void Ouvrir(string id, string quoi = null) {
      var f = ParId(id); if (f?.Creer == null) { f?.Ouvrir?.Invoke(); return; } var w = Ouvertes.FirstOrDefault(x => x.Id == id); if (w == null && Programme.Seul == null && Programme.DemanderSeul(id, quoi)) return;
      if (w == null || !string.IsNullOrEmpty(quoi)) if (f.Direct != null && f.Direct(quoi)) return; if (w == null) { w = f.Creer(quoi); w.Id = id; Ouvertes.Add(w); w.Closed += (s, e) => { Ouvertes.Remove(w); Programme.FichiersFermes(); Memoire.Alleger(); }; Places.Suivre(w, Disposition.DockId(id)); w.Show(); } else if (!string.IsNullOrWhiteSpace(quoi)) w.Recevoir(quoi);
      if (w.WindowState == WindowState.Minimized) w.WindowState = WindowState.Normal; if (!w.IsVisible) w.Show(); Fenetres.Activer(UI.Poignee(w));
    }
    public static void Page(StackPanel s) {
      foreach (var g in Toutes.GroupBy(f => f.Groupe)) { var t = UI.Texte(g.Key == "Applis" ? "Applis" : "Bureau et gestes", 14, "Texte", true); t.Margin = new Thickness(2, 12, 0, 9); s.Children.Add(t); s.Children.Add(UI.Groupe(g.Select(f => (UIElement)UI.Ligne(f.Ic == null ? null : new Pastille(f.Ic, 30), f.Nom, f.Detail, UI.Inter(Active(f.Id), v => Mettre(f, v), f.Nom))))); }
    }
  }

  /// <summary>La base de nos petites applis : même fenêtre, mêmes boutons, même barre en haut.</summary>
  abstract class Atelier : Window {
    public string Id; protected readonly DockPanel Haut = new DockPanel { LastChildFill = false, Height = 48, Margin = new Thickness(14, 6, 12, 0) }; readonly DockPanel tout = new DockPanel(); readonly Grid racine = new Grid();
    protected Atelier(string titre, double l, double h) {
      Title = titre; Width = l; Height = Math.Min(h, SystemParameters.WorkArea.Height - 24); MinWidth = Math.Min(l, 420); MinHeight = 360; WindowStartupLocation = WindowStartupLocation.CenterScreen; FontFamily = UI.Police; FontSize = 13; UseLayoutRounding = true; Icon = Programme.Logo; WindowStyle = WindowStyle.None; SetResourceReference(BackgroundProperty, "Fond"); SetResourceReference(ForegroundProperty, "Texte");
      WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 50, CornerRadius = new CornerRadius(0), GlassFrameThickness = new Thickness(0, 0, 0, 1), ResizeBorderThickness = new Thickness(6), UseAeroCaptionButtons = false }); UI.Coins(this);
      foreach (var b in Principal.Feux(this)) Haut.Children.Add(b); if (Programme.Seul != null) { var p = Theme.Petit(); DockPanel.SetDock(p, Dock.Right); Haut.Children.Add(p); } DockPanel.SetDock(Haut, Dock.Top); tout.Children.Add(Haut); racine.Children.Add(Toile.Fondue(1, 0, .5, 1.25, .55)); racine.Children.Add(tout); Content = racine;
      UI.Borner(this); StateChanged += (s, e) => { racine.Margin = new Thickness(WindowState == WindowState.Maximized ? 7 : 0); if (WindowState == WindowState.Minimized) Memoire.Alleger(); }; PreviewKeyDown += (s, e) => { if (e.Key == Key.W && Keyboard.Modifiers == ModifierKeys.Control) { e.Handled = true; Close(); } };
    }
    UIElement corps; protected void Corps(UIElement c) { if (corps != null) tout.Children.Remove(corps); corps = c; tout.Children.Add(c); }
    public virtual void Recevoir(string quoi) { }
    /// <summary>Un bouton dans la barre du haut.</summary>
    protected Button EnHaut(object contenu, string nom, Action a, string style = "Touche", bool droite = false) { var b = UI.Bouton(contenu is string s && Dessin(s) ? UI.Icone(s, 17, "Herite") : contenu, a, style); b.Height = 32; if (contenu is string t && Dessin(t)) { b.Width = 32; b.Padding = new Thickness(0); } b.Margin = droite ? new Thickness(4, 0, 0, 0) : new Thickness(4, 0, 0, 0); b.ToolTip = nom; b.Focusable = false; System.Windows.Automation.AutomationProperties.SetName(b, nom); WindowChrome.SetIsHitTestVisibleInChrome(b, true); if (droite) DockPanel.SetDock(b, Dock.Right); Haut.Children.Add(b); return b; }
    static bool Dessin(string n) => UI.Existe(n);
    public static TextBox Champ(string indice, out FrameworkElement cadre, double h = 34, bool lignes = false) {
      var t = new TextBox { BorderThickness = new Thickness(0), Background = Brushes.Transparent, FontSize = 13.5, VerticalContentAlignment = lignes ? VerticalAlignment.Top : VerticalAlignment.Center, Padding = new Thickness(8, lignes ? 8 : 0, 8, lignes ? 8 : 0), AcceptsReturn = lignes, TextWrapping = lignes ? TextWrapping.Wrap : TextWrapping.NoWrap, VerticalScrollBarVisibility = lignes ? ScrollBarVisibility.Auto : ScrollBarVisibility.Hidden }; t.SetResourceReference(ForegroundProperty, "Texte"); t.SetResourceReference(System.Windows.Controls.Primitives.TextBoxBase.CaretBrushProperty, "Accent"); System.Windows.Automation.AutomationProperties.SetName(t, indice);
      var i = UI.Texte(indice, 13.5, "Gris"); i.IsHitTestVisible = false; i.Margin = new Thickness(11, lignes ? 9 : 0, 8, 0); if (lignes) i.VerticalAlignment = VerticalAlignment.Top; t.TextChanged += (s, e) => i.Visibility = t.Text == "" ? Visibility.Visible : Visibility.Hidden; var g = new Grid(); g.Children.Add(i); g.Children.Add(t); var r = new Rainure { Child = g }.Arrondir(7); if (!double.IsNaN(h)) r.Height = h; r.SetResourceReference(Border.BackgroundProperty, "Champ"); cadre = r; return t;
    }
    public static TextBlock Rubrique(string t, double haut = 18) { var x = UI.Texte(t, 14, "Texte", true); x.Margin = new Thickness(2, haut, 0, 9); return x; }
  }
}
