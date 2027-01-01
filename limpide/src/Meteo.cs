using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Threading;

namespace Limpide {
#pragma warning disable 0649       // remplis par la lecture du JSON
  [DataContract] sealed class Ville {
    [DataMember(Name = "name")] public string Nom; [DataMember(Name = "admin1")] public string Region; [DataMember(Name = "country")] public string Pays; [DataMember(Name = "latitude")] public double Lat; [DataMember(Name = "longitude")] public double Lon;
    public string Ou => string.Join(", ", new[] { Region, Pays }.Where(x => !string.IsNullOrEmpty(x) && x != Nom).Distinct());
  }
  [DataContract] sealed class Villes { [DataMember(Name = "results")] public List<Ville> Trouvees; }
  [DataContract] sealed class Instant { [DataMember(Name = "time")] public string Heure; [DataMember(Name = "temperature_2m")] public double? Degres; [DataMember(Name = "apparent_temperature")] public double? Ressenti; [DataMember(Name = "relative_humidity_2m")] public double? Humidite; [DataMember(Name = "wind_speed_10m")] public double? Vent; [DataMember(Name = "weather_code")] public int? Code; [DataMember(Name = "is_day")] public int? Jour; }
  [DataContract] sealed class Heures { [DataMember(Name = "time")] public string[] Heure; [DataMember(Name = "temperature_2m")] public double?[] Degres; [DataMember(Name = "precipitation_probability")] public double?[] Pluie; [DataMember(Name = "weather_code")] public int?[] Code; [DataMember(Name = "is_day")] public int?[] Jour; }
  [DataContract] sealed class Jours { [DataMember(Name = "time")] public string[] Jour; [DataMember(Name = "weather_code")] public int?[] Code; [DataMember(Name = "temperature_2m_max")] public double?[] Max; [DataMember(Name = "temperature_2m_min")] public double?[] Min; [DataMember(Name = "precipitation_probability_max")] public double?[] Pluie; [DataMember(Name = "sunrise")] public string[] Lever; [DataMember(Name = "sunset")] public string[] Coucher; }
  [DataContract] sealed class Temps { [DataMember(Name = "current")] public Instant Maintenant; [DataMember(Name = "hourly")] public Heures ParHeure; [DataMember(Name = "daily")] public Jours ParJour; }

#pragma warning restore 0649

  /// <summary>
  /// Le temps qu'il fait, par Open-Meteo (gratuit, sans compte ni pistage, données CC BY 4.0). On ne lui envoie que la ville choisie, et seulement quand la fenêtre est ouverte.
  /// </summary>
  static class Meteo {
    const string Prevoir = "https://api.open-meteo.com/v1/forecast", Situer = "https://geocoding-api.open-meteo.com/v1/search";
    static string Fichier => Path.Combine(Config.Dossier, "meteo.json");

    public static T Decoder<T>(string t) { using (var s = new MemoryStream(Encoding.UTF8.GetBytes(t))) return (T)new DataContractJsonSerializer(typeof(T)).ReadObject(s); }
    static string Demander(string u) {
      var r = (HttpWebRequest)WebRequest.Create(u); r.UserAgent = "Limpide"; r.Timeout = r.ReadWriteTimeout = 12000; r.AutomaticDecompression = DecompressionMethods.GZip;       // pas Deflate : .NET ne sait pas lire la variante que le service envoie
      using (var x = r.GetResponse()) using (var l = new StreamReader(x.GetResponseStream(), Encoding.UTF8)) return l.ReadToEnd();
    }
    static string N(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);       // au kilomètre près : inutile d'en dire plus
    public static string Adresse(Ville v) => Prevoir + "?latitude=" + N(v.Lat) + "&longitude=" + N(v.Lon) + "&timezone=auto&forecast_days=7&current=temperature_2m,apparent_temperature,relative_humidity_2m,wind_speed_10m,weather_code,is_day&hourly=temperature_2m,precipitation_probability,weather_code,is_day&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max,sunrise,sunset";
    public static List<Ville> Chercher(string q) => Decoder<Villes>(Demander(Situer + "?count=8&language=fr&format=json&name=" + Uri.EscapeDataString(q.Trim()))).Trouvees ?? new List<Ville>();

