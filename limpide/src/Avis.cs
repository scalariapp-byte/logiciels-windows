using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Limpide {
  class Avis { public uint Id; public string Appli = "", AppId = "", Titre = "", Texte = ""; public DateTime Quand; }

  /// <summary>Les notifications que Windows garde. On les lit par sa porte officielle, avec l'accord qui se règle dans Paramètres, Confidentialité.</summary>
  static class Notifs {
    public static List<Avis> Liste = new List<Avis>(); public static bool? Permis; public static event Action Change, Vu; static FileSystemWatcher guet; static DispatcherTimer bientot, ronde; static bool lit, encore;
    public static int Neuves => Liste.Count(a => a.Quand.Ticks > Config.I.AvisVus);
    public static void Veiller(bool oui) {
      if (!oui) { guet?.Dispose(); guet = null; bientot?.Stop(); bientot = null; ronde?.Stop(); ronde = null; Liste = new List<Avis>(); Change?.Invoke(); return; } if (bientot != null) return;
      bientot = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(4) }; bientot.Tick += (s, e) => { bientot.Stop(); bientot.Interval = TimeSpan.FromMilliseconds(600); _ = Lire(); }; bientot.Start();
      ronde = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(8) }; ronde.Tick += (s, e) => { if (Permis == true && !lit && Memoire.Inactif < 120) _ = Lire(); }; ronde.Start();       // Windows signale parfois le changement du fichier avec beaucoup de retard
      try {       // le fichier où Windows les range bouge : il y a du neuf. On n'ouvre jamais ce fichier.
        var d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Windows\Notifications"); var fil = Dispatcher.CurrentDispatcher;
        guet = new FileSystemWatcher(d, "wpndatabase.db*") { NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size }; guet.Changed += (s, e) => fil.BeginInvoke(DispatcherPriority.Background, new Action(Bientot)); guet.EnableRaisingEvents = true;
      } catch (Exception e) { Aspiration.Noter("notifications : pas de guet, " + e.Message); }
    }
    /// <summary>Une rafale de notifications ne fait qu'une lecture.</summary>
    public static void Bientot() { if (bientot != null && !bientot.IsEnabled) bientot.Start(); }
    public static async Task Lire() {
      if (lit) { encore = true; return; } lit = true;
      try { do { encore = false; var l = await Boite.Lire(); bool? p = l != null; var n = (l ?? new List<Avis>()).OrderByDescending(a => a.Quand).ToList(); bool pareil = p == Permis && n.Select(a => a.Id).SequenceEqual(Liste.Select(a => a.Id)); Liste = n; Permis = p; if (!pareil) { Aspiration.Noter(p == true ? "notifications : " + n.Count : "notifications : pas permises"); Change?.Invoke(); } } while (encore); } catch (System.Runtime.InteropServices.COMException e) when (e.HResult == unchecked((int)0x8001010D)) { Bientot(); }       // demandé au mauvais moment, pendant que Windows nous parlait : on redemande
      catch (Exception e) { if (Permis != false) { Journal.Note("notifications", e); Aspiration.Noter("notifications : refusées, " + e.Message); } Permis = false; Change?.Invoke(); } finally { lit = false; }
    }
    public static async Task Effacer(IEnumerable<Avis> l) { foreach (var a in l.ToList()) try { Boite.Effacer(a.Id); } catch (Exception e) { Journal.Note("notification", e); } await Lire(); }
    public static void Vues() { var q = Liste.Count == 0 ? 0 : Liste.Max(a => a.Quand.Ticks); if (q <= Config.I.AvisVus) return; Config.I.AvisVus = q; Config.I.Ecrire(); Vu?.Invoke(); }
    /// <summary>Son programme, déjà ouvert si possible.</summary>
    public static void Ouvrir(Avis a) { var f = Fenetres.Ouvertes.FirstOrDefault(x => string.Equals(x.Appli?.Id ?? x.Id, a.AppId, StringComparison.OrdinalIgnoreCase)); if (f != null) Fenetres.Activer(f.H); else Applis.Lancer(Applis.Trouver(a.AppId, null)?.Id ?? a.AppId); }
    public static string Il(DateTime t, DateTime n) { var d = n - t; return d.TotalMinutes < 1 ? "à l'instant" : d.TotalMinutes < 60 ? "il y a " + (int)d.TotalMinutes + " min" : t.Date == n.Date ? t.ToString("H:mm") : t.Date == n.Date.AddDays(-1) ? "hier, " + t.ToString("H:mm") : t.ToString("d MMM", new System.Globalization.CultureInfo("fr-FR")); }
  }

  /// <summary>Le centre de notifications : sous l'heure, avec le calendrier du mois.</summary>
  class Volet {
    readonly Window F = UI.Calque(false); DateTime ferme, mois; readonly StackPanel avis = new StackPanel(), jours = new StackPanel(); readonly DockPanel tete = new DockPanel(); Border fond; Moniteur ou;
    static readonly System.Globalization.CultureInfo Fr = new System.Globalization.CultureInfo("fr-FR"); const string CALME = "Ne pas déranger";
    public Volet() { F.Title = "Notifications"; UI.Ailleurs(F, Cacher); F.KeyDown += (s, e) => { if (e.Key == System.Windows.Input.Key.Escape) Cacher(); }; }
    void Cacher() { if (!F.IsVisible) return; ferme = DateTime.Now; Notifs.Change -= Dessiner; F.Hide(); F.Content = null; avis.Children.Clear(); jours.Children.Clear(); Memoire.Alleger(); }
    public void Fermer() { Cacher(); F.Close(); }
    public static Border Fond(UIElement c) {
      var f = new Plaque { Ombre = 0, Padding = new Thickness(8), Child = c, BorderThickness = new Thickness(1), VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(14, 4, 14, 20), Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 18, ShadowDepth = 4, Direction = 270, Opacity = .3 } };
      f.Arrondir(13); f.SetResourceReference(Border.BackgroundProperty, "Menu"); f.SetResourceReference(Border.BorderBrushProperty, "Bord"); return f;
    }

    public void Basculer() {
      if (F.IsVisible) { Cacher(); return; } if ((DateTime.Now - ferme).TotalMilliseconds < 250) return; ou = Moniteurs.Ici();
      var d = new DockPanel(); mois = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1); Detacher(jours); Detacher(avis); Detacher(tete); DockPanel.SetDock(jours, Dock.Bottom); d.Children.Add(jours); DockPanel.SetDock(tete, Dock.Top); d.Children.Add(tete);
      d.Children.Add(new ScrollViewer { Content = avis, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = Math.Max(140, ou.Taille.Height - 470), Focusable = false }); fond = Fond(d); fond.Padding = new Thickness(12);
      F.Content = fond; Mois(); Dessiner(); F.Show(); Taille(); F.Activate(); Notifs.Change += Dessiner; _ = Notifs.Lire(); Notifs.Vues();
    }
    static void Detacher(FrameworkElement e) { if (e.Parent is Panel p) p.Children.Remove(e); else if (e.Parent is ContentControl c) c.Content = null; }
    void Taille() { if (fond == null) return; fond.Measure(new Size(392, double.PositiveInfinity)); UI.Placer(F, ou, ou.Taille.Width - 396, Barre.Hauteur + 2, 392, Math.Min(ou.Taille.Height - Barre.Hauteur - 8, fond.DesiredSize.Height + 6)); }
    static Button Petit(string ic, string nom, Action a, double t = 13) { var b = UI.Bouton(UI.Icone(ic, t, "Herite"), a); b.Width = b.Height = 26; b.Padding = new Thickness(0); b.ToolTip = nom; System.Windows.Automation.AutomationProperties.SetName(b, nom); return b; }

    void Dessiner() {
      if (F.Content == null) return; tete.Children.Clear(); avis.Children.Clear(); var l = Notifs.Liste;
      var calme = UI.Bouton(UI.Icone("lune", 16, "Herite"), () => { if (Calme.E.Actif != null) Calme.Arreter(); else Calme.Mettre(new MomentCalme { Nom = CALME }); Dessiner(); }, Calme.E.Actif != null ? "ToucheClaire" : "Touche"); calme.Width = 34; calme.Height = 32; calme.Padding = new Thickness(0); calme.ToolTip = Calme.E.Actif == null ? "Ne pas déranger : les notifications arrivent ici sans s'afficher" : "« " + Calme.E.Actif + " » est actif, cliquer pour l'arrêter"; System.Windows.Automation.AutomationProperties.SetName(calme, CALME);
      var droite = new StackPanel { Orientation = Orientation.Horizontal }; if (l.Count > 0) { var v = UI.Bouton("Tout effacer", async () => await Notifs.Effacer(l), "Second"); v.Height = 32; v.Margin = new Thickness(0, 0, 6, 0); droite.Children.Add(v); } droite.Children.Add(calme); DockPanel.SetDock(droite, Dock.Right); tete.Children.Add(droite); tete.Margin = new Thickness(4, 0, 0, 10);
      var t = UI.Texte("Notifications", 17, "Texte", true); t.FontFamily = UI.Titres; tete.Children.Add(t);
      if (Notifs.Permis == false) { var b = UI.Bouton("Autoriser", () => { Cacher(); Applis.Lancer("ms-settings:privacy-notifications"); }, "Principal"); avis.Children.Add(UI.Carte(UI.Ligne(null, "Windows ne donne pas l'accès", "Autorise les applis à lire tes notifications. Elles restent sur ce PC.", b), 14)); }
      else if (l.Count == 0) { var x = UI.Texte(Calme.E.Actif != null ? "Rien de neuf. « " + Calme.E.Actif + " » est actif." : "Rien de neuf.", 13, "Gris"); x.Margin = new Thickness(4, 4, 4, 14); avis.Children.Add(x); }
      foreach (var g in l.GroupBy(a => a.AppId == "" ? a.Appli : a.AppId)) avis.Children.Add(Groupe(g.ToList())); if (F.IsVisible) { Taille(); Notifs.Vues(); }
    }
    UIElement Groupe(List<Avis> l) {
      var s = new StackPanel(); var h = new DockPanel { Margin = new Thickness(0, 0, 0, 2) }; var im = new Image { Width = 18, Height = 18, Margin = new Thickness(0, 0, 8, 0) }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); if (l[0].AppId != "") Applis.Icone(l[0].AppId, i => im.Source = i); h.Children.Add(im);
      var x = Petit("croix", "Effacer : " + l[0].Appli, async () => await Notifs.Effacer(l), 12); DockPanel.SetDock(x, Dock.Right); h.Children.Add(x); h.Children.Add(UI.Texte(l[0].Appli, 12.5, "Gris", true)); s.Children.Add(h);
      foreach (var a in l.Take(5)) {
        var c = new StackPanel(); var d = new DockPanel(); var q = UI.Texte(Notifs.Il(a.Quand, DateTime.Now), 11.5, "Gris"); q.Margin = new Thickness(8, 0, 0, 0); DockPanel.SetDock(q, Dock.Right); d.Children.Add(q); var t = UI.Texte(a.Titre == "" ? a.Texte : a.Titre, 13.5, "Texte", true); t.MaxHeight = 38; t.TextTrimming = TextTrimming.CharacterEllipsis; d.Children.Add(t); c.Children.Add(d);
        if (a.Titre != "" && a.Texte != "") { var y = UI.Texte(a.Texte, 12.5, "Texte"); y.Opacity = .82; y.MaxHeight = 68; y.TextTrimming = TextTrimming.CharacterEllipsis; y.Margin = new Thickness(0, 2, 0, 0); c.Children.Add(y); }
        var b = UI.Bouton(c, () => { Cacher(); Notifs.Ouvrir(a); _ = Notifs.Effacer(new[] { a }); }); b.Height = double.NaN; b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.Padding = new Thickness(8, 6, 8, 7); b.Margin = new Thickness(-8, 0, -6, 0); System.Windows.Automation.AutomationProperties.SetName(b, a.Appli + " : " + a.Titre + ". " + a.Texte); s.Children.Add(b);
      }
      if (l.Count > 5) { var p = UI.Texte("et " + (l.Count - 5) + " de plus", 12, "Gris"); p.Margin = new Thickness(0, 2, 0, 0); s.Children.Add(p); } var carte = UI.Carte(s, 0); carte.Padding = new Thickness(12, 7, 10, 7); carte.Margin = new Thickness(2, 0, 2, 9); return carte;
    }

    /// <summary>Le mois : un point sous les jours où l'agenda a quelque chose.</summary>
    void Mois() {
      jours.Children.Clear(); jours.Margin = new Thickness(0, 4, 0, 0); bool ag = Fonctions.Active("Agenda"); var n = DateTime.Now.Date; var h = new DockPanel { Margin = new Thickness(4, 4, 0, 4) }; var s = Petit("droite", "Mois suivant", () => { mois = mois.AddMonths(1); Mois(); }); var p = Petit("gauche", "Mois précédent", () => { mois = mois.AddMonths(-1); Mois(); }); DockPanel.SetDock(s, Dock.Right); DockPanel.SetDock(p, Dock.Right); h.Children.Add(s); h.Children.Add(p);
      var m = mois.ToString("MMMM yyyy", Fr); h.Children.Add(UI.Texte(char.ToUpper(m[0]) + m.Substring(1), 14, "Texte", true)); var g = new System.Windows.Controls.Primitives.UniformGrid { Columns = 7 }; foreach (var j in "lmmjvsd") { var t = UI.Texte(j.ToString(), 11, "Gris"); t.HorizontalAlignment = HorizontalAlignment.Center; g.Children.Add(t); }
      var debut = mois.AddDays(-(((int)mois.DayOfWeek + 6) % 7)); int combien = (int)Math.Ceiling(((mois.AddMonths(1) - debut).TotalDays) / 7) * 7;
      for (int i = 0; i < combien; i++) {
        var j = debut.AddDays(i); var t = UI.Texte(j.Day.ToString(), 12.5, j == n ? "SurAccent" : j.Month == mois.Month ? "Texte" : "Gris", j == n); t.HorizontalAlignment = HorizontalAlignment.Center; if (j.Month != mois.Month) t.Opacity = .55; var c = new Grid { Height = 27 };
        if (j == n) { var r = new Border { Width = 25, Height = 25, CornerRadius = new CornerRadius(12.5) }; r.SetResourceReference(Border.BackgroundProperty, "Accent"); c.Children.Add(r); } else if (ag && Memo.Du(j).Any()) { var r = new Border { Width = 4, Height = 4, CornerRadius = new CornerRadius(2), VerticalAlignment = VerticalAlignment.Bottom }; r.SetResourceReference(Border.BackgroundProperty, "Texte"); c.Children.Add(r); } c.Children.Add(t); g.Children.Add(c);
      }
      var tout = new StackPanel(); tout.Children.Add(h); tout.Children.Add(g); if (ag) { var q = Memo.Prochain(DateTime.Now.AddMinutes(-5), 24); var b = UI.Bouton(q is (Moment, DateTime) v ? v.t.ToString("H:mm") + "  " + v.m.Titre : "Ouvrir l'agenda", () => { Cacher(); Fonctions.Ouvrir("Agenda", "Calendrier"); }, "Nav"); b.Height = 32; b.Margin = new Thickness(0, 6, 0, 0); tout.Children.Add(b); }
      var carte = UI.Carte(tout, 8); carte.Margin = new Thickness(2, 0, 2, 0); jours.Children.Add(carte); if (F.IsVisible) Taille();
    }
  }
}
