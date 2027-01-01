using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Threading;

namespace Limpide {
  /// <summary>Comment une appli s'ouvre. X, Y, L et H sont des parts de l'écran (0 à 1) : la règle survit à un changement d'écran.</summary>
  [DataContract] class Regle {
    [DataMember] public string Cle, Nom; [DataMember] public bool Laissee, Plein, Su; [DataMember] public double X = .15, Y = .1, L = .7, H = .8; [DataMember] public int Ecran = -1;       // -1 : l'écran où est la souris, 0 : le principal
    public Regle Copie() => (Regle)MemberwiseClone();
  }
  [DataContract] class LesRegles { [DataMember] public List<Regle> Regles = new List<Regle>(); [OnDeserialized] void Fini(StreamingContext c) { if (Regles == null) Regles = new List<Regle>(); } }

  /// <summary>Où et à quelle taille chaque appli s'ouvre : les nôtres partout, les autres quand le bureau Limpide est là.</summary>
  static class Places {
    [DllImport("user32.dll")] static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr zone, VoirEcran f, IntPtr l);
    delegate bool VoirEcran(IntPtr m, IntPtr dc, IntPtr r, IntPtr l);

    // ---- Les règles, relues si un autre de nos programmes les a changées ----
    static LesRegles e; static DateTime lu; static string Fichier => Path.Combine(Config.Dossier, "fenetres.json");
    public static LesRegles E { get { if (e == null) Actualiser(); return e; } }
    static void Actualiser() { var t = File.Exists(Fichier) ? File.GetLastWriteTimeUtc(Fichier) : DateTime.MinValue; if (e != null && t == lu) return; lu = t; e = Registre2.Lire<LesRegles>("fenetres"); }
    static void Ecrire() { try { Registre2.Ecrire("fenetres", E); lu = File.GetLastWriteTimeUtc(Fichier); } catch (Exception x) { Journal.Note("fenetres", x); } }
    public static Regle Pour(string cle) { Actualiser(); return E.Regles.FirstOrDefault(r => r.Cle == cle); }
    public static void Mettre(Regle r) { Actualiser(); int i = E.Regles.FindIndex(x => x.Cle == r.Cle); if (i < 0) E.Regles.Add(r); else E.Regles[i] = r; Ecrire(); }
    public static void Oter(string cle) { Actualiser(); E.Regles.RemoveAll(x => x.Cle == cle); Ecrire(); }

    /// <summary>La clé d'une appli : la même que nos applis soient ouvertes dans Limpide ou par leur propre .exe.</summary>
    public static string Cle(string cle) { var n = cle.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? Path.GetFileNameWithoutExtension(cle) : null; return n == null ? cle : Programme.Noms.Contains(n) ? Disposition.DockId(n) : n == "Limpide" ? ":limpide" : cle; }
    static string CleNotre => Programme.Seul == null ? ":limpide" : Disposition.DockId(Programme.Seul);

