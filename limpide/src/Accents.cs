using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Limpide {
  /// <summary>Une lettre gardée enfoncée propose ses accents : un chiffre, les flèches ou un clic pour choisir.</summary>
  static class Accents {
    public static readonly Dictionary<char, string> Table = new Dictionary<char, string> { ['A'] = "àâæäáãå", ['C'] = "ç", ['E'] = "éèêë", ['I'] = "îïíì", ['N'] = "ñ", ['O'] = "ôœöóòõ", ['U'] = "ùûüú", ['Y'] = "ÿý" };
    public static volatile bool Ouvert; public static volatile int Combien;
    [DllImport("oleacc.dll")] static extern int AccessibleObjectFromWindow(IntPtr h, uint objet, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out Accessibility.IAccessible a);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref Natif.POINT p);

    /// <summary>La place du curseur de texte, en pixels ; null si l'on n'est pas en train d'écrire.</summary>
    public static Rect? Chercher() {
      var f = Gestes.Curseur();
      if (f.curseur != IntPtr.Zero && f.rect.Bottom > f.rect.Top) { var p = new Natif.POINT { X = f.rect.Left, Y = f.rect.Top }; ClientToScreen(f.curseur, ref p); return new Rect(p.X, p.Y, 1, f.rect.Bottom - f.rect.Top); }
      foreach (var h in new[] { f.focus, Natif.GetForegroundWindow() }.Where(x => x != IntPtr.Zero).Distinct())       // navigateurs
        try { var iid = new Guid("618736E0-3C3D-11CF-810C-00AA00389B71"); if (AccessibleObjectFromWindow(h, 0xFFFFFFF8, ref iid, out var a) == 0 && a != null) { a.accLocation(out int x, out int y, out _, out int ht, 0); if (ht > 4 && (x != 0 || y != 0)) return new Rect(x, y, 1, ht); } } catch { }
      try {       // applis récentes de Windows
        var e = AutomationElement.FocusedElement; if (e == null) return null; var t = e.Current.ControlType;
        if (t != ControlType.Edit && t != ControlType.Document || !e.Current.IsEnabled) return null;
        if (e.TryGetCurrentPattern(ValuePattern.Pattern, out var v) && ((ValuePattern)v).Current.IsReadOnly) return null;
        var r = e.Current.BoundingRectangle; if (r.IsEmpty) return null;
        if (e.TryGetCurrentPattern(TextPattern.Pattern, out var tp)) { var z = ((TextPattern)tp).GetSelection(); if (z.Length > 0) { var q = z[0].GetBoundingRectangles(); if (q.Length > 0 && !q[0].IsEmpty) return q[0]; } }
        return new Rect(r.Left + 8, r.Top, 1, Math.Min(30, r.Height));
      } catch { return null; }
    }

    static Window F; static List<Button> boutons; static string choix; static int rang; static DispatcherTimer garde;
    public static void Montrer(char lettre, bool grande, Rect ou) {
      if (F != null) { F.Close(); F = null; }
      choix = grande ? Table[lettre].ToUpper(new System.Globalization.CultureInfo("fr-FR")) : Table[lettre]; rang = -1; boutons = new List<Button>();
      F = UI.Calque(true); F.Title = "Accents"; var s = new StackPanel { Orientation = Orientation.Horizontal };
      for (int i = 0; i < choix.Length; i++) {
        int n = i; var x = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center }; var a = UI.Texte(choix[i].ToString(), 19, "Herite"); a.HorizontalAlignment = HorizontalAlignment.Center; var c = UI.Texte((i + 1).ToString(), 10.5, "Herite"); c.Opacity = .65; c.HorizontalAlignment = HorizontalAlignment.Center; x.Children.Add(a); x.Children.Add(c);
        var b = UI.Bouton(x, () => Prendre(n), "Touche"); b.Width = 42; b.Height = 52; b.Padding = new Thickness(0); b.Margin = new Thickness(1); b.Focusable = false; System.Windows.Automation.AutomationProperties.SetName(b, choix[i].ToString()); Touche.SetOrigine(b, new Point(Toile.Coeur.X - choix.Length * 22 + i * 44, Toile.Coeur.Y - 26)); boutons.Add(b); s.Children.Add(b);
      }
      var fond = new Plaque { Ombre = 3, Padding = new Thickness(5), BorderThickness = new Thickness(1), Child = s }.Arrondir(10); fond.SetResourceReference(Border.BackgroundProperty, "Menu"); fond.SetResourceReference(Border.BorderBrushProperty, "Bord");
      F.Content = fond; F.Show(); fond.Measure(new Size(1000, 200)); var d = fond.DesiredSize;
      // L'échelle de l'écran où l'on écrit, qui n'est pas forcément le principal
      var m = Natif.MonitorFromPoint(new Natif.POINT { X = (int)ou.X, Y = (int)ou.Y }, 2); var z = new Natif.MONITORINFO { cbSize = Marshal.SizeOf(typeof(Natif.MONITORINFO)) }; Natif.GetMonitorInfo(m, ref z); double k = 1; try { if (Natif.GetDpiForMonitor(m, 0, out var dx, out _) == 0 && dx > 0) k = dx / 96.0; } catch { }
      int l = (int)Math.Ceiling(d.Width * k), ht = (int)Math.Ceiling(d.Height * k), px = (int)Math.Max(z.rcMonitor.Left + 4, Math.Min(ou.X - 20 * k, z.rcMonitor.Right - l - 4)), py = (int)(ou.Y - ht - 6 * k); if (py < z.rcMonitor.Top + 30 * k) py = (int)(ou.Bottom + 6 * k);
      F.Width = d.Width; F.Height = d.Height; Natif.SetWindowPos(UI.Poignee(F), IntPtr.Zero, px, py, l, ht, 0x14);
      var debut = DateTime.Now; var fen = Natif.GetForegroundWindow(); garde?.Stop(); garde = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(60) };
      garde.Tick += (o, e) => { if (!Ouvert || (DateTime.Now - debut).TotalSeconds > 8 || Natif.GetForegroundWindow() != fen || Gestes.Bas(1) && F?.IsMouseOver != true) Fermer(); }; garde.Start();
    }
    public static void Taper(int n, uint touche) {
      if (F == null) return;
      if (n >= 0) { Prendre(n); return; }
      if (touche == 0x1B) { Fermer(); return; }
      if (touche == 0x0D) { if (rang >= 0) Prendre(rang); else Fermer(); return; }
      rang = rang < 0 ? (touche == 0x27 ? 0 : choix.Length - 1) : (rang + (touche == 0x27 ? 1 : choix.Length - 1)) % choix.Length;
      for (int i = 0; i < boutons.Count; i++) boutons[i].SetResourceReference(FrameworkElement.StyleProperty, i == rang ? "ToucheClaire" : "Touche");
    }
    static void Prendre(int n) { var c = choix[n]; Fermer(); Gestes.Remplacer(c); }
    public static void Fermer() { Ouvert = false; garde?.Stop(); var f = F; F = null; f?.Close(); }
  }
}