    /// <summary>La dernière réponse est gardée : rouvrir la fenêtre ne redemande rien pendant 15 minutes, et hors ligne on montre ce qu'on sait.</summary>
    /// <summary>Vrai si Internet marche mais que le service refuse ou est en panne.</summary>
    public static bool Refus { get; private set; }
    public static (Temps temps, DateTime quand, bool frais) Lire(Ville v, bool forcer) {
      var cle = N(v.Lat) + ";" + N(v.Lon); string garde = null; var quand = DateTime.MinValue;
      try { if (File.Exists(Fichier)) { var l = File.ReadAllText(Fichier).Split(new[] { '\n' }, 2); if (l[0] == cle) { garde = l[1]; quand = File.GetLastWriteTime(Fichier); } } } catch { }
      var age = DateTime.Now - quand; if (garde != null && !forcer && age >= TimeSpan.Zero && age < TimeSpan.FromMinutes(15)) try { return (Decoder<Temps>(garde), quand, true); } catch { garde = null; }
      try { var t = Demander(Adresse(v)); var d = Decoder<Temps>(t); if (d.Maintenant == null || d.ParHeure?.Heure == null || d.ParJour?.Jour == null) throw new SerializationException("réponse incomplète"); try { Directory.CreateDirectory(Config.Dossier); File.WriteAllText(Fichier, cle + "\n" + t); } catch { } return (d, DateTime.Now, true); }
      catch (Exception e) { Refus = (e as WebException)?.Response != null || e is SerializationException; if (garde != null && age < TimeSpan.FromDays(2)) try { return (Decoder<Temps>(garde), quand, false); } catch { } if (!(e is WebException)) Journal.Note("météo", e); return (null, quand, false); }
    }

    /// <summary>Codes de l'Organisation météorologique mondiale.</summary>
    public static (string mot, string icone) Dire(int? code, bool jour = true) {
      switch (code ?? -1) {
        case 0: return (jour ? "Ensoleillé" : "Ciel clair", jour ? "soleil" : "lune"); case 1: return (jour ? "Plutôt ensoleillé" : "Plutôt clair", jour ? "soleil" : "lune"); case 2: return ("Éclaircies", jour ? "eclaircie" : "nuage"); case 3: return ("Couvert", "nuage");
        case 45: case 48: return ("Brouillard", "brouillard"); case 51: case 53: case 55: return ("Bruine", "pluie"); case 56: case 57: case 66: case 67: return ("Pluie verglaçante", "pluie");
        case 61: return ("Pluie faible", "pluie"); case 63: return ("Pluie", "pluie"); case 65: return ("Forte pluie", "pluie"); case 71: case 77: return ("Neige faible", "neige"); case 73: return ("Neige", "neige"); case 75: return ("Forte neige", "neige");
        case 80: case 81: return ("Averses", "pluie"); case 82: return ("Fortes averses", "pluie"); case 85: case 86: return ("Averses de neige", "neige"); case 95: return ("Orage", "orage"); case 96: case 99: return ("Orage et grêle", "orage"); default: return ("", "nuage");
      }
    }
    public static string Degres(double? v) => v == null ? "–" : ((int)Math.Round(v.Value, MidpointRounding.AwayFromZero)).ToString().Replace("-", "−") + "°";
    /// <summary>Rang de l'heure en cours : les prévisions commencent à minuit, heure de la ville.</summary>
    public static int Depart(Temps t) { var m = t.Maintenant.Heure; if (m == null || m.Length < 13) return 0; int i = Array.FindIndex(t.ParHeure.Heure, h => string.CompareOrdinal(h, 0, m, 0, 13) == 0); return Math.Max(0, i); }
    public static T A<T>(T[] l, int i) => l != null && i >= 0 && i < l.Length ? l[i] : default;
    public static string Heure(string iso) => iso != null && iso.Length >= 16 ? iso.Substring(11, 5) : "–";
    public static string Jour(string iso, int rang) { if (rang == 0) return "Aujourd'hui"; if (rang == 1) return "Demain"; var j = DateTime.ParseExact(iso, "yyyy-MM-dd", CultureInfo.InvariantCulture).ToString("dddd", new CultureInfo("fr-FR")); return char.ToUpper(j[0]) + j.Substring(1); }
  }