    // ---- Les écrans ----
    public static List<Natif.MONITORINFO> Ecrans() {
      var l = new List<Natif.MONITORINFO>(); EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (m, d, r, x) => { var i = new Natif.MONITORINFO { cbSize = Marshal.SizeOf(typeof(Natif.MONITORINFO)) }; if (Natif.GetMonitorInfo(m, ref i)) l.Add(i); return true; }, IntPtr.Zero);
      return l.OrderByDescending(i => i.dwFlags & 1).ThenBy(i => i.rcMonitor.Left).ThenBy(i => i.rcMonitor.Top).ToList();
    }
    public static Natif.RECT Travail(int ecran) {
      var l = Ecrans(); if (ecran >= 0 && ecran < l.Count) return l[ecran].rcWork;
      if (ecran < 0) { Natif.GetCursorPos(out var p); foreach (var i in l) if (p.X >= i.rcMonitor.Left && p.X < i.rcMonitor.Right && p.Y >= i.rcMonitor.Top && p.Y < i.rcMonitor.Bottom) return i.rcWork; }
      return l.Count > 0 ? l[0].rcWork : Natif.EcranPrincipal(out _);
    }
    /// <summary>La règle en pixels, sans jamais sortir de l'écran.</summary>
    public static Natif.RECT Calcul(Regle r, Natif.RECT t) {
      double B(double v, double a, double b) => double.IsNaN(v) ? a : Math.Max(a, Math.Min(b, v)); double l = B(r.L, .1, 1), h = B(r.H, .1, 1), x = B(r.X, 0, 1 - l), y = B(r.Y, 0, 1 - h);
      return new Natif.RECT { Left = t.Left + (int)Math.Round(x * t.L), Top = t.Top + (int)Math.Round(y * t.H), Right = t.Left + (int)Math.Round((x + l) * t.L), Bottom = t.Top + (int)Math.Round((y + h) * t.H) };
    }
    /// <summary>Ce qu'on voit d'une fenêtre, sans le bord invisible que Windows ajoute autour.</summary>
    static Natif.RECT Vue(IntPtr h) { Natif.GetWindowRect(h, out var r); try { if (!Natif.IsIconic(h) && Natif.DwmGetWindowAttribute(h, 9, out Natif.RECT v, 16) == 0 && v.L > 0) return v; } catch { } return r; }
    /// <summary>La place d'une fenêtre ouverte, écrite dans r. Faux si elle est réduite.</summary>
    public static bool Lue(IntPtr h, Regle r) {
      if (!Natif.IsWindow(h) || Natif.IsIconic(h)) return false; var v = Vue(h); int cx = (v.Left + v.Right) / 2, cy = (v.Top + v.Bottom) / 2; var l = Ecrans(); int n = l.FindIndex(i => cx >= i.rcMonitor.Left && cx < i.rcMonitor.Right && cy >= i.rcMonitor.Top && cy < i.rcMonitor.Bottom); if (n < 0) return false;
      r.Ecran = n; r.Plein = Natif.IsZoomed(h); r.Su = true; if (r.Plein) return true; var t = l[n].rcWork; double R(double x) => Math.Round(x, 4); r.X = R((double)(v.Left - t.Left) / t.L); r.Y = R((double)(v.Top - t.Top) / t.H); r.L = R((double)v.L / t.L); r.H = R((double)v.H / t.H); return true;
    }

    // ---- Poser ----
    const uint Sans = 0x4 | 0x10;       // sans changer l'ordre ni l'activation
    static bool Poser(IntPtr h, Regle r, bool nous, int decale = 0) {
      if (Natif.IsIconic(h) || r.Laissee && !r.Su) return true; var t = Travail(r.Ecran); var c = Calcul(r, t); uint f = Sans | (nous ? 0u : 0x4000u); bool agrandie = Natif.IsZoomed(h);
      int st = Natif.GetWindowLong(h, -16); bool souple = nous || (st & 0x50000) != 0; Natif.GetWindowRect(h, out var b); bool ici = (b.Left + b.Right) / 2 >= t.Left && (b.Left + b.Right) / 2 < t.Right && (b.Top + b.Bottom) / 2 >= t.Top && (b.Top + b.Bottom) / 2 < t.Bottom;
      if (r.Plein && souple) { if (agrandie && ici) return true; if (!ici || nous) { if (agrandie) Natif.ShowWindowAsync(h, 4); Natif.SetWindowPos(h, IntPtr.Zero, t.Left + t.L / 8, t.Top + t.H / 8, t.L * 3 / 4, t.H * 3 / 4, f); } if (!nous) Natif.ShowWindowAsync(h, 3); return false; }
      if (agrandie) { Natif.ShowWindowAsync(h, 4); Natif.GetWindowRect(h, out b); }
      if (!souple) { int x = r.Plein ? t.Left + (t.L - b.L) / 2 : c.Left + (c.L - b.L) / 2, y = r.Plein ? t.Top + (t.H - b.H) / 2 : c.Top + (c.H - b.H) / 2; x = Math.Max(t.Left, Math.Min(x, t.Right - b.L)); y = Math.Max(t.Top, Math.Min(y, t.Bottom - b.H)); if (Math.Abs(x - b.Left) < 3 && Math.Abs(y - b.Top) < 3) return true; Natif.SetWindowPos(h, IntPtr.Zero, x, y, 0, 0, f | 1); return false; }       // taille fixe : on la déplace seulement
      if (!nous) { var v = Vue(h); if (!agrandie && Math.Abs(v.Left - c.Left) < 3 && Math.Abs(v.Top - c.Top) < 3 && Math.Abs(v.Right - c.Right) < 3 && Math.Abs(v.Bottom - c.Bottom) < 3) return true; if (!agrandie && Math.Abs(v.Left - b.Left) < 30 && Math.Abs(v.Right - b.Right) < 30) { c.Left -= v.Left - b.Left; c.Top -= v.Top - b.Top; c.Right += b.Right - v.Right; c.Bottom += b.Bottom - v.Bottom; } }
      for (int i = 0; i < (ici ? 1 : 2); i++) Natif.SetWindowPos(h, IntPtr.Zero, c.Left + decale, c.Top + decale, c.L, c.H, f);       // deux fois d'un écran à l'autre : l'échelle change en route
      return false;
    }
    /// <summary>Applique tout de suite à une fenêtre ouverte.</summary>
    public static void Essayer(IntPtr h, Regle r) { bool nous = Notres.Contains(h); if (nous && HwndDe(h) is Window w) { w.WindowState = WindowState.Normal; Poser(h, r, true); if (r.Plein) w.WindowState = WindowState.Maximized; } else { Poser(h, r, false); Surveiller(h, r); } }
    static Window HwndDe(IntPtr h) => Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => UI.Poignee(w) == h);

    // ---- Nos fenêtres ----
    static readonly List<IntPtr> Notres = new List<IntPtr>();
    /// <summary>À appeler avant de montrer une de nos fenêtres.</summary>
    public static void Suivre(Window w, string cle = null) {
      cle = cle ?? CleNotre; var r = Pour(cle); bool pose = r != null && (!r.Laissee || r.Su); if (pose) { w.WindowStartupLocation = WindowStartupLocation.Manual; w.Left = w.Top = 0; if (r.Plein) w.Loaded += (s, x) => w.WindowState = WindowState.Maximized; } IntPtr h = IntPtr.Zero;
      w.SourceInitialized += (s, x) => { h = UI.Poignee(w); Notres.Add(h); if (!pose) return; int deja = r.Laissee && !r.Plein ? Application.Current.Windows.OfType<Window>().Count(o => o != w && o.GetType() == w.GetType() && o.IsVisible && (w as Atelier)?.Id == (o as Atelier)?.Id) : 0; Poser(h, r, true, deja % 6 * 28); };
      w.Closing += (s, x) => { var q = Pour(cle); if (q == null || !q.Laissee || h == IntPtr.Zero) return; var n = q.Copie(); if (Lue(h, n)) Mettre(n); }; w.Closed += (s, x) => Notres.Remove(h);
    }

    // ---- Les fenêtres des autres ----
    static readonly Dictionary<IntPtr, DateTime> vues = new Dictionary<IntPtr, DateTime>(); static readonly Dictionary<IntPtr, (Regle r, int tour)> aVoir = new Dictionary<IntPtr, (Regle, int)>(); static DispatcherTimer t;
    public static void Commencer() { vues.Clear(); Natif.EnumWindows((h, p) => { if (Natif.IsWindowVisible(h)) vues[h] = DateTime.MinValue; return true; }, IntPtr.Zero); }       // ce qui est déjà ouvert ne bouge pas
    public static void Finir() { vues.Clear(); aVoir.Clear(); t?.Stop(); }
    public static bool Utile(IntPtr h) => E.Regles.Count > 0 && !vues.ContainsKey(h);
    /// <summary>L'utilisateur prend la fenêtre en main : on n'y touche plus.</summary>
    public static void Prise(IntPtr h) => aVoir.Remove(h);
    public static void Arrivee(Fenetre f) {
      if (vues.ContainsKey(f.H) || Applis.Toutes.Count == 0) return; var cle = Cle(f.Cle); if (cle == "") return; vues[f.H] = DateTime.UtcNow; if (cle[0] == ':' || Gestes.Bas(1)) return;       // les nôtres se placent toutes seules ; et un onglet qu'on détache à la souris reste sous la souris
      var r = Pour(cle); if (r == null || (Natif.GetWindowLong(f.H, -16) & 0xC40000) == 0) return; if (Poser(f.H, r, false)) return; Surveiller(f.H, r);
    }
    /// <summary>Certaines applis se replacent elles-mêmes juste après s'être ouvertes : on repasse deux fois, pas plus.</summary>
    static void Surveiller(IntPtr h, Regle r) { aVoir[h] = (r, 0); if (t == null) { t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) }; t.Tick += (s, x) => { foreach (var k in aVoir.Keys.ToList()) { var (q, n) = aVoir[k]; if (!Natif.IsWindow(k) || n >= 3) { aVoir.Remove(k); continue; } aVoir[k] = (q, n + 1); if (n != 1) Poser(k, q, false); } if (aVoir.Count == 0) t.Stop(); }; } t.Start(); }
    public static void Relire(List<Fenetre> l) {
      if (E.Regles.Count > 0) foreach (var f in l) Arrivee(f); else foreach (var f in l) if (!vues.ContainsKey(f.H)) vues[f.H] = DateTime.MinValue; foreach (var h in vues.Keys.Where(h => !Natif.IsWindow(h)).ToList()) vues.Remove(h);
      var a = l.FirstOrDefault(f => f.H == Fenetres.Active); if (a == null || Fenetres.PleinEcran || E.Regles.All(r => !r.Laissee) || !vues.TryGetValue(a.H, out var q) || (DateTime.UtcNow - q).TotalSeconds < 2.5 || aVoir.ContainsKey(a.H) || Gestes.Bas(1)) return;
      var cle = Cle(a.Cle); if (cle == "" || cle[0] == ':' || (Natif.GetWindowLong(a.H, -16) & 0x50000) == 0) return; var v = Pour(cle); if (v == null || !v.Laissee) return; var n = v.Copie(); if (!Lue(a.H, n)) return;
      if (!v.Su || n.Plein != v.Plein || n.Ecran != v.Ecran || Math.Abs(n.X - v.X) + Math.Abs(n.Y - v.Y) + Math.Abs(n.L - v.L) + Math.Abs(n.H - v.H) > .004) Mettre(n);
    }

    // ---- L'interface ----
    static readonly (string nom, double x, double y, double l, double h)[] Zones = { ("Tout l'écran", 0, 0, 1, 1), ("Moitié gauche", 0, 0, .5, 1), ("Moitié droite", .5, 0, .5, 1), ("Moitié haute", 0, 0, 1, .5), ("Moitié basse", 0, .5, 1, .5), ("Grand, au milieu", .1, .07, .8, .86), ("Petit, au milieu", .28, .2, .44, .6),
      ("En haut à gauche", 0, 0, .5, .5), ("En haut à droite", .5, 0, .5, .5), ("En bas à gauche", 0, .5, .5, .5), ("En bas à droite", .5, .5, .5, .5), ("Tiers gauche", 0, 0, 1 / 3.0, 1), ("Tiers du milieu", 1 / 3.0, 0, 1 / 3.0, 1), ("Tiers droit", 2 / 3.0, 0, 1 / 3.0, 1) };
    static bool Pareil(Regle r, (string nom, double x, double y, double l, double h) z) => Math.Abs(r.X - z.x) + Math.Abs(r.Y - z.y) + Math.Abs(r.L - z.l) + Math.Abs(r.H - z.h) < .012;
    public static string Dit(Regle r) {
      if (r == null) return "Windows décide"; if (r.Laissee) return "Là où tu l'as laissée"; var z = Zones.FirstOrDefault(x => Pareil(r, x)); var t = r.Plein ? "Tout l'écran" : z.nom ?? $"Sur mesure, {r.L * 100:0} % de large et {r.H * 100:0} % de haut"; return t + (r.Ecran > 0 ? ", écran " + (r.Ecran + 1) : r.Ecran == 0 && Ecrans().Count > 1 ? ", écran principal" : "");
    }
    public static FrameworkElement Image(string cle, double c) {
      if (cle == ":limpide") return UI.Logo(out _, c); if (cle.StartsWith(":")) return UI.Icone(Disposition.ParDock(cle)?.Ic ?? "fenetres", c); var i = new Image { Width = c, Height = c }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); Applis.Icone(cle, x => i.Source = x); return i;
    }
    /// <summary>Nos applis d'abord, puis celles qui sont ouvertes, puis toutes les autres.</summary>
    static List<(string cle, string nom)> Choix() {
      var l = new List<(string, string)> { (":limpide", "Limpide") }; l.AddRange(Disposition.Tous.Where(b => Programme.Noms.Contains(b.Id) && Fonctions.Active(b.Id) && (Programme.Seul != null || b.Id != "Entretien" && b.Id != "Recopie")).OrderBy(b => b.Nom, StringComparer.CurrentCultureIgnoreCase).Select(b => (Disposition.DockId(b.Id), b.Nom))); var ouv = Fenetres.Ouvertes.Select(f => (Cle(f.Cle), f.Appli?.Nom ?? Applis.NomExe(f.Exe))).Where(x => x.Item1 != "" && x.Item1[0] != ':').ToList(); if (Programme.Seul == null) l = ouv.Concat(l).Concat(Applis.Toutes.Select(a => (a.Id, a.Nom))).ToList(); return l.GroupBy(x => x.Item1).Select(g => g.First()).ToList();
    }
    public static void Page(StackPanel s, Action refaire) {
      Actualiser(); var x = UI.Texte("Choisis où chaque appli s'ouvre, à quelle taille et sur quel écran." + (Programme.Seul != null ? "" : Config.I.BureauActif ? " Ce qui est déjà ouvert ne bouge pas." : " Les applis de Limpide suivent toujours ce choix. Pour les autres, il faut que le bureau Limpide soit activé."), 13.5, "Gris"); x.Margin = new Thickness(0, -6, 0, 16); x.LineHeight = 20; s.Children.Add(x);
      if (E.Regles.Count > 0) s.Children.Add(UI.Groupe(E.Regles.OrderBy(r => r.Nom, StringComparer.CurrentCultureIgnoreCase).Select(r => {
        var d = new StackPanel { Orientation = Orientation.Horizontal }; var m = UI.Bouton("Modifier", () => Editer(r.Cle, r.Nom, refaire), "Second"); System.Windows.Automation.AutomationProperties.SetName(m, "Modifier " + r.Nom); d.Children.Add(m); var c = UI.Bouton(UI.Icone("croix", 13), () => { Oter(r.Cle); refaire(); }); c.Width = 32; c.Height = 32; c.Padding = new Thickness(0); c.Margin = new Thickness(6, 0, 0, 0); c.ToolTip = "Oublier"; System.Windows.Automation.AutomationProperties.SetName(c, "Oublier " + r.Nom); d.Children.Add(c);
        return (UIElement)UI.Ligne(Image(r.Cle, 26), r.Nom, Dit(r), d); })));
      s.Children.Add(Atelier.Rubrique("Ajouter une appli")); var champ = Atelier.Champ("Chercher une appli", out var cadre); s.Children.Add(cadre); var liste = new ContentControl { Focusable = false, Margin = new Thickness(0, 10, 0, 0) }; s.Children.Add(liste); var tous = Choix();
      void Montrer() { var q = Applis.Simplifier(champ.Text); var l = tous.Where(a => E.Regles.All(r => r.Cle != a.cle) && (q == "" || Applis.Simplifier(a.nom).Contains(q))).Take(q == "" ? 16 : 20).ToList(); if (l.Count == 0) { liste.Content = UI.Texte("Aucune appli de ce nom.", 13, "Gris"); return; } liste.Content = UI.Groupe(l.Select(a => { var b = UI.Bouton("Choisir", () => Editer(a.cle, a.nom, refaire), "Second"); System.Windows.Automation.AutomationProperties.SetName(b, "Choisir la place de " + a.nom); return (UIElement)UI.Ligne(Image(a.cle, 26), a.nom, null, b); })); }
      champ.TextChanged += (o, a) => Montrer(); Montrer();
    }

    /// <summary>La petite fenêtre où l'on dessine la place d'une appli.</summary>
    public static void Editer(string cle, string nom, Action fini = null) {
      var r = Pour(cle)?.Copie() ?? new Regle { Cle = cle, Nom = nom }; var ouverte = Fenetres.Ouvertes.FirstOrDefault(f => Cle(f.Cle) == cle)?.H ?? IntPtr.Zero; int mode = r.Laissee ? 1 : 2; var ecrans = Ecrans();
      var w = new Window { Title = "Place de " + nom, Width = 620, SizeToContent = SizeToContent.Height, WindowStartupLocation = WindowStartupLocation.CenterScreen, WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, FontFamily = UI.Police, FontSize = 13, UseLayoutRounding = true, Icon = Programme.Logo }; w.SetResourceReference(Control.BackgroundProperty, "Fond"); w.SetResourceReference(Control.ForegroundProperty, "Texte"); if (Application.Current.Windows.OfType<Window>().FirstOrDefault(o => o.IsActive && (o is Principal || o is Parametres)) is Window pa) { w.Owner = pa; w.WindowStartupLocation = WindowStartupLocation.CenterOwner; }
      WindowChrome.SetWindowChrome(w, new WindowChrome { CaptionHeight = 52, CornerRadius = new CornerRadius(0), GlassFrameThickness = new Thickness(0, 0, 0, 1), ResizeBorderThickness = new Thickness(0), UseAeroCaptionButtons = false }); w.SourceInitialized += (s, a) => { int v = 2; try { Natif.DwmSetWindowAttribute(UI.Poignee(w), 33, ref v, 4); } catch { } }; w.PreviewKeyDown += (s, a) => { if (a.Key == Key.Escape) { a.Handled = true; w.Close(); } };
      var p = new StackPanel { Margin = new Thickness(21, 15, 21, 19) }; var tour = new Border { BorderThickness = new Thickness(1), Child = p }; tour.SetResourceReference(Border.BorderBrushProperty, "Bord"); w.Content = tour; var tete = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 14) }; var im = Image(cle, 24); im.Margin = new Thickness(0, 0, 10, 0); tete.Children.Add(im); tete.Children.Add(UI.Texte("Comment s'ouvre " + nom, 17, "Texte", true)); p.Children.Add(tete);
      Button B(string t, Action a, double marge = 6) { var b = UI.Bouton(t, a, "Second"); b.Height = 32; b.Padding = new Thickness(13, 0, 13, 0); b.Margin = new Thickness(0, 0, marge, 0); return b; }
      var modes = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 14) }; p.Children.Add(modes); var choix = new StackPanel(); p.Children.Add(choix); var aide = UI.Texte("", 13, "Gris"); aide.LineHeight = 19; p.Children.Add(aide);
      // L'écran en petit
      double lar = 420, haut = Math.Max(150, Math.Min(300, lar * Travail(r.Ecran).H / Math.Max(1, Travail(r.Ecran).L))); var toile = new Canvas { Width = lar, Height = haut, Background = Brushes.Transparent, Focusable = true, ClipToBounds = true }; System.Windows.Automation.AutomationProperties.SetName(toile, "Place sur l'écran"); var ecran = new Rainure { Width = lar + 8, Height = haut + 8, Padding = new Thickness(3), Child = toile, HorizontalAlignment = HorizontalAlignment.Left }.Arrondir(7); ecran.SetResourceReference(Border.BackgroundProperty, "Champ");
      var fen = new Plaque { BorderThickness = new Thickness(1.5), Ombre = 2, Cursor = Cursors.SizeAll }.Arrondir(7); fen.SetResourceReference(Border.BackgroundProperty, "Carte"); fen.SetResourceReference(Border.BorderBrushProperty, "Accent"); var dans = new Grid(); var ic = Image(cle, 30); ic.HorizontalAlignment = HorizontalAlignment.Center; ic.VerticalAlignment = VerticalAlignment.Center; dans.Children.Add(ic); fen.Child = dans; toile.Children.Add(fen);
      var coin = new Border { Width = 18, Height = 18, Background = Brushes.Transparent, Cursor = Cursors.SizeNWSE, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Child = new System.Windows.Shapes.Path { Data = Geometry.Parse("M4,14 L14,4 M9,14 L14,9"), StrokeThickness = 1.6 } }; ((System.Windows.Shapes.Path)coin.Child).SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "Gris"); dans.Children.Add(coin);
      var lt = Atelier.Champ("Largeur", out var lc); var ht = Atelier.Champ("Hauteur", out var hc); bool seul = false; var zones = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) }; var boutons = new List<(Button b, int i)>(); Button essai = null;
      void Dessiner(bool champs = true) {
        for (int i = 0; i < modes.Children.Count; i++) ((Button)modes.Children[i]).SetResourceReference(FrameworkElement.StyleProperty, i == mode ? "Principal" : "Second"); choix.Visibility = mode == 2 ? Visibility.Visible : Visibility.Collapsed; if (essai != null) essai.Visibility = mode == 2 && Natif.IsWindow(ouverte) ? Visibility.Visible : Visibility.Collapsed;
        aide.Text = mode == 0 ? "Windows, ou l'appli elle-même, choisit comme d'habitude." : mode == 1 ? "L'appli revient à l'endroit et à la taille qu'elle avait la dernière fois." : ""; aide.Visibility = mode == 2 ? Visibility.Collapsed : Visibility.Visible;
        double x = r.Plein ? 0 : r.X, y = r.Plein ? 0 : r.Y, l = r.Plein ? 1 : r.L, h = r.Plein ? 1 : r.H; Canvas.SetLeft(fen, x * lar); Canvas.SetTop(fen, y * haut); fen.Width = Math.Max(20, l * lar); fen.Height = Math.Max(16, h * haut); ic.Visibility = fen.Height < 46 ? Visibility.Hidden : Visibility.Visible;
        foreach (var (b, i) in boutons) b.SetResourceReference(FrameworkElement.StyleProperty, (i == 0 ? r.Plein : !r.Plein && Pareil(r, Zones[i])) ? "ToucheClaire" : "Touche"); if (!champs) return; var t = Travail(r.Ecran); seul = true; lt.Text = Math.Round(l * t.L).ToString(); ht.Text = Math.Round(h * t.H).ToString(); seul = false;
      }
      modes.Children.Add(B("Windows décide", () => { mode = 0; Dessiner(); })); modes.Children.Add(B("Là où je l'ai laissée", () => { mode = 1; Dessiner(); })); modes.Children.Add(B("Toujours ici", () => { mode = 2; Dessiner(); }));
      // Glisser la fenêtre ou son coin, collée à une grille
      double Cran(double v) => Math.Round(v * 24) / 24; Point dep = default; Regle avant = null; bool taille = false;
      fen.MouseLeftButtonDown += (s, a) => { taille = coin.IsMouseOver; if (r.Plein) { r.Plein = false; r.X = r.Y = 0; r.L = r.H = 1; } dep = a.GetPosition(toile); avant = r.Copie(); fen.CaptureMouse(); toile.Focus(); a.Handled = true; };
      fen.MouseMove += (s, a) => { if (avant == null) return; var q = a.GetPosition(toile) - dep; double dx = q.X / lar, dy = q.Y / haut; if (taille) { r.L = Math.Max(4 / 24.0, Math.Min(1 - r.X, Cran(avant.X + avant.L + dx) - r.X)); r.H = Math.Max(4 / 24.0, Math.Min(1 - r.Y, Cran(avant.Y + avant.H + dy) - r.Y)); } else { r.X = Math.Max(0, Math.Min(1 - r.L, Cran(avant.X + dx))); r.Y = Math.Max(0, Math.Min(1 - r.H, Cran(avant.Y + dy))); } Dessiner(); };
      fen.MouseLeftButtonUp += (s, a) => { avant = null; fen.ReleaseMouseCapture(); }; fen.LostMouseCapture += (s, a) => avant = null;
      toile.KeyDown += (s, a) => { int dx = a.Key == Key.Left ? -1 : a.Key == Key.Right ? 1 : 0, dy = a.Key == Key.Up ? -1 : a.Key == Key.Down ? 1 : 0; if (dx == 0 && dy == 0) return; a.Handled = true; if (r.Plein) { r.Plein = false; r.X = r.Y = 0; r.L = r.H = 1; } const double c = 1 / 24.0; if (Keyboard.Modifiers == ModifierKeys.Shift) { r.L = Math.Max(4 * c, Math.Min(1 - r.X, r.L + dx * c)); r.H = Math.Max(4 * c, Math.Min(1 - r.Y, r.H + dy * c)); } else { r.X = Math.Max(0, Math.Min(1 - r.L, r.X + dx * c)); r.Y = Math.Max(0, Math.Min(1 - r.H, r.Y + dy * c)); } Dessiner(); };
      void Ecrit(object s, TextChangedEventArgs a) { if (seul) return; var t = Travail(r.Ecran); if (!double.TryParse(lt.Text, out var l) || !double.TryParse(ht.Text, out var h) || l < 200 || h < 150) return; r.Plein = false; r.L = Math.Min(1, l / t.L); r.H = Math.Min(1, h / t.H); r.X = Math.Max(0, Math.Min(r.X, 1 - r.L)); r.Y = Math.Max(0, Math.Min(r.Y, 1 - r.H)); Dessiner(false); } lt.TextChanged += Ecrit; ht.TextChanged += Ecrit;
      var rang = new StackPanel { Orientation = Orientation.Horizontal }; rang.Children.Add(ecran); var cote = new StackPanel { Width = 130, Margin = new Thickness(14, 0, 0, 0) }; cote.Children.Add(UI.Texte("Largeur, en pixels", 12, "Gris")); lc.Margin = new Thickness(0, 5, 0, 12); cote.Children.Add(lc); cote.Children.Add(UI.Texte("Hauteur, en pixels", 12, "Gris")); hc.Margin = new Thickness(0, 5, 0, 12); cote.Children.Add(hc);
      if (Natif.IsWindow(ouverte)) { var b = UI.Bouton(new TextBlock { Text = "Prendre sa place actuelle", TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center }, () => { Lue(ouverte, r); if (ecrans.Count < 2) r.Ecran = -1; Dessiner(); }, "Second"); b.Height = 50; System.Windows.Automation.AutomationProperties.SetName(b, "Prendre sa place actuelle"); cote.Children.Add(b); } rang.Children.Add(cote); choix.Children.Add(rang);
      for (int i = 0; i < Zones.Length; i++) { int n = i; var z = Zones[i]; var mini = new Grid { Width = 40, Height = 26 }; var bord = new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(3), Opacity = .6 }; bord.SetBinding(Border.BorderBrushProperty, new System.Windows.Data.Binding("Foreground") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(Button), 1) }); mini.Children.Add(bord); var plein = new Border { CornerRadius = new CornerRadius(2), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(3 + z.x * 34, 3 + z.y * 20, 0, 0), Width = z.l * 34, Height = z.h * 20 }; plein.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Foreground") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(Button), 1) }); mini.Children.Add(plein);
        var b = UI.Bouton(mini, () => { r.Plein = n == 0; r.X = z.x; r.Y = z.y; r.L = z.l; r.H = z.h; Dessiner(); }, "Touche"); b.Width = 58; b.Height = 42; b.Padding = new Thickness(0); b.Margin = new Thickness(0, 0, 6, 6); b.ToolTip = z.nom; System.Windows.Automation.AutomationProperties.SetName(b, z.nom); zones.Children.Add(b); boutons.Add((b, i)); } choix.Children.Add(zones);
      if (ecrans.Count > 1) { var le = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) }; var t = UI.Texte("Sur quel écran", 13, "Gris"); t.Margin = new Thickness(0, 0, 10, 0); le.Children.Add(t); var be = new List<(Button, int)>(); void Lequel() { foreach (var (b, i) in be) b.SetResourceReference(FrameworkElement.StyleProperty, i == r.Ecran ? "Principal" : "Second"); } for (int i = -1; i < ecrans.Count; i++) { int n = i; var b = B(i < 0 ? "Où est la souris" : i == 0 ? "Principal" : "Écran " + (i + 1), () => { r.Ecran = n; Lequel(); Dessiner(); }); be.Add((b, i)); le.Children.Add(b); } Lequel(); choix.Children.Add(le); }
      var bas = new DockPanel { Margin = new Thickness(0, 18, 0, 0), LastChildFill = false }; essai = B("Essayer maintenant", () => Essayer(ouverte, r)); bas.Children.Add(essai); var ok = UI.Bouton("Enregistrer", () => { if (mode == 0) Oter(cle); else { r.Laissee = mode == 1; if (mode == 1 && !r.Su && Natif.IsWindow(ouverte)) Lue(ouverte, r); Mettre(r); } w.Close(); fini?.Invoke(); }, "Principal"); ok.Height = 32; DockPanel.SetDock(ok, Dock.Right); bas.Children.Add(ok); var an = B("Annuler", w.Close, 8); DockPanel.SetDock(an, Dock.Right); bas.Children.Add(an); p.Children.Add(bas);
      Dessiner(); w.Show(); w.Activate(); Natif.SetForegroundWindow(UI.Poignee(w));
    }
  }
}
