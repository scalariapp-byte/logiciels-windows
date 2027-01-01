using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Limpide {
  /// <summary>Le décor du thème, posé derrière les panneaux. Pour « Toile », il est tracé ici.</summary>
  public class Toile : FrameworkElement {
    /// <summary>Centre de la toile dans la texture partagée par les touches.</summary>
    public static readonly Point Coeur = new Point(700, 200);
    const double Largeur = 1400, Hauteur = 400;
    static readonly Geometry rayons, fils;

    public Point Centre { get; set; } = new Point(.5, .5);          // en proportion de l'élément
    public double Echelle { get; set; } = 1;
    public double Coin { get; set; }
    public double Force { get; set; } = 1;
    public Toile() { IsHitTestVisible = false; }

    static Toile() {
      var h = new Random(11); const int N = 17; const double Loin = 1500;
      var angles = new double[N]; for (int i = 0; i < N; i++) angles[i] = (i + (h.NextDouble() - .5) * .62) * 2 * Math.PI / N;
      Point P(int i, double r) => new Point(Math.Cos(angles[i]) * r, Math.Sin(angles[i]) * r);
      var a = new StreamGeometry(); var b = new StreamGeometry();
      using (var c = a.Open()) for (int i = 0; i < N; i++) { c.BeginFigure(P(i, 0), false, false); c.LineTo(P(i, Loin), true, false); }
      using (var c = b.Open()) {
        double r = 7, pas = 6;
        while (r < Loin) {
          var ici = new double[N]; for (int i = 0; i < N; i++) ici[i] = r + (h.NextDouble() - .5) * pas * .8;
          for (int i = 0; i < N; i++) {
            int j = (i + 1) % N; if (r > 30 && h.NextDouble() < .16) continue;      // une toile a des trous
            Point p = P(i, ici[i]), q = P(j, ici[j]); double creux = .80 + h.NextDouble() * .08;       // le fil pend vers le centre
            c.BeginFigure(p, false, false); c.QuadraticBezierTo(new Point((p.X + q.X) / 2 * creux, (p.Y + q.Y) / 2 * creux), q, true, false);
          }
          r += pas; pas = Math.Min(78, pas * 1.19);
        }
      }
      a.Freeze(); b.Freeze(); rayons = a; fils = b;
    }

    static void Tracer(DrawingContext d, Brush encre, double echelle) {
      var gros = new Pen(encre, 1.35 / echelle); var fin = new Pen(encre, 1 / echelle); gros.Freeze(); fin.Freeze();
      d.DrawGeometry(null, gros, rayons); d.DrawGeometry(null, fin, fils);
    }
    protected override void OnRender(DrawingContext d) {
      var r = new Rect(RenderSize); if (r.Width < 1 || r.Height < 1) return;
      double coin = Coin * Theme.Actuel.Arrondi; d.PushClip(new RectangleGeometry(r, coin, coin));
      if (Theme.Actuel.Image) {
        d.PushOpacity(Math.Min(1, Force * 1.6 * Theme.Actuel.Fond)); d.DrawRectangle(new ImageBrush(Theme.Actuel.Decor()) { Stretch = Stretch.UniformToFill, AlignmentY = r.Height < 60 ? AlignmentY.Center : AlignmentY.Top }, null, r);
      } else {
        d.PushOpacity(Force); d.PushTransform(new TranslateTransform(r.Width * Centre.X, r.Height * Centre.Y)); d.PushTransform(new ScaleTransform(Echelle, Echelle));
        Tracer(d, Brushes.White, Echelle); d.Pop(); d.Pop();
      }
      d.Pop(); d.Pop();
    }

    /// <summary>La toile en image, partagée par toutes les touches : le Dock peut s'animer sans rien retracer.</summary>
    public static ImageSource Dessiner(double k) {
      if (k == 0) { Natif.EcranPrincipal(out k); k = Math.Max(1.25, Math.Min(2, k)); }
      var v = new DrawingVisual(); using (var d = v.RenderOpen()) { d.PushTransform(new TranslateTransform(Coeur.X, Coeur.Y)); Tracer(d, Brushes.White, 1); d.Pop(); }
      var i = new RenderTargetBitmap((int)(Largeur * k), (int)(Hauteur * k), 96 * k, 96 * k, PixelFormats.Pbgra32); i.Render(v); i.Freeze(); return i;
    }
    /// <summary>Le morceau de décor vu par une touche.</summary>
    public static ImageBrush Morceau(ImageSource image, Rect zone) {
      // surtout pas Clone() : il recopierait toute l'image à chaque dessin de touche
      var b = new ImageBrush(image) { ViewboxUnits = BrushMappingMode.RelativeToBoundingBox, Stretch = Stretch.Fill, Viewbox = new Rect(zone.X / Largeur, zone.Y / Hauteur, zone.Width / Largeur, zone.Height / Hauteur) }; b.Freeze(); return b;
    }

    /// <summary>Toile qui s'estompe en s'éloignant de son centre.</summary>
    public static Toile Fondue(double x, double y, double opacite, double echelle, double portee, double coin = 0) {
      var m = new RadialGradientBrush { Center = new Point(x, y), GradientOrigin = new Point(x, y), RadiusX = portee, RadiusY = portee * 1.6 };
      m.GradientStops.Add(new GradientStop(Colors.White, 0)); m.GradientStops.Add(new GradientStop(Color.FromArgb(0x70, 255, 255, 255), .5)); m.GradientStops.Add(new GradientStop(Colors.Transparent, 1)); m.Freeze();
      return new Toile { Centre = new Point(x, y), Force = opacite, Echelle = echelle, Coin = coin, OpacityMask = m };
    }
    /// <summary>Pose la toile derrière un contenu.</summary>
    public static Grid Derriere(UIElement contenu, Toile t) { var g = new Grid(); g.Children.Add(t); g.Children.Add(contenu); return g; }
  }

  /// <summary>Une touche de clavier : flancs sombres, dessus légèrement creusé, et la toile qui passe d'une touche à l'autre.</summary>
  public class Touche : Decorator {
    static FrameworkPropertyMetadata M(object v) => new FrameworkPropertyMetadata(v, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure);
    /// <summary>Position de la touche dans la toile : des touches voisines avec des origines voisines se raccordent.</summary>
    public static readonly DependencyProperty OrigineProperty = DependencyProperty.RegisterAttached("Origine", typeof(Point), typeof(Touche), new FrameworkPropertyMetadata(new Point(560, 182), FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));
    public static readonly DependencyProperty FilProperty = DependencyProperty.Register("Fil", typeof(double), typeof(Touche), new FrameworkPropertyMetadata(.3, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty ClaireProperty = DependencyProperty.Register("Claire", typeof(bool), typeof(Touche), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty EnfonceeProperty = DependencyProperty.Register("Enfoncee", typeof(bool), typeof(Touche), M(false));
    public static readonly DependencyProperty RetraitProperty = DependencyProperty.Register("Retrait", typeof(double), typeof(Touche), M(0.0));
    public static void SetOrigine(DependencyObject o, Point p) => o.SetValue(OrigineProperty, p);
    public static Point GetOrigine(DependencyObject o) => (Point)o.GetValue(OrigineProperty);
    /// <summary>Force de la toile sur le dessus ; elle reste vive sur les flancs, loin du texte.</summary>
    public double Fil { get => (double)GetValue(FilProperty); set => SetValue(FilProperty, value); }
    public bool Claire { get => (bool)GetValue(ClaireProperty); set => SetValue(ClaireProperty, value); }
    public bool Enfoncee { get => (bool)GetValue(EnfonceeProperty); set => SetValue(EnfonceeProperty, value); }
    /// <summary>Marge autour du contenu, en part de la hauteur.</summary>
    public double Retrait { get => (double)GetValue(RetraitProperty); set => SetValue(RetraitProperty, value); }

    /// <summary>Thème montré par cette touche ; null = celui du bureau.</summary>
    public Theme Habit;

    static Thickness Flancs(double h, bool bas) => bas ? new Thickness(h * .1, h * .09, h * .1, h * .11) : new Thickness(h * .1, h * .05, h * .1, h * .17);
    protected override Size MeasureOverride(Size c) {
      if (Child == null) return new Size();
      bool libre = double.IsInfinity(c.Height); double h = libre ? 0 : c.Height; var f = Flancs(h, false); double r = h * Retrait * 2;
      Child.Measure(new Size(Math.Max(0, c.Width - f.Left - f.Right - r), libre ? c.Height : Math.Max(0, h - f.Top - f.Bottom - r)));
      var d = Child.DesiredSize; if (libre) { h = d.Height / Math.Max(.2, .78 - 2 * Retrait); f = Flancs(h, false); r = h * Retrait * 2; }
      return new Size(d.Width + f.Left + f.Right + r, d.Height + f.Top + f.Bottom + r);
    }
    protected override Size ArrangeOverride(Size t) {
      var f = Flancs(t.Height, Enfoncee); double r = t.Height * Retrait;
      Child?.Arrange(new Rect(f.Left + r, f.Top + r, Math.Max(0, t.Width - f.Left - f.Right - 2 * r), Math.Max(0, t.Height - f.Top - f.Bottom - 2 * r)));
      return t;
    }
    protected override void OnRender(DrawingContext d) {
      double l = RenderSize.Width, h = RenderSize.Height; if (l < 6 || h < 6) return;
      var th = Habit ?? Theme.Actuel; var a = th.Apparence(Claire); var f = Flancs(h, Enfoncee); double coin = Math.Min(9, h * .15) * th.Arrondi;
      var tout = new Rect(.5, .5, l - 1, h - 1); var haut = new Rect(f.Left, f.Top, Math.Max(1, l - f.Left - f.Right), Math.Max(1, h - f.Top - f.Bottom));
      bool decor = h >= 30; ImageBrush motif = null;                      // trop petit : un bout de motif ressemblerait à une rayure
      if (decor) { var o = GetOrigine(this); motif = Toile.Morceau(th.Touches(), new Rect(o.X, o.Y, l, h)); }
      void Motif(Rect zone, double rayon, double force) {
        if (!decor || force <= 0) return;
        d.PushClip(new RectangleGeometry(zone, rayon, rayon)); d.PushOpacity(Math.Min(1, force)); var r = new Rect(0, 0, l, h);
        if (Claire && !th.Image) { d.PushOpacityMask(motif); d.DrawRectangle(a.Texte, null, r); d.Pop(); } else d.DrawRectangle(motif, null, r);
        d.Pop(); d.Pop();
      }
      // Fil va de .16 (sous un texte) à .8 (sous une icône) : chaque thème a ses propres bornes.
      double t = (Fil - .16) / .64, force0 = th.Lisible + (th.Vif - th.Lisible) * t; if (Fil <= 0) force0 = 0; if (Claire) force0 = th.Image ? force0 * .45 : Fil;
      d.DrawRoundedRectangle(a.Flanc, a.Bord, tout, coin, coin);
      Motif(tout, coin, Claire ? .5 : th.Image ? 1 : .85);
      if (th.Image && decor) d.DrawRoundedRectangle(ombre, null, tout, coin, coin);           // garde le relief sous une image pleine
      d.DrawRoundedRectangle(a.Dessus, a.Arete, haut, coin * .8, coin * .8);
      Motif(haut, coin * .8, force0);
    }
    static readonly Brush ombre = Ombre();
    static Brush Ombre() { var b = new LinearGradientBrush(Color.FromArgb(0x38, 0, 0, 0), Color.FromArgb(0x96, 0, 0, 0), 90); b.Freeze(); return b; }
  }
}