  sealed class FenetreMeteo : Window {
    public static FenetreMeteo Une; readonly StackPanel corps = new StackPanel { Margin = new Thickness(22, 2, 22, 18) }; readonly TextBox champ = new TextBox { BorderThickness = new Thickness(0), Background = Brushes.Transparent, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(6, 0, 6, 0) };
    readonly DispatcherTimer attente = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) }, encore = new DispatcherTimer { Interval = TimeSpan.FromMinutes(30) }; int tour;

    public FenetreMeteo() {
      Une = this; Title = "Météo"; Width = 440; Height = Math.Min(742, SystemParameters.WorkArea.Height - 20); MinWidth = 380; MinHeight = 400; FontFamily = UI.Police; UseLayoutRounding = true; Icon = Programme.Logo; WindowStyle = WindowStyle.None; WindowStartupLocation = WindowStartupLocation.CenterScreen; SetResourceReference(BackgroundProperty, "Fond"); SetResourceReference(ForegroundProperty, "Texte");
      WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 48, CornerRadius = new CornerRadius(0), GlassFrameThickness = new Thickness(0, 0, 0, 1), ResizeBorderThickness = new Thickness(6), UseAeroCaptionButtons = false }); SourceInitialized += (s, e) => { int v = 2; try { Natif.DwmSetWindowAttribute(UI.Poignee(this), 33, ref v, 4); } catch { } };
      var d = new DockPanel(); var haut = new DockPanel { Height = 48, Margin = new Thickness(14, 6, 16, 4) }; DockPanel.SetDock(haut, Dock.Top); d.Children.Add(haut); foreach (var b in Principal.Feux(this)) haut.Children.Add(b);
      champ.SetResourceReference(ForegroundProperty, "Texte"); champ.SetResourceReference(System.Windows.Controls.Primitives.TextBoxBase.CaretBrushProperty, "Accent"); System.Windows.Automation.AutomationProperties.SetName(champ, "Chercher une ville");
      var indice = UI.Texte("Chercher une ville", 13, "Gris"); indice.IsHitTestVisible = false; indice.Margin = new Thickness(9, 0, 0, 0); var g = new Grid(); g.Children.Add(indice); g.Children.Add(champ); var ch = new DockPanel(); var loupe = UI.Icone("loupe", 14, "Gris", 2); loupe.Margin = new Thickness(9, 0, 0, 0); ch.Children.Add(loupe); ch.Children.Add(g);
      var creux = new Rainure { Height = 32, Child = ch, Margin = new Thickness(14, 0, 0, 0) }.Arrondir(7); creux.SetResourceReference(Border.BackgroundProperty, "Champ"); WindowChrome.SetIsHitTestVisibleInChrome(creux, true); if (Programme.Seul != null) { var pa = Theme.Petit(); pa.Margin = new Thickness(6, 0, 0, 0); DockPanel.SetDock(pa, Dock.Right); haut.Children.Add(pa); } haut.Children.Add(creux);
      d.Children.Add(new ScrollViewer { Content = corps, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }); Content = d;
      champ.TextChanged += (s, e) => { indice.Visibility = champ.Text == "" ? Visibility.Visible : Visibility.Hidden; attente.Stop(); tour++; if (champ.Text.Trim().Length >= 2) attente.Start(); else if (champ.Text == "") Montrer(); }; attente.Tick += (s, e) => { attente.Stop(); Chercher(); };
      PreviewKeyDown += (s, e) => { if (e.Key == Key.F5) { Montrer(true); e.Handled = true; } else if (e.Key == Key.Escape && champ.Text != "") { champ.Text = ""; e.Handled = true; } else if (e.Key == Key.W && Keyboard.Modifiers == ModifierKeys.Control) Close(); };
      encore.Tick += (s, e) => { if (IsVisible && WindowState != WindowState.Minimized && champ.Text == "") Montrer(); }; encore.Start(); StateChanged += (s, e) => { if (WindowState == WindowState.Minimized) Memoire.Alleger(); else if (champ.Text == "") Montrer(); };
      Closed += (s, e) => { Une = null; tour++; encore.Stop(); attente.Stop(); Programme.FichiersFermes(); Memoire.Alleger(); }; Montrer(); if (Config.I.LaVille == null) Loaded += (s, e) => champ.Focus();
    }
    void Mot(string titre, string detail) { corps.Children.Clear(); var i = UI.Icone("eclaircie", 54, "Gris", 1.2); i.Margin = new Thickness(0, 90, 0, 16); i.HorizontalAlignment = HorizontalAlignment.Center; corps.Children.Add(i); foreach (var t in new[] { UI.Texte(titre, 16, "Texte", true), UI.Texte(detail, 13, "Gris") }) { t.TextAlignment = TextAlignment.Center; t.Margin = new Thickness(0, 0, 0, 6); corps.Children.Add(t); } }

    async void Chercher() {
      int ce = ++tour; var q = champ.Text; List<Ville> l = null; try { l = await Task.Run(() => Meteo.Chercher(q)); } catch (Exception e) { Journal.Note("villes", e); } if (ce != tour) return;
      if (l == null) { Mot("Pas de connexion", "Impossible de chercher une ville pour l'instant."); return; } if (l.Count == 0) { Mot("Aucune ville trouvée", "Vérifie l'orthographe de « " + q.Trim() + " »."); return; }
      corps.Children.Clear(); foreach (var v in l) { var p = new StackPanel(); p.Children.Add(UI.Texte(v.Nom, 14, "Herite", true)); var o = UI.Texte(v.Ou, 12, "Herite"); o.Opacity = .65; p.Children.Add(o); var b = UI.Bouton(p, () => { Config.I.LaVille = v; Config.I.Ecrire(); champ.Text = ""; }, "Touche"); b.Height = 52; b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Padding = new Thickness(14, 0, 10, 0); b.Margin = new Thickness(0, 0, 0, 4); System.Windows.Automation.AutomationProperties.SetName(b, v.Nom + ", " + v.Ou); corps.Children.Add(b); }
    }
    async void Montrer(bool forcer = false) {
      var v = Config.I.LaVille; if (v == null) { Mot("Quelle ville ?", "Tape son nom en haut."); return; }
      int ce = ++tour; if (corps.Children.Count == 0) Mot(v.Nom, "Chargement…"); var (t, quand, frais) = await Task.Run(() => Meteo.Lire(v, forcer)); if (ce != tour) return;
      if (t == null) { if (Meteo.Refus) Mot("Le service météo ne répond pas", "Trop de demandes, ou une panne chez eux. Réessaie plus tard."); else Mot("Pas de connexion", "La météo de " + v.Nom + " reviendra avec Internet."); corps.Children.Add(Essayer()); return; }
      var m = t.Maintenant; int d = Meteo.Depart(t); var j = t.ParJour; var (mot, ic) = Meteo.Dire(m.Code, m.Jour != 0); corps.Children.Clear();

      var tete = new DockPanel { Margin = new Thickness(0, 8, 0, 16) }; var ico = UI.Icone(ic, 78, "Texte", 1.1); DockPanel.SetDock(ico, Dock.Right); tete.Children.Add(ico);
      var x = new StackPanel(); x.Children.Add(UI.Texte(v.Nom, 17, "Texte", true)); var gros = UI.Texte(Meteo.Degres(m.Degres), 62, "Texte"); gros.FontFamily = UI.Titres; gros.FontWeight = FontWeights.Light; gros.LineHeight = 70; x.Children.Add(gros); x.Children.Add(UI.Texte(mot, 15)); x.Children.Add(UI.Texte("Ressenti " + Meteo.Degres(m.Ressenti) + "   ·   " + Meteo.Degres(Meteo.A(j.Min, 0)) + " à " + Meteo.Degres(Meteo.A(j.Max, 0)), 13, "Gris")); tete.Children.Add(x); corps.Children.Add(tete);

      var bande = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(6, 10, 6, 10) };
      for (int i = d; i < Math.Min(d + 24, t.ParHeure.Heure.Length); i++) { var c = new StackPanel { Width = 50 }; var pl = Meteo.A(t.ParHeure.Pluie, i); var e = UI.Icone(Meteo.Dire(Meteo.A(t.ParHeure.Code, i), Meteo.A(t.ParHeure.Jour, i) != 0).icone, 22); e.Margin = new Thickness(0, 6, 0, 4); foreach (var y in new FrameworkElement[] { UI.Texte(i == d ? "Là" : Meteo.Heure(t.ParHeure.Heure[i]).Substring(0, 2) + " h", 12, "Gris"), e, UI.Texte(Meteo.Degres(Meteo.A(t.ParHeure.Degres, i)), 14, "Texte", true), UI.Texte(pl >= 10 ? pl + " %" : " ", 11, "Gris") }) { y.HorizontalAlignment = HorizontalAlignment.Center; c.Children.Add(y); } bande.Children.Add(c); }
      var def = new ScrollViewer { Content = bande, HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false }; def.PreviewMouseWheel += (s, e) => { def.ScrollToHorizontalOffset(def.HorizontalOffset - e.Delta); e.Handled = true; };
      var ca = UI.Carte(def); ca.Padding = new Thickness(4, 0, 4, 0); corps.Children.Add(ca);

      double bas = j.Min?.Min() ?? 0, top = j.Max?.Max() ?? 1, ecart = Math.Max(1, top - bas); var lignes = new List<UIElement>();
      for (int i = 0; i < j.Jour.Length; i++) {
        var g = new Grid { Height = 26, Margin = new Thickness(2, 0, 2, 0) }; foreach (var l in new[] { 92.0, 30, 42, 40, 0, 40 }) g.ColumnDefinitions.Add(new ColumnDefinition { Width = l == 0 ? new GridLength(1, GridUnitType.Star) : new GridLength(l) });
        void P(int col, FrameworkElement e, HorizontalAlignment h) { e.VerticalAlignment = VerticalAlignment.Center; e.HorizontalAlignment = h; Grid.SetColumn(e, col); g.Children.Add(e); }
        var (jm, ji) = Meteo.Dire(Meteo.A(j.Code, i)); var pl = Meteo.A(j.Pluie, i); double? mi = Meteo.A(j.Min, i), ma = Meteo.A(j.Max, i);
        P(0, UI.Texte(Meteo.Jour(j.Jour[i], i), 13, "Texte", i == 0), HorizontalAlignment.Left); P(1, UI.Icone(ji, 20), HorizontalAlignment.Left); P(2, UI.Texte(pl >= 10 ? pl + " %" : "", 11.5, "Gris"), HorizontalAlignment.Left); P(3, UI.Texte(Meteo.Degres(mi), 13, "Gris"), HorizontalAlignment.Right); P(5, UI.Texte(Meteo.Degres(ma), 13), HorizontalAlignment.Right); g.ToolTip = jm;
        if (mi != null && ma != null) { var r = new Grid { Height = 5, Margin = new Thickness(12, 0, 6, 0) }; double a = (mi.Value - bas) / ecart, z = (ma.Value - bas) / ecart; foreach (var k in new[] { a, Math.Max(.04, z - a), Math.Max(0, 1 - z) }) r.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(k, GridUnitType.Star) }); var f = new Border { CornerRadius = new CornerRadius(2.5) }; f.SetResourceReference(Border.BackgroundProperty, "Champ"); Grid.SetColumnSpan(f, 3); r.Children.Add(f); var b = new Border { CornerRadius = new CornerRadius(2.5) }; b.SetResourceReference(Border.BackgroundProperty, "Accent"); Grid.SetColumn(b, 1); r.Children.Add(b); P(4, r, HorizontalAlignment.Stretch); }
        lignes.Add(g);
      }
      var gr = UI.Groupe(lignes); gr.Margin = new Thickness(0, 12, 0, 0); corps.Children.Add(gr);

      var plus = UI.Texte("Vent " + (m.Vent == null ? "–" : Math.Round(m.Vent.Value) + " km/h") + "   ·   Humidité " + (m.Humidite == null ? "–" : Math.Round(m.Humidite.Value) + " %") + "   ·   Soleil " + Meteo.Heure(Meteo.A(j.Lever, 0)) + " à " + Meteo.Heure(Meteo.A(j.Coucher, 0)), 12.5, "Gris"); plus.TextAlignment = TextAlignment.Center; plus.Margin = new Thickness(0, 14, 0, 4); corps.Children.Add(plus);
      var src = UI.Bouton(UI.Texte((frais ? "" : "Prévisions du " + quand.ToString("d MMMM, HH:mm", new CultureInfo("fr-FR")) + "   ·   ") + "Données Open-Meteo.com", 11.5, "Gris"), () => Applis.Lancer("https://open-meteo.com/")); src.HorizontalAlignment = HorizontalAlignment.Center; src.Padding = new Thickness(8, 3, 8, 3); corps.Children.Add(src);
    }
    Button Essayer() { var b = UI.Bouton("Réessayer", () => Montrer(true), "Principal"); b.HorizontalAlignment = HorizontalAlignment.Center; b.Margin = new Thickness(0, 12, 0, 0); return b; }
  }
}
