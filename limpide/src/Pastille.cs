using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Limpide {
  /// <summary>Une icône en couleur : le dessin au trait, en blanc, sur un carré arrondi en dégradé.</summary>
  sealed class Pastille : FrameworkElement {
    static readonly Dictionary<string, (string haut, string bas)> Couleurs = new Dictionary<string, (string, string)> {
      ["wifi"] = ("#45B4FF", "#1673F5"), ["cable"] = ("#45B4FF", "#1673F5"), ["coupe"] = ("#9AA3B5", "#667085"), ["navigateur"] = ("#2FC6FF", "#B13DFF"), ["monde"] = ("#3FC8FF", "#2463F5"), ["web"] = ("#3FC8FF", "#2463F5"), ["bluetooth"] = ("#5B9BFF", "#2F55EA"), ["ecran"] = ("#9A7BFF", "#5B36E8"), ["clavier"] = ("#B07CFF", "#7A35E5"), ["lune"] = ("#7F78FF", "#3F33CF"),
      ["son"] = ("#FF7EB0", "#F0306F"), ["musique"] = ("#FF6E8E", "#F52A5A"), ["palette"] = ("#FF8AC0", "#F2508F"), ["pinceau"] = ("#FF9F6B", "#F0518A"), ["image"] = ("#FFB65C", "#FF6A5B"), ["film"] = ("#FF7C6B", "#E23663"), ["etoile"] = ("#FFCF4A", "#FF9420"), ["eclair"] = ("#FFC93C", "#FF8A1E"), ["soleil"] = ("#FFC44D", "#FF8430"), ["eclaircie"] = ("#56C4FF", "#2B86F5"),
      ["horloge"] = ("#FFAE4A", "#F5702A"), ["agenda"] = ("#FF7D6E", "#E93B4B"), ["dock"] = ("#3ED9E8", "#1598D6"), ["fenetres"] = ("#43D1F0", "#1E8BE6"), ["grille"] = ("#8C8BFF", "#5A4CF0"), ["centre"] = ("#6FA0FF", "#4657EE"), ["recopie"] = ("#3FE0C0", "#10A9A6"), ["envoi"] = ("#46E0A8", "#12AE93"), ["sante"] = ("#FF7A85", "#E8305A"), ["balai"] = ("#5FE08A", "#17B26A"),
      ["plume"] = ("#74E07A", "#22AD62"), ["maj"] = ("#4FD8A0", "#14A37F"), ["bouclier"] = ("#4ED0B4", "#168F9E"), ["magasin"] = ("#4DB2FF", "#2667F2"), ["disque"] = ("#8FA6C8", "#54698F"), ["puce"] = ("#7FB0C9", "#3F7795"), ["reglages"] = ("#8E9BB8", "#566283"), ["retour"] = ("#F0A868", "#CF6B3A"), ["dossier"] = ("#5DBBFF", "#2A80EC"), ["corbeille"] = ("#A4AEC2", "#6A768F"),
      ["main"] = ("#FFA3C7", "#E85C9B"), ["accueil"] = ("#FF9E5E", "#F2557A"), ["imprimante"] = ("#62B2D8", "#2E77AE"), ["acces"] = ("#4C9DFF", "#2159E6"), ["concentration"] = ("#9C7BFF", "#6A3BE6"), ["capture"] = ("#FF8F6B", "#EE4B6A"), ["tasse"] = ("#E0A06A", "#B5683C"), ["terminal"] = ("#5B6478", "#2B3244"), ["calcul"] = ("#FFA04D", "#F0692B"), ["note"] = ("#FFD257", "#F7A21E"), ["courrier"] = ("#4FB4FF", "#2F6BF0"),
      ["camera"] = ("#8792A8", "#4A556E"), ["micro"] = ("#FF7E7E", "#DC3950"), ["manette"] = ("#5FDB7C", "#1E9E57"), ["raccourcis"] = ("#FF86B4", "#8A4DF0"), ["piles"] = ("#6FD3FF", "#3D84F0"), ["sauvegarde"] = ("#48DCA0", "#1798A0"), ["signer"] = ("#FF8A7A", "#E6455F"), ["taches"] = ("#5FE0B0", "#1C9C8C"), ["loupe"] = ("#7FB4FF", "#4A6CF2"), ["epingle"] = ("#FF8B6E", "#E5484D"), ["cle"] = ("#FFC766", "#E98E2C"), ["cacher"] = ("#98A2B8", "#626D86"), ["texte"] = ("#8F9BFF", "#5B5BEA"), ["livre"] = ("#FFAA5E", "#EF6F3A") };
    static readonly string[] Reste = { "etoile", "wifi", "son", "balai", "ecran", "recopie", "horloge", "palette" }; static readonly Dictionary<string, Brush> faits = new Dictionary<string, Brush>();
    public static Brush Teinte(string ic) {
      if (faits.TryGetValue(ic, out var b)) return b; if (!Couleurs.TryGetValue(ic, out var c)) { int n = 0; foreach (var x in ic) n = (n * 31 + x) & 0xFFFF; c = Couleurs[Reste[n % Reste.Length]]; }
      var g = new LinearGradientBrush((Color)ColorConverter.ConvertFromString(c.haut), (Color)ColorConverter.ConvertFromString(c.bas), 65); g.Freeze(); return faits[ic] = g;
    }
    static readonly Brush reflet = Reflet(); static Brush Reflet() { var g = new LinearGradientBrush(Color.FromArgb(0x42, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90); g.Freeze(); return g; }
    static readonly Pen bord = Bord(); static Pen Bord() { var p = new Pen(new SolidColorBrush(Color.FromArgb(0x38, 255, 255, 255)), 1); p.Freeze(); return p; }
    readonly string ic; readonly Geometry trace; readonly bool rond; Brush teinte;
    /// <summary>taille : NaN pour remplir la place donnée. rond : un disque.</summary>
    public Pastille(string ic, double taille = double.NaN, bool rond = false, Brush teinte = null) { this.ic = ic; this.rond = rond; this.teinte = teinte; trace = UI.Trace(ic); IsHitTestVisible = false; if (!double.IsNaN(taille)) Width = Height = taille; }
    protected override Size MeasureOverride(Size c) { double t = Math.Min(double.IsInfinity(c.Width) ? 40 : c.Width, double.IsInfinity(c.Height) ? 40 : c.Height); return new Size(t, t); }
    static ImageSource planete; static bool cherchee;
    /// <summary>Le logo du navigateur, le même que celui de Navigateur.exe.</summary>
    public static ImageSource Planete { get { if (!cherchee) { cherchee = true; try { var b = new System.Windows.Media.Imaging.BitmapImage(); b.BeginInit(); b.UriSource = new Uri("pack://application:,,,/navigateur.png"); b.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad; b.EndInit(); b.Freeze(); planete = b; } catch (System.IO.IOException) { } } return planete; } }       // absent des petites applis qui n'en ont pas besoin
    protected override void OnRender(DrawingContext d) {
      double t = Math.Min(ActualWidth, ActualHeight); if (t < 4) return; double x = (ActualWidth - t) / 2, y = (ActualHeight - t) / 2, coin = rond ? t / 2 : t * .25 * Math.Max(.6, Theme.Actuel.Arrondi); var z = new Rect(x, y, t, t);
      if (ic == "navigateur" && !rond && Planete is ImageSource pl) { RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality); double m = t / 30; d.DrawImage(pl, new Rect(x - m, y - m, t + 2 * m, t + 2 * m)); return; }
      d.DrawRoundedRectangle(teinte ?? Teinte(ic), null, z, coin, coin); d.DrawRoundedRectangle(reflet, null, new Rect(x, y, t, t * .55), coin, Math.Min(coin, t * .27)); z.Inflate(-.5, -.5); d.DrawRoundedRectangle(null, bord, z, coin, coin);
      double k = t * .6 / 24; d.PushTransform(new MatrixTransform(k, 0, 0, k, x + t * .2, y + t * .2)); var p = new Pen(Brushes.White, 1.9) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }; p.Freeze(); d.DrawGeometry(null, p, trace); d.Pop();
    }
    /// <summary>L'icône d'une appli ou d'un bouton : en couleur, ou au trait si on préfère.</summary>
    public static FrameworkElement Appli(string ic) => Config.I.Couleurs ? new Pastille(ic) : UI.Icone(ic, double.NaN, "Texte", 1.3);
  }

  /// <summary>La molette fait glisser la page au lieu de la faire sauter de trois lignes.</summary>
  sealed class Glisse {
    readonly ScrollViewer v; double vise; long avant; bool court;
    Glisse(ScrollViewer v) { this.v = v; v.PreviewMouseWheel += Molette; v.Unloaded += (s, e) => Finir(); }
    public static ScrollViewer Poser(ScrollViewer v) { new Glisse(v); return v; }
    void Molette(object s, MouseWheelEventArgs e) {
      if (Keyboard.Modifiers != ModifierKeys.None || v.ScrollableHeight <= 0) return;
      for (var o = e.OriginalSource as DependencyObject; o != null && o != v; o = o is Visual ? VisualTreeHelper.GetParent(o) : LogicalTreeHelper.GetParent(o)) if (o is ScrollViewer d && d.ScrollableHeight > 0) return;       // une liste dans la page garde sa molette
      e.Handled = true; int l = SystemParameters.WheelScrollLines; double pas = l < 0 ? v.ViewportHeight * .9 : Math.Max(1, l) * 46; if (!court) vise = v.VerticalOffset;
      vise = Math.Max(0, Math.Min(v.ScrollableHeight, vise - e.Delta / 120.0 * pas)); if (!SystemParameters.ClientAreaAnimation) { v.ScrollToVerticalOffset(vise); return; } if (!court) { court = true; avant = Stopwatch.GetTimestamp(); CompositionTarget.Rendering += Image; }
    }
    void Image(object s, EventArgs e) {
      long n = Stopwatch.GetTimestamp(); double dt = Math.Min(.1, (n - avant) / (double)Stopwatch.Frequency); avant = n; double y = v.VerticalOffset, r = vise - y; if (Math.Abs(r) < .6 || Mouse.LeftButton == MouseButtonState.Pressed) { if (Math.Abs(r) < .6) v.ScrollToVerticalOffset(vise); Finir(); return; }
      v.ScrollToVerticalOffset(y + r * (1 - Math.Exp(-dt * 16)));
    }
    void Finir() { if (!court) return; court = false; CompositionTarget.Rendering -= Image; }
  }
}
