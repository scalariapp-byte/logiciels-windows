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
    static readonly Brush noir = Theme.Uni("#C0000000");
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
    /// <summary>Une grande toile, avec l'ombre qui la décolle du fond.</summary>
    public static void Tendre(DrawingContext d, Point ou, double echelle) {
      d.PushTransform(new TranslateTransform(ou.X, ou.Y)); d.PushTransform(new ScaleTransform(echelle, echelle)); d.PushTransform(new TranslateTransform(1.2, 2.4)); Tracer(d, noir, 1); d.Pop(); d.PushOpacity(.72); Tracer(d, Brushes.White, 1); d.Pop(); d.Pop(); d.Pop();
    }
    protected override void OnRender(DrawingContext d) {
      var r = new Rect(RenderSize); if (r.Width < 1 || r.Height < 1) return;
      double coin = Coin * Theme.Actuel.Arrondi; d.PushClip(new RectangleGeometry(r, coin, coin));
      if (Theme.Actuel.Image) {
        d.PushOpacity(Math.Min(1, Force * 1.6 * Theme.Actuel.Fond)); d.DrawRectangle(new ImageBrush(Theme.Actuel.Decor()) { Stretch = Stretch.UniformToFill, AlignmentY = r.Height < 60 ? AlignmentY.Center : AlignmentY.Top }, null, r);
      } else {
        d.PushOpacity(Force); d.PushTransform(new TranslateTransform(r.Width * Centre.X, r.Height * Centre.Y)); d.PushTransform(new ScaleTransform(Echelle, Echelle));
        d.PushTransform(new TranslateTransform(1.2 / Echelle, 2.4 / Echelle)); Tracer(d, noir, Echelle); d.Pop();      // l'ombre décolle les fils du fond
        Tracer(d, Brushes.White, Echelle); d.Pop(); d.Pop();
      }
      d.Pop(); d.Pop();
    }

    /// <summary>La toile en image, partagée par toutes les touches : le Dock peut s'animer sans rien retracer.</summary>
    public static ImageSource Dessiner(double k) {
      if (k == 0) { Natif.EcranPrincipal(out k); k = Math.Max(Config.I.Leger ? 1 : 1.25, Math.Min(2, k)); }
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
    public static readonly DependencyProperty EnfonceeProperty = DependencyProperty.Register("Enfoncee", typeof(bool), typeof(Touche), new FrameworkPropertyMetadata(false, (o, e) => Aller(o, PressionProperty, (bool)e.NewValue, 55, 170)));
    public static readonly DependencyProperty SurvoleeProperty = DependencyProperty.Register("Survolee", typeof(bool), typeof(Touche), new FrameworkPropertyMetadata(false, (o, e) => Aller(o, LueurProperty, (bool)e.NewValue, 110, 300)));
    static readonly DependencyProperty PressionProperty = DependencyProperty.Register("Pression", typeof(double), typeof(Touche), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsArrange));
    static readonly DependencyProperty LueurProperty = DependencyProperty.Register("Lueur", typeof(double), typeof(Touche), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
    /// <summary>Vite à l'aller, plus doucement au retour. Sans animation si Windows est réglé ainsi.</summary>
    static void Aller(DependencyObject o, DependencyProperty p, bool oui, int aller, int retour) => UI.Animer((UIElement)o, p, oui ? 1 : 0, !SystemParameters.ClientAreaAnimation ? 0 : oui ? aller : retour);
    public static readonly DependencyProperty RetraitProperty = DependencyProperty.Register("Retrait", typeof(double), typeof(Touche), M(0.0));
    public static void SetOrigine(DependencyObject o, Point p) => o.SetValue(OrigineProperty, p);
    public static Point GetOrigine(DependencyObject o) => (Point)o.GetValue(OrigineProperty);
    /// <summary>Force de la toile sur le dessus ; elle reste vive sur les flancs, loin du texte.</summary>
    public double Fil { get => (double)GetValue(FilProperty); set => SetValue(FilProperty, value); }
    public bool Claire { get => (bool)GetValue(ClaireProperty); set => SetValue(ClaireProperty, value); }
    public bool Enfoncee { get => (bool)GetValue(EnfonceeProperty); set => SetValue(EnfonceeProperty, value); }
    /// <summary>La souris est dessus : la touche s'éclaire par en dessous, dans la couleur du thème.</summary>
    public bool Survolee { get => (bool)GetValue(SurvoleeProperty); set => SetValue(SurvoleeProperty, value); }
    /// <summary>Marge autour du contenu, en part de la hauteur.</summary>
    public double Retrait { get => (double)GetValue(RetraitProperty); set => SetValue(RetraitProperty, value); }

    /// <summary>Thème montré par cette touche ; null = celui du bureau.</summary>
    public Theme Habit;
    public Touche() { Resources.MergedDictionaries.Add(Theme.SurTouche); }

    static Thickness Flancs(double h, double bas) => new Thickness(h * .12, h * (.05 + .09 * bas), h * .12, h * (.2 - .09 * bas));      // 0 = relevée, 1 = enfoncée ; le dessus descend sans changer de taille
    protected override Size MeasureOverride(Size c) {
      if (Child == null) return new Size();
      bool libre = double.IsInfinity(c.Height); double h = libre ? 0 : c.Height; var f = Flancs(h, 0); double r = h * Retrait * 2;
      Child.Measure(new Size(Math.Max(0, c.Width - f.Left - f.Right - r), libre ? c.Height : Math.Max(0, h - f.Top - f.Bottom - r)));
      var d = Child.DesiredSize; if (libre) { h = d.Height / Math.Max(.2, .75 - 2 * Retrait); f = Flancs(h, 0); r = h * Retrait * 2; }
      return new Size(d.Width + f.Left + f.Right + r, d.Height + f.Top + f.Bottom + r);
    }
    protected override Size ArrangeOverride(Size t) {
      var f = Flancs(t.Height, (double)GetValue(PressionProperty)); double r = t.Height * Retrait;
      Child?.Arrange(new Rect(f.Left + r, f.Top + r, Math.Max(0, t.Width - f.Left - f.Right - 2 * r), Math.Max(0, t.Height - f.Top - f.Bottom - 2 * r)));
      return t;
    }
    protected override void OnRender(DrawingContext d) {
      double l = RenderSize.Width, h = RenderSize.Height; if (l < 6 || h < 6) return;
      var th = Habit ?? Theme.Actuel; var a = th.Apparence(Claire); double bas = (double)GetValue(PressionProperty), lueur = Math.Max(th.Lumiere.Veille, (double)GetValue(LueurProperty)); var f = Flancs(h, bas); double coin = Math.Min(9, h * .15) * th.Arrondi;
      var tout = new Rect(.5, .5, l - 1, h - 1); var haut = new Rect(f.Left, f.Top, Math.Max(1, l - f.Left - f.Right), Math.Max(1, h - f.Top - f.Bottom));
      bool decor = h >= 30; ImageBrush motif = null;                      // trop petit : un bout de motif ressemblerait à une rayure
      if (decor) { var o = GetOrigine(this); motif = Toile.Morceau(th.Touches(), new Rect(o.X, o.Y, l, h)); }
      void Motif(Rect zone, double rayon, double force) {
        if (!decor || force <= 0) return;
        d.PushClip(new RectangleGeometry(zone, rayon, rayon)); d.PushOpacity(Math.Min(1, force)); var r = new Rect(0, 0, l, h);
        if (!Claire && !th.Image) { d.PushTransform(new TranslateTransform(.9, 1.7)); d.PushOpacityMask(motif); d.DrawRectangle(creux, null, r); d.Pop(); d.Pop(); }      // fils en relief
        if (Claire && !th.Image) { d.PushOpacityMask(motif); d.DrawRectangle(a.Texte, null, r); d.Pop(); } else d.DrawRectangle(motif, null, r);
        d.Pop(); d.Pop();
      }
      // Fil va de .16 (sous un texte) à .8 (sous une icône) : chaque thème a ses propres bornes.
      double t = (Fil - .16) / .64, force0 = th.Lisible + (th.Vif - th.Lisible) * t; if (Fil <= 0) force0 = 0; if (Claire) force0 = th.Image ? force0 * .45 : Fil;
      if (lueur > 0) { d.PushOpacity(lueur); for (int i = 1; i <= 4; i++) d.DrawRoundedRectangle(th.Lumiere.Halo, null, Rect.Inflate(tout, i * 1.1, i * 1.1), coin + i, coin + i); d.Pop(); }
      if (bas < 1 && decor) { d.PushOpacity(1 - bas); for (int i = 1; i <= 3; i++) d.DrawRoundedRectangle(portee, null, new Rect(tout.X - i * .6, tout.Y + h * .03 + i, tout.Width + i * 1.2, tout.Height), coin + i, coin + i); d.Pop(); }
      d.DrawRoundedRectangle(a.Flanc, a.Bord, tout, coin, coin);
      Motif(tout, coin, Claire ? .5 : th.Image ? 1 : .85);
      // Quatre facettes, éclairées d'en haut à gauche
      d.PushClip(new RectangleGeometry(tout, coin, coin));
      void Facette(Brush b, Point p, Point q, Point r, Point s) { var g = new StreamGeometry(); using (var c = g.Open()) { c.BeginFigure(p, true, true); c.LineTo(q, false, false); c.LineTo(r, false, false); c.LineTo(s, false, false); } g.Freeze(); d.DrawGeometry(b, null, g); }
      Facette(facetteHaut, tout.TopLeft, tout.TopRight, haut.TopRight, haut.TopLeft); Facette(facetteGauche, tout.TopLeft, haut.TopLeft, haut.BottomLeft, tout.BottomLeft);
      Facette(facetteDroite, tout.TopRight, haut.TopRight, haut.BottomRight, tout.BottomRight); Facette(facetteBas, tout.BottomLeft, haut.BottomLeft, haut.BottomRight, tout.BottomRight);
      if (lueur > 0) { d.PushOpacity(lueur); d.DrawRectangle(th.Lumiere.Flancs, null, tout); d.Pop(); }
      d.Pop();
      double ch = coin * .8; d.DrawRoundedRectangle(pourtour, null, Rect.Inflate(haut, 1.2, 1.2), ch + 1, ch + 1);
      d.DrawRoundedRectangle(a.Dessus, null, haut, ch, ch);
      Motif(haut, ch, force0);
      d.DrawRoundedRectangle(cuvette, null, haut, ch, ch);                // le dessus est creusé comme une vraie touche
      if (Retrait > 0) d.DrawEllipse(sousIcone, null, new Point(haut.X + haut.Width / 2, haut.Y + haut.Height * .62), haut.Width * .5, haut.Height * .42);
      if (lueur > 0) { d.PushOpacity(lueur); d.DrawRoundedRectangle(th.Lumiere.Dessus, th.Lumiere.Trait, haut, ch, ch); d.Pop(); }
      if (bas > 0) { d.PushOpacity(bas); d.DrawRoundedRectangle(pourtour, null, haut, ch, ch); d.Pop(); }
      d.DrawRoundedRectangle(null, a.Arete, haut, ch, ch); d.DrawRoundedRectangle(null, lisere, Rect.Inflate(haut, -.5, -.5), ch, ch);
    }
    static Brush Degrade(Point de, Point a, params (double, string)[] c) { var b = new LinearGradientBrush { StartPoint = de, EndPoint = a }; foreach (var x in c) b.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(x.Item2), x.Item1)); b.Freeze(); return b; }
    static readonly Point O = new Point(0, 0), X = new Point(1, 0), Y = new Point(0, 1), XY = new Point(1, 1);
    static readonly Brush creux = Theme.Uni("#B0000000"), portee = Theme.Uni("#30000000"), douce = Theme.Uni("#12000000"), pourtour = Theme.Uni("#50000000"), facetteHaut = Theme.Uni("#4CFFFFFF"),
      facetteGauche = Degrade(O, Y, (0, "#34FFFFFF"), (1, "#10000000")), facetteDroite = Degrade(O, Y, (0, "#38000000"), (1, "#70000000")), facetteBas = Degrade(O, Y, (0, "#70000000"), (1, "#B0000000")),
      cuvette = Degrade(O, X, (0, "#34000000"), (.22, "#08000000"), (.6, "#12FFFFFF"), (.9, "#1CFFFFFF"), (1, "#06000000")), sousIcone = SousIcone();
    static readonly Pen lisere = Lisere();
    static Brush SousIcone() { var b = new RadialGradientBrush(Color.FromArgb(0x78, 0, 0, 0), Colors.Transparent); b.Freeze(); return b; }
    static Pen Lisere() { var p = new Pen(Degrade(O, XY, (0, "#70FFFFFF"), (.45, "#10FFFFFF"), (1, "#50000000")), 1); p.Freeze(); return p; }

    /// <summary>Relief d'un panneau : ombre dessous, lumière sur l'arête du haut. Dessiné à la main, car un effet WPF rendrait le texte flou.</summary>
    internal static void Ombrer(DrawingContext d, Size t, double coin, int force) { for (int i = 1; i <= force; i++) d.DrawRoundedRectangle(Theme.Actuel.Clair ? douce : portee, null, new Rect(-i * .5, i * .9, t.Width + i, t.Height + i * .35), coin + i, coin + i); }
    internal static void Biseauter(DrawingContext d, Size t, double coin) { if (t.Width > 4 && t.Height > 4) { d.DrawRoundedRectangle(voileHaut, Theme.Actuel.Clair ? biseauDoux : biseau, new Rect(.75, .75, t.Width - 1.5, t.Height - 1.5), coin, coin); } }
    static readonly Brush voileHaut = Degrade(O, Y, (0, "#14FFFFFF"), (.35, "#00FFFFFF"), (.8, "#00000000"), (1, "#1E000000"));
    static readonly Pen biseau = Biseau("#90000000"), biseauDoux = Biseau("#40000000");
    static Pen Biseau(string bas) { var p = new Pen(Degrade(O, Y, (0, "#66FFFFFF"), (.12, "#1CFFFFFF"), (.85, "#10000000"), (1, bas)), 1.5); p.Freeze(); return p; }
  }

  /// <summary>Un panneau en relief.</summary>
  public class Plaque : Border {
    public int Ombre { get; set; } = 5;
    protected override void OnRender(DrawingContext d) { double c = CornerRadius.TopLeft; Touche.Ombrer(d, RenderSize, c, Ombre); base.OnRender(d); Touche.Biseauter(d, RenderSize, c); }
  }

  /// <summary>Une rainure creusée : fond des jauges, des curseurs et des interrupteurs.</summary>
  public class Rainure : Border {
    static readonly Brush dedans = Dedans(); static readonly Pen bord = Bord();
    static Brush Dedans() { var b = new LinearGradientBrush(Color.FromArgb(0x90, 0, 0, 0), Color.FromArgb(0x10, 0, 0, 0), 90); b.Freeze(); return b; }
    static Pen Bord() { var g = new LinearGradientBrush(Color.FromArgb(0xA0, 0, 0, 0), Color.FromArgb(0x50, 255, 255, 255), 90); g.Freeze(); var p = new Pen(g, 1); p.Freeze(); return p; }
    protected override void OnRender(DrawingContext d) { base.OnRender(d); double c = CornerRadius.TopLeft; if (RenderSize.Width > 2 && RenderSize.Height > 2) d.DrawRoundedRectangle(dedans, bord, new Rect(.5, .5, RenderSize.Width - 1, RenderSize.Height - 1), c, c); }
  }

  /// <summary>Un jonc bombé : la partie remplie d'une jauge.</summary>
  public class Jonc : Border {
    static readonly Brush bombe = Bombe();
    static Brush Bombe() { var b = new LinearGradientBrush { EndPoint = new Point(0, 1) }; b.GradientStops.Add(new GradientStop(Color.FromArgb(0x90, 255, 255, 255), 0)); b.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), .5)); b.GradientStops.Add(new GradientStop(Color.FromArgb(0x70, 0, 0, 0), 1)); b.Freeze(); return b; }
    protected override void OnRender(DrawingContext d) { base.OnRender(d); double c = CornerRadius.TopLeft; d.DrawRoundedRectangle(bombe, null, new Rect(RenderSize), c, c); }
  }
}
