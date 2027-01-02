using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace Limpide {
  /// <summary>
  /// Les applis livrées avec Windows prennent l'allure de Limpide : nos dessins à la place de leurs icônes, et la barre de titre aux couleurs du thème.
  /// Aucun fichier de Windows n'est touché : tout revient dès qu'on coupe l'option ou qu'on quitte Limpide.
  /// </summary>
  static class Deguise {
    // Un morceau de l'identifiant du Store, ou un programme de Windows
    static readonly (string quoi, string dessin)[] Connues = {
      ("Microsoft.Windows.Explorer", "dossier"), ("windows.immersivecontrolpanel", "reglages"), ("Microsoft.Windows.ControlPanel", "reglages"), ("Microsoft.WindowsCalculator", "calcul"), ("win32calc.exe", "calcul"), ("calc.exe", "calcul"), ("Microsoft.WindowsNotepad", "note"), ("notepad.exe", "note"), ("wordpad.exe", "note"), ("Microsoft.MicrosoftStickyNotes", "note"), ("Microsoft.Paint", "pinceau"), ("Microsoft.MSPaint", "pinceau"), ("mspaint.exe", "pinceau"),
      ("Microsoft.Windows.Photos", "image"), ("Microsoft.WindowsStore", "magasin"), ("Microsoft.WindowsCamera", "camera"), ("Microsoft.WindowsAlarms", "horloge"), ("Microsoft.WindowsSoundRecorder", "micro"), ("Microsoft.ScreenSketch", "capture"), ("SnippingTool.exe", "capture"), ("Microsoft.ZuneMusic", "musique"), ("Microsoft.ZuneVideo", "film"), ("wmplayer.exe", "film"), ("Microsoft.Media", "film"), ("microsoft.windowscommunicationsapps", "courrier"), ("Microsoft.OutlookForWindows", "courrier"), ("Microsoft.People", "main"), ("Microsoft.BingWeather", "eclaircie"), ("Microsoft.BingNews", "livre"), ("Microsoft.WindowsMaps", "monde"),
      ("Microsoft.WindowsTerminal", "terminal"), ("cmd.exe", "terminal"), ("powershell.exe", "terminal"), ("powershell_ise.exe", "terminal"), ("Taskmgr.exe", "sante"), ("Microsoft.SecHealthUI", "bouclier"), ("Microsoft.Windows.SecHealthUI", "bouclier"), ("Microsoft.XboxApp", "manette"), ("Microsoft.GamingApp", "manette"), ("Microsoft.XboxGamingOverlay", "manette"), ("Microsoft.GetHelp", "main"), ("MicrosoftCorporationII.QuickAssist", "main"), ("Microsoft.Getstarted", "etoile"), ("Microsoft.Todos", "agenda"), ("mstsc.exe", "ecran"), ("regedit.exe", "cle"), ("charmap.exe", "texte"), ("magnify.exe", "loupe"), ("osk.exe", "texte"), ("narrator.exe", "son"), ("cleanmgr.exe", "balai"), ("dfrgui.exe", "disque"), ("msinfo32.exe", "disque"), ("msconfig.exe", "reglages"), ("resmon.exe", "sante"), ("perfmon.exe", "sante"), ("perfmon.msc", "sante"), ("eventvwr.exe", "livre"), ("eventvwr.msc", "livre"), ("services.msc", "reglages"), ("taskschd.msc", "horloge"), ("compmgmt.msc", "disque"), ("control.exe", "reglages"), ("RecoveryDrive.exe", "sauvegarde"), ("odbcad32.exe", "disque"), ("WFS.exe", "fichier"), ("wf.msc", "bouclier"), ("printmanagement.msc", "fichier"), ("iscsicpl.exe", "disque"), ("psr.exe", "capture"), ("explorer.exe", "dossier") };
    static readonly string WIN = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
    static bool DeWindows(string exe) => !string.IsNullOrEmpty(exe) && (exe.StartsWith(WIN + "\\", StringComparison.OrdinalIgnoreCase) || exe.IndexOf(@"\WindowsApps\Microsoft", StringComparison.OrdinalIgnoreCase) >= 0);

    /// <summary>Le dessin qui remplace l'icône d'une appli de Windows, ou rien si elle garde la sienne.</summary>
    public static string Dessin(string id) => Config.I.Deguiser ? Trouver(id, Applis.Toutes.FirstOrDefault(a => a.Id == id)?.Cible) : null;
    internal static string Trouver(string id, string cible) {
      if (string.IsNullOrEmpty(id) || id[0] == ':') return null; foreach (var (quoi, dessin) in Connues) {
        if (quoi.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || quoi.EndsWith(".msc", StringComparison.OrdinalIgnoreCase)) { bool F(string p) { try { return !string.IsNullOrEmpty(p) && p.EndsWith("\\" + quoi, StringComparison.OrdinalIgnoreCase) && (DeWindows(p) || p.StartsWith("{")); } catch { return false; } } if (F(cible) || F(id)) return dessin; }       // un « cmd.exe » rangé ailleurs n'est pas celui de Windows
        else if (id.StartsWith(quoi, StringComparison.OrdinalIgnoreCase) && (id.Length == quoi.Length || id[quoi.Length] == '_' || id[quoi.Length] == '!' || id[quoi.Length] == 'P' || id[quoi.Length] == '.')) return dessin;
      } return null;
    }
    static readonly Dictionary<string, ImageSource> images = new Dictionary<string, ImageSource>();
    /// <summary>Le même dessin sous forme d'image, pour les listes.</summary>
    public static ImageSource Image(string dessin) {
      var cle = dessin + Theme.Actuel.Id; if (Config.I.Couleurs) cle = dessin; if (images.TryGetValue(cle, out var i)) return i; var g = new DrawingGroup(); if (Config.I.Couleurs) { var pe = new Pen(Brushes.White, 1.9) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }; g.Children.Add(new GeometryDrawing(Pastille.Teinte(dessin), null, new RectangleGeometry(new Rect(-8, -8, 40, 40), 10, 10))); g.Children.Add(new GeometryDrawing(null, pe, UI.Trace(dessin))); g.Freeze(); i = new DrawingImage(g); i.Freeze(); return images[cle] = i; } var p = new Pen((Brush)Application.Current.Resources["Texte"], 1.5) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }; g.Children.Add(new GeometryDrawing(Brushes.Transparent, null, new RectangleGeometry(new Rect(0, 0, 24, 24)))); g.Children.Add(new GeometryDrawing(null, p, UI.Trace(dessin))); g.Freeze(); i = new DrawingImage(g); i.Freeze(); return images[cle] = i;
    }

    // ---- Barres de titre ----
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool SetWindowText(IntPtr h, string t);
    static readonly Dictionary<IntPtr, int> habillees = new Dictionary<IntPtr, int>(); static string theme; static IntPtr notreEcran;
    const int Defaut = -1;       // 0xFFFFFFFF : la couleur que Windows aurait mise
    static int Couleur(string cle) { var c = (Application.Current.Resources[cle] as SolidColorBrush)?.Color ?? Colors.Black; return c.R | c.G << 8 | c.B << 16; }
    static void Mettre(IntPtr h, int quoi, int v) { try { Natif.DwmSetWindowAttribute(h, quoi, ref v, 4); } catch { } }
    public static bool EstAirPlay(string exe) => exe != null && exe.Substring(exe.LastIndexOf('\\') + 1).StartsWith("uxplay", StringComparison.OrdinalIgnoreCase);   // pas Path : la cible d'une appli peut contenir n'importe quoi
    /// <summary>Appelé quand la liste des fenêtres change : chaque nouvelle venue est habillée une seule fois.</summary>
    public static void Suivre(List<Fenetre> l) {
      if (Programme.Seul != null && Programme.Seul != "Recopie") return; if (theme != Theme.Actuel.Id) { theme = Theme.Actuel.Id; foreach (var h in habillees.Keys.ToList()) Peindre(h); }
      foreach (var f in l) { bool air = EstAirPlay(f.Exe); if (air && f.Titre != TitreAirPlay && SetWindowText(f.H, TitreAirPlay)) notreEcran = f.H; if (air) Figeur.Voir(f.H); if (habillees.ContainsKey(f.H) || !(air || Config.I.Deguiser && (DeWindows(f.Exe) || f.Appli != null && Trouver(f.Appli.Id, f.Appli.Cible) != null))) continue; int avant = Reglage.Sombre ? 1 : 0; try { if (Natif.DwmGetWindowAttribute(f.H, 20, out int v, 4) == 0) avant = v; } catch { } habillees[f.H] = avant; Peindre(f.H); }
      foreach (var h in habillees.Keys.Where(h => !Natif.IsWindow(h)).ToList()) habillees.Remove(h);
    }
    public const string TitreAirPlay = "Écran de l'iPhone";
    static void Peindre(IntPtr h) { Mettre(h, 20, Theme.Actuel.Clair ? 0 : 1); Mettre(h, 35, Couleur("Fond")); Mettre(h, 36, Couleur("Texte")); Mettre(h, 34, Couleur("Flanc")); }
    /// <summary>Chaque fenêtre retrouve les couleurs de Windows.</summary>
    public static void Rendre() { foreach (var x in habillees) { Mettre(x.Key, 20, x.Value); foreach (var a in new[] { 34, 35, 36 }) Mettre(x.Key, a, Defaut); } habillees.Clear(); }
    public static void Regler(bool oui) { Config.I.Deguiser = oui; Config.I.Ecrire(); if (!oui) Rendre(); Applis.Rafraichir(); Programme.ChaqueDock(d => d.Rehabiller()); if (Programme.Seul == null && Config.I.BureauActif) Fenetres.Relire(); }
  }

  /// <summary>Les applis qu'on ne veut plus voir. Elles restent installées : seuls le Dock, la liste des applis et la recherche les cachent.</summary>
  static class Masquees {
    static List<string> L => Config.I.Masquees ?? (Config.I.Masquees = new List<string>());
    public static bool Est(string id) => id != null && L.Any(x => string.Equals(x, id, StringComparison.OrdinalIgnoreCase));
    public static IEnumerable<Appli> Visibles => Applis.Toutes.Where(a => !Est(a.Id));
    public static void Mettre(string id, bool cachee) { L.RemoveAll(x => string.Equals(x, id, StringComparison.OrdinalIgnoreCase)); if (cachee) { L.Add(id); Config.I.Dock?.RemoveAll(x => string.Equals(x, id, StringComparison.OrdinalIgnoreCase)); } Config.I.Ecrire(); Applis.Rafraichir(); Programme.ChaqueDock(d => d.Relire()); }
    public static void Page(StackPanel s, Action refaire) {
      var x = UI.Texte("Une appli masquée disparaît du Dock, de la liste des applis et de la recherche. Elle reste installée, et s'affiche dans le Dock seulement pendant qu'elle est ouverte.", 13.5, "Gris"); x.LineHeight = 20; x.Margin = new Thickness(0, -6, 0, 16); s.Children.Add(x);
      var champ = Atelier.Champ("Chercher une appli", out var cadre); s.Children.Add(cadre); var liste = new StackPanel(); s.Children.Add(liste); if (Applis.Toutes.Count == 0) { Action a = null; a = () => { Applis.Change -= a; if (s.IsLoaded) refaire(); }; Applis.Change += a; Applis.Recharger(); }
      UIElement L1(Appli a) { var i = new Image { Width = 28, Height = 28 }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); Applis.Icone(a.Id, v => i.Source = v); return UI.Ligne(i, a.Nom, null, UI.Inter(!Est(a.Id), v => Mettre(a.Id, !v), "Afficher " + a.Nom)); }
      void Montrer(int combien) {
        liste.Children.Clear(); var q = Applis.Simplifier(champ.Text); var l = Applis.Toutes.Where(a => q == "" || a.Cle.Contains(q)).ToList(); if (l.Count == 0) { var v = UI.Texte(Applis.Toutes.Count == 0 ? "Lecture des applis…" : "Aucune appli de ce nom.", 13, "Gris"); v.Margin = new Thickness(2, 14, 0, 0); liste.Children.Add(v); return; }
        var m = l.Where(a => Est(a.Id)).ToList(); if (m.Count > 0) { var h = new DockPanel { Margin = new Thickness(0, 18, 0, 9) }; var b = UI.Bouton("Tout réafficher", () => { foreach (var a in m) Mettre(a.Id, false); Montrer(combien); }, "Second"); b.Height = 30; DockPanel.SetDock(b, Dock.Right); h.Children.Add(b); h.Children.Add(Atelier.Rubrique(m.Count == 1 ? "1 appli masquée" : m.Count + " applis masquées", 0)); liste.Children.Add(h); liste.Children.Add(UI.Groupe(m.Select(L1))); }
        foreach (var (titre, g) in new[] { ("Livrées avec Windows", l.Where(a => !Est(a.Id) && Deguise.Trouver(a.Id, a.Cible) != null).ToList()), ("Les autres", l.Where(a => !Est(a.Id) && Deguise.Trouver(a.Id, a.Cible) == null).ToList()) }) { if (g.Count == 0) continue; liste.Children.Add(Atelier.Rubrique(titre)); var u = g.Take(combien).Select(L1).ToList(); if (g.Count > combien) { var p = UI.Bouton("Voir tout, " + g.Count + " applis", () => Montrer(1000)); p.HorizontalAlignment = HorizontalAlignment.Left; u.Add(p); } liste.Children.Add(UI.Groupe(u)); }
      }
      champ.TextChanged += (o, e) => Montrer(12); Montrer(12);
    }
  }
}
