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
      return new Toile { Centre = new Point(x, y), Force = opacite * (!Theme.Actuel.Image ? .6 : Theme.Actuel.Clair ? .5 : 1), Echelle = echelle, Coin = coin, OpacityMask = m };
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

    /// <summary>Sans relief au repos : la touche n'apparaît que sous la souris. Pour les menus, où une seule touche doit ressortir.</summary>
    public static readonly DependencyProperty DiscreteProperty = DependencyProperty.Register("Discrete", typeof(bool), typeof(Touche), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));
    public bool Discrete { get => (bool)GetValue(DiscreteProperty); set => SetValue(DiscreteProperty, value); }

    /// <summary>Le style verre, pour tout ce qu'une fenêtre contient : une tuile translucide à la place de la touche de clavier.</summary>
    public static readonly DependencyProperty VerreProperty = DependencyProperty.RegisterAttached("Verre", typeof(bool), typeof(Touche), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure));
    public static bool EnVerre(DependencyObject o) => (bool)o.GetValue(VerreProperty);
    bool Vitre => EnVerre(this) && Habit == null && Fil > 0; bool Nue => Vitre && Retrait > 0 && (Child is System.Windows.Controls.Image || Child is Pastille);       // l'icône d'une appli se suffit
    Thickness Cotes(double h, double bas) { if (!Vitre) return Flancs(h, bas); double y = h * .03 * bas; return Nue ? new Thickness(h * .015, h * .015 + y, h * .015, Math.Max(0, h * .015 - y)) : new Thickness(h * .07, h * .095 + y, h * .07, h * .095 - y); }
    void Vitrer(DrawingContext d, double l, double h) {
      var th = Theme.Actuel; double bas = (double)GetValue(PressionProperty), sur = (double)GetValue(LueurProperty); var z = new Rect(.5, .5, l - 1, h - 1); double coin = Math.Min(17, h * .3) * Math.Max(.45, th.Arrondi);
      d.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, l, h)); double vu = Nue || Discrete ? Math.Max(sur * .8, bas) : 1; if (vu > 0) {
        d.PushOpacity(vu); d.DrawRoundedRectangle(Claire || th.Encres != th.Normale ? th.Apparence(Claire).Dessus : th.Clair ? vitreClaire : vitre, Claire ? null : th.Clair ? areteClaire : arete, z, coin, coin); d.Pop(); }
      if (sur > 0) { d.PushOpacity(sur); d.DrawRoundedRectangle(th.Clair && !Claire ? eclatClair : eclat, null, z, coin, coin); d.Pop(); } if (bas > 0) { d.PushOpacity(bas); d.DrawRoundedRectangle(joint, null, z, coin, coin); d.Pop(); }
    }
    static readonly Brush vitre = Degrade(new Point(0, 0), new Point(0, 1), (0, "#30FFFFFF"), (1, "#1EFFFFFF")), vitreClaire = Theme.Uni("#12000000"), eclat = Theme.Uni("#1EFFFFFF"), eclatClair = Theme.Uni("#10000000");
    static Pen Arete(string haut, string bas) { var p = new Pen(Degrade(new Point(0, 0), new Point(0, 1), (0, haut), (.5, bas), (1, haut)), 1); p.Freeze(); return p; }
    static readonly Pen arete = Arete("#40FFFFFF", "#1CFFFFFF"), areteClaire = Arete("#16000000", "#0C000000"), dehors = Arete("#90FFFFFF", "#38FFFFFF"), dehorsClair = Arete("#50FFFFFF", "#28000000"), dedans = Arete("#2CFFFFFF", "#0CFFFFFF"), dedansClair = Arete("#18000000", "#0C000000");
    static Pen Tranche(string haut, string milieu) { var p = new Pen(Degrade(new Point(0, 0), new Point(0, 1), (0, haut), (.45, milieu), (1, haut)), 4); p.Freeze(); return p; }
    static readonly Pen tranche = Tranche("#2EFFFFFF", "#12FFFFFF"), trancheClaire = Tranche("#B0FFFFFF", "#70FFFFFF");
    /// <summary>Une plaque de verre : on voit un peu à travers, et la tranche prend la lumière en haut et en bas.</summary>
    internal static void Plaquer(DrawingContext d, Size t, double coin, Brush couleur, int ombrage, bool epais) {
      if (t.Width < 12 || t.Height < 12) return; var tout = new Rect(t); coin = Math.Min(coin, t.Height / 2); bool clair = Theme.Actuel.Clair;
      if (ombrage > 0) { var g = new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(Rect.Inflate(tout, 60, 60)), new RectangleGeometry(tout, coin, coin)); g.Freeze(); d.PushClip(g); Ombrer(d, t, coin, ombrage); d.Pop(); }       // l'ombre reste dehors : dessous, elle salirait le verre
      if (couleur is SolidColorBrush u) { var c = u.Color; if (c.A > 0xD0) { c.A = clair ? (byte)0xDE : (byte)0xD0; var v = new SolidColorBrush(c); v.Freeze(); couleur = v; } } d.DrawRoundedRectangle(couleur, null, tout, coin, coin);
      if (epais) { d.DrawRoundedRectangle(null, clair ? trancheClaire : tranche, Rect.Inflate(tout, -2.5, -2.5), Math.Max(1, coin - 2.5), Math.Max(1, coin - 2.5)); d.DrawRoundedRectangle(null, clair ? dedansClair : dedans, Rect.Inflate(tout, -5, -5), Math.Max(1, coin - 5), Math.Max(1, coin - 5)); }
      d.DrawRoundedRectangle(null, clair ? dehorsClair : dehors, Rect.Inflate(tout, -.5, -.5), coin, coin);
    }

    static Thickness Flancs(double h, double bas) => new Thickness(h * .07, h * (.04 + .07 * bas), h * .07, h * (.15 - .07 * bas));      // 0 = relevée, 1 = enfoncée ; le dessus descend sans changer de taille
    protected override Size MeasureOverride(Size c) {
      if (Child == null) return new Size();
      bool libre = double.IsInfinity(c.Height); double h = libre ? 0 : c.Height; var f = Cotes(h, 0); double r = h * Retrait * 2;
      Child.Measure(new Size(Math.Max(0, c.Width - f.Left - f.Right - r), libre ? c.Height : Math.Max(0, h - f.Top - f.Bottom - r)));
      var d = Child.DesiredSize; if (libre) { h = d.Height / Math.Max(.2, .81 - 2 * Retrait); f = Cotes(h, 0); r = h * Retrait * 2; }
      return new Size(d.Width + f.Left + f.Right + r, d.Height + f.Top + f.Bottom + r);
    }
    protected override Size ArrangeOverride(Size t) {
      var f = Cotes(t.Height, (double)GetValue(PressionProperty)); double r = t.Height * Retrait;
      Child?.Arrange(new Rect(f.Left + r, f.Top + r, Math.Max(0, t.Width - f.Left - f.Right - 2 * r), Math.Max(0, t.Height - f.Top - f.Bottom - 2 * r)));
      return t;
    }
    protected override void OnRender(DrawingContext d) {
      double l = RenderSize.Width, h = RenderSize.Height; if (l < 6 || h < 6) return; if (Vitre) { Vitrer(d, l, h); return; }
      var th = Habit ?? Theme.Actuel; var a = th.Apparence(Claire); double bas = (double)GetValue(PressionProperty), sur = (double)GetValue(LueurProperty), lueur = Math.Max(th.Lumiere.Veille, sur), vu = Discrete ? Math.Max(sur, bas) : 1; if (vu <= 0) { d.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, l, h)); return; }       // invisible, mais toujours cliquable
      var f = Flancs(h, bas); double coin = Math.Min(13, h * .22) * th.Arrondi, ch = Math.Max(1, coin - f.Left * .55);
      var tout = new Rect(.5, .5, l - 1, h - 1); var haut = new Rect(f.Left, f.Top, Math.Max(1, l - f.Left - f.Right), Math.Max(1, h - f.Top - f.Bottom));
      if (vu < 1) d.PushOpacity(vu);
      bool decor = h >= 30; ImageBrush motif = null;                      // trop petit : un bout de motif ressemblerait à une rayure
      if (decor) { var o = GetOrigine(this); motif = Toile.Morceau(th.Touches(), new Rect(o.X, o.Y, l, h)); }
      void Motif(Rect zone, double rayon, double force, Brush fondu = null) {
        if (!decor || force <= 0) return;
        d.PushClip(new RectangleGeometry(zone, rayon, rayon)); d.PushOpacity(Math.Min(1, force)); var r = new Rect(0, 0, l, h); if (fondu != null) d.PushOpacityMask(fondu);
        if (!Claire && !th.Image) { d.PushTransform(new TranslateTransform(.7, 1.3)); d.PushOpacityMask(motif); d.DrawRectangle(creux, null, r); d.Pop(); d.Pop(); }      // fils en relief
        if (Claire && !th.Image) { d.PushOpacityMask(motif); d.DrawRectangle(a.Texte, null, r); d.Pop(); } else d.DrawRectangle(motif, null, r);
        if (fondu != null) d.Pop(); d.Pop(); d.Pop();
      }
      // Sous une icône, le décor se voit en entier. Sous un texte, il reste au bord : on lit d'abord.
      double t = (Fil - .16) / .64, force0 = th.Lisible + (th.Vif - th.Lisible) * t; bool texte = Retrait <= 0 && Fil < .5; if (a.EncreSombre) force0 *= th.Image ? .5 : .7; if (Fil <= 0) force0 = 0; if (Claire) force0 = 0;
      // Lumière autour, puis ombre portée : plusieurs couches qui s'éteignent doucement
      if (lueur > 0) { d.PushOpacity(lueur); for (int i = 1; i <= 8; i++) { double e = i * Math.Min(.9, h * .02); d.DrawRoundedRectangle(th.Lumiere.Halo, null, Rect.Inflate(tout, e, e), coin + e, coin + e); } d.Pop(); }
      if (bas < 1 && decor) { d.PushOpacity(1 - bas * .8); for (int i = 1; i <= 4; i++) d.DrawRoundedRectangle(ombre, null, new Rect(tout.X - i * .4 + 1, tout.Y + i * .9 + 1, tout.Width + i * .8 - 2, tout.Height + i * .2), coin + i * .5, coin + i * .5); d.Pop(); }
      // Le corps, arrondi et sans arête : la lumière glisse de gauche à droite et meurt vers le bas
      d.DrawRoundedRectangle(a.Flanc, a.Bord, tout, coin, coin); Motif(tout, coin, texte || Claire ? th.Image && !Claire ? .55 : 0 : th.Image ? .9 : .55);
      d.DrawRoundedRectangle(rondeur, null, tout, coin, coin); d.DrawRoundedRectangle(pied, null, tout, coin, coin);
      if (lueur > 0) { d.PushOpacity(lueur); d.DrawRoundedRectangle(th.Lumiere.Flancs, null, tout, coin, coin); d.Pop(); }
      // Le dessus, posé dans le corps
      d.DrawRoundedRectangle(joint, null, new Rect(haut.X - .6, haut.Y, haut.Width + 1.2, haut.Height + 1.4), ch + .6, ch + .6);
      d.DrawRoundedRectangle(a.Dessus, null, haut, ch, ch);
      Motif(haut, ch, texte ? th.Image ? force0 * (l > h * 2.6 ? 1 : .3) : 0 : force0, texte && l > h * 2.6 ? auBord : null);
      d.DrawRoundedRectangle(galbe, null, haut, ch, ch); d.DrawRoundedRectangle(reflet, null, haut, ch, ch);
      bool sombre = a.EncreSombre; if (Retrait > 0 && !Claire && !sombre) d.DrawEllipse(sousIcone, null, new Point(haut.X + haut.Width / 2, haut.Y + haut.Height * .56), haut.Width * .5, haut.Height * .46);
      if (lueur > 0) { d.PushOpacity(lueur); d.DrawRoundedRectangle(th.Lumiere.Dessus, th.Lumiere.Trait, Rect.Inflate(haut, -.5, -.5), ch, ch); d.Pop(); }
      if (bas > 0) { d.PushOpacity(bas); d.DrawRoundedRectangle(appui, null, haut, ch, ch); d.Pop(); }
      d.DrawRoundedRectangle(null, lisere, Rect.Inflate(haut, -.5, -.5), ch, ch);
      if (vu < 1) d.Pop();
    }
    static Brush Degrade(Point de, Point a, params (double, string)[] c) { var b = new LinearGradientBrush { StartPoint = de, EndPoint = a }; foreach (var x in c) b.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(x.Item2), x.Item1)); b.Freeze(); return b; }
    static Brush Rond(Point centre, double rx, double ry, params (double, string)[] c) { var b = new RadialGradientBrush { Center = centre, GradientOrigin = centre, RadiusX = rx, RadiusY = ry }; foreach (var x in c) b.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(x.Item2), x.Item1)); b.Freeze(); return b; }
    static readonly Point O = new Point(0, 0), X = new Point(1, 0), Y = new Point(0, 1);
    static readonly Brush creux = Theme.Uni("#90000000"), portee = Theme.Uni("#1E000000"), douce = Theme.Uni("#0C000000"), ombre = Theme.Uni("#20000000"), joint = Theme.Uni("#3C000000"),
      rondeur = Degrade(O, X, (0, "#30FFFFFF"), (.1, "#0CFFFFFF"), (.5, "#00FFFFFF"), (.9, "#14000000"), (1, "#38000000")), pied = Degrade(O, Y, (0, "#1CFFFFFF"), (.2, "#00FFFFFF"), (.84, "#00000000"), (1, "#48000000")),
      galbe = Degrade(O, Y, (0, "#16FFFFFF"), (.45, "#00FFFFFF"), (.6, "#00000000"), (1, "#16000000")), reflet = Rond(new Point(.3, 0), .8, .7, (0, "#20FFFFFF"), (1, "#00FFFFFF")),
      appui = Degrade(O, Y, (0, "#50000000"), (.5, "#18000000"), (1, "#10000000")), auBord = Degrade(O, X, (0, "#00FFFFFF"), (.6, "#00FFFFFF"), (1, "#FFFFFFFF")), sousIcone = Rond(new Point(.5, .5), .5, .5, (0, "#58000000"), (1, "#00000000"));
    static readonly Pen lisere = Lisere();
    static Pen Lisere() { var p = new Pen(Degrade(O, Y, (0, "#70FFFFFF"), (.18, "#22FFFFFF"), (.7, "#0CFFFFFF"), (1, "#16FFFFFF")), 1); p.Freeze(); return p; }

    /// <summary>Relief d'un panneau : ombre dessous, lumière sur l'arête du haut. Dessiné à la main, car un effet WPF rendrait le texte flou.</summary>
    internal static void Ombrer(DrawingContext d, Size t, double coin, int force) { for (int i = 1; i <= force; i++) d.DrawRoundedRectangle(Theme.Actuel.Clair ? douce : portee, null, new Rect(-i * .5, i * .9, t.Width + i, t.Height + i * .35), coin + i, coin + i); }
    internal static void Biseauter(DrawingContext d, Size t, double coin) { if (t.Width > 4 && t.Height > 4) { d.DrawRoundedRectangle(voileHaut, Theme.Actuel.Clair ? biseauDoux : biseau, new Rect(.75, .75, t.Width - 1.5, t.Height - 1.5), coin, coin); } }
    static readonly Brush voileHaut = Degrade(O, Y, (0, "#0CFFFFFF"), (.4, "#00FFFFFF"), (1, "#00FFFFFF"));
    static readonly Pen biseau = Biseau("#08FFFFFF"), biseauDoux = Biseau("#0C000000");
    static Pen Biseau(string bas) { var p = new Pen(Degrade(O, Y, (0, "#3CFFFFFF"), (.25, "#14FFFFFF"), (1, bas)), 1); p.Freeze(); return p; }
  }

  /// <summary>Un panneau en relief.</summary>
  public class Plaque : Border {
    public int Ombre { get; set; } = 5; public bool Epais;       // Epais : la tranche du verre se voit, pour le Dock et les panneaux
    protected override void OnRender(DrawingContext d) { double c = CornerRadius.TopLeft; if (c > 0 && Touche.EnVerre(this)) { Touche.Plaquer(d, RenderSize, c, Background, Epais ? Ombre : Math.Min(Ombre, 2), Epais); return; } Touche.Ombrer(d, RenderSize, c, Ombre); base.OnRender(d); Touche.Biseauter(d, RenderSize, c); }
  }

  /// <summary>Une rainure creusée : fond des jauges, des curseurs et des interrupteurs.</summary>
  public class Rainure : Border {
    static readonly Brush dedans = Dedans(0x70, 0x10), doux = Dedans(0x1C, 0x04); static readonly Pen bord = Bord(0xA0, 0x38), bordDoux = Bord(0x40, 0x70);
    /// <summary>L'ombre du bord, sur douze points seulement : un grand champ de texte reste clair.</summary>
    static Brush Dedans(byte haut, byte bas) { var b = new LinearGradientBrush(Color.FromArgb(haut, 0, 0, 0), Color.FromArgb(bas, 0, 0, 0), new Point(0, 0), new Point(0, 12)) { MappingMode = BrushMappingMode.Absolute }; b.Freeze(); return b; }
    static Pen Bord(byte haut, byte bas) { var g = new LinearGradientBrush(Color.FromArgb(haut, 0, 0, 0), Color.FromArgb(bas, 255, 255, 255), 90); g.Freeze(); var p = new Pen(g, 1); p.Freeze(); return p; }
    protected override void OnRender(DrawingContext d) { base.OnRender(d); double c = CornerRadius.TopLeft; if (RenderSize.Width > 2 && RenderSize.Height > 2) d.DrawRoundedRectangle(Theme.Actuel.Clair ? doux : dedans, Theme.Actuel.Clair ? bordDoux : bord, new Rect(.5, .5, RenderSize.Width - 1, RenderSize.Height - 1), c, c); }
  }

  /// <summary>Un jonc bombé : la partie remplie d'une jauge.</summary>
  public class Jonc : Border {
    static readonly Brush bombe = Bombe();
    static Brush Bombe() { var b = new LinearGradientBrush { EndPoint = new Point(0, 1) }; b.GradientStops.Add(new GradientStop(Color.FromArgb(0x90, 255, 255, 255), 0)); b.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), .5)); b.GradientStops.Add(new GradientStop(Color.FromArgb(0x70, 0, 0, 0), 1)); b.Freeze(); return b; }
    protected override void OnRender(DrawingContext d) { base.OnRender(d); double c = CornerRadius.TopLeft; d.DrawRoundedRectangle(bombe, null, new Rect(RenderSize), c, c); }
  }
}
