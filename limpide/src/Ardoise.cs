using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Limpide {
  /// <summary>Une image sur laquelle on dessine : crayon, flèche, cadre, texte, cache, recadrage. L'image d'origine n'est jamais modifiée avant « enregistrer ».</summary>
  sealed class Ardoise : Viewbox {
    public BitmapSource Fond { get; private set; } readonly Grid pile = new Grid { ClipToBounds = true }; readonly Image image = new Image { Stretch = Stretch.Fill }; readonly Canvas toile = new Canvas { Background = Brushes.Transparent }; readonly Stack<Action> defaire = new Stack<Action>(); Point debut; UIElement encours; Polyline trait;
    public string Outil = "crayon"; public Color Couleur = Color.FromRgb(0xFF, 0x3B, 0x30); public event Action Change; public bool Touchee => toile.Children.Count > 0; double K => Math.Max(2, Math.Max(Fond.PixelWidth, Fond.PixelHeight) / 320.0);
    public Ardoise(BitmapSource i, bool agrandir = false) { Stretch = Stretch.Uniform; StretchDirection = agrandir ? StretchDirection.Both : StretchDirection.DownOnly; pile.Children.Add(image); pile.Children.Add(toile); Child = pile; RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality); Poser(i); toile.MouseLeftButtonDown += Bas; toile.MouseMove += Bouge; toile.MouseLeftButtonUp += Haut; toile.LostMouseCapture += (s, e) => { if (encours != null) Fini(); }; }
    void Poser(BitmapSource i) { Fond = i; image.Source = i; pile.Width = i.PixelWidth; pile.Height = i.PixelHeight; }
    public void Annuler() { if (defaire.Count > 0) { defaire.Pop()(); Change?.Invoke(); } }
    SolidColorBrush B => new SolidColorBrush(Couleur);
    void Ajouter(UIElement e) { toile.Children.Add(e); defaire.Push(() => toile.Children.Remove(e)); Change?.Invoke(); }
    void Bas(object s, MouseButtonEventArgs e) {
      if (e.OriginalSource is TextBox || Cadre(e.OriginalSource as DependencyObject)) return; Keyboard.ClearFocus(); debut = e.GetPosition(toile);
      if (Outil == "texte") { var t = new TextBox { FontSize = K * 9, FontWeight = FontWeights.SemiBold, Foreground = B, CaretBrush = B, Background = Brushes.Transparent, BorderThickness = new Thickness(0), FontFamily = UI.Police, AcceptsReturn = true, MinWidth = K * 10 }; Canvas.SetLeft(t, debut.X); Canvas.SetTop(t, debut.Y - K * 6); Ajouter(t); t.LostKeyboardFocus += (a, b) => { if (t.Text.Trim() == "") toile.Children.Remove(t); }; Dispatcher.BeginInvoke(new Action(() => t.Focus())); e.Handled = true; return; }
      if (Outil == "crayon" || Outil == "surligner") { trait = new Polyline { Stroke = Outil == "crayon" ? B : new SolidColorBrush(Color.FromArgb(0x70, 0xFF, 0xE0, 0x20)), StrokeThickness = Outil == "crayon" ? K : K * 8, StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = Outil == "crayon" ? PenLineCap.Round : PenLineCap.Flat, StrokeEndLineCap = Outil == "crayon" ? PenLineCap.Round : PenLineCap.Flat }; trait.Points.Add(debut); encours = trait; }
      else if (Outil == "fleche") encours = new Path { Stroke = B, Fill = B, StrokeThickness = K * 1.3, StrokeLineJoin = PenLineJoin.Round };
      else encours = new Rectangle { Stroke = Outil == "cadre" ? B : Outil == "recadrer" ? Brushes.White : null, StrokeThickness = Outil == "cadre" ? K * 1.2 : K, StrokeDashArray = Outil == "recadrer" ? new DoubleCollection { 4, 3 } : null, Fill = Outil == "cacher" ? Brushes.Black : Outil == "recadrer" ? new SolidColorBrush(Color.FromArgb(0x40, 255, 255, 255)) : null, RadiusX = Outil == "cadre" ? K : 0, RadiusY = Outil == "cadre" ? K : 0 };
      toile.Children.Add(encours); toile.CaptureMouse(); e.Handled = true;
    }
    bool Cadre(DependencyObject o) { for (; o is Visual && o != toile; o = VisualTreeHelper.GetParent(o)) if (o is TextBox) return true; return false; }
    Rect Zone(Point p) { var r = new Rect(debut, p); r.Intersect(new Rect(0, 0, pile.Width, pile.Height)); return r; }
    void Bouge(object s, MouseEventArgs e) {
      if (encours == null) return; var p = e.GetPosition(toile); if (encours == trait && trait != null) { trait.Points.Add(p); return; } if (encours is Path f) { var v = p - debut; double l = v.Length; if (l < 1) return; v.Normalize(); var n = new Vector(-v.Y, v.X); double t = Math.Min(K * 8, l * .5); var q = p - v * t; var g = new PathGeometry(); var a = new PathFigure { StartPoint = debut, IsFilled = false }; a.Segments.Add(new LineSegment(q, true)); var b = new PathFigure { StartPoint = p, IsClosed = true }; b.Segments.Add(new LineSegment(q + n * t * .55, true)); b.Segments.Add(new LineSegment(q - n * t * .55, true)); g.Figures.Add(a); g.Figures.Add(b); f.Data = g; return; }
      if (encours is Rectangle r) { var z = Zone(p); if (z.IsEmpty) return; Canvas.SetLeft(r, z.X); Canvas.SetTop(r, z.Y); r.Width = z.Width; r.Height = z.Height; }
    }
    void Haut(object s, MouseButtonEventArgs e) { if (encours != null) { Fini(); toile.ReleaseMouseCapture(); } }
    void Fini() {
      var x = encours; encours = null; trait = null; toile.Children.Remove(x); if (x is Rectangle r) { if (double.IsNaN(r.Width) || r.Width < 4 || r.Height < 4) return; if (Outil == "recadrer") { Recadrer(new Int32Rect((int)Canvas.GetLeft(r), (int)Canvas.GetTop(r), (int)r.Width, (int)r.Height)); return; } } if (x is Path p && p.Data == null) return; Ajouter(x);
    }
    void Recadrer(Int32Rect z) { var avant = Fond; var mis = toile.Children.Cast<UIElement>().ToList(); var plat = Rendre(); z.Width = Math.Min(z.Width, plat.PixelWidth - z.X); z.Height = Math.Min(z.Height, plat.PixelHeight - z.Y); if (z.Width < 4 || z.Height < 4) return; var c = new WriteableBitmap(new CroppedBitmap(plat, z)); c.Freeze(); toile.Children.Clear(); Poser(c); defaire.Push(() => { toile.Children.Clear(); Poser(avant); foreach (var m in mis) toile.Children.Add(m); }); Change?.Invoke(); }
    public void Tourner() { var avant = Fond; var mis = toile.Children.Cast<UIElement>().ToList(); var c = new WriteableBitmap(new TransformedBitmap(Rendre(), new RotateTransform(90))); c.Freeze(); toile.Children.Clear(); Poser(c); defaire.Push(() => { toile.Children.Clear(); Poser(avant); foreach (var m in mis) toile.Children.Add(m); }); Change?.Invoke(); }
    /// <summary>Une signature posée, qu'on déplace à la souris.</summary>
    public void Coller(BitmapSource s) { double l = Fond.PixelWidth * .28; var i = new Image { Source = s, Width = l, Cursor = Cursors.SizeAll }; Canvas.SetLeft(i, Fond.PixelWidth * .6); Canvas.SetTop(i, Fond.PixelHeight * .78); Point d = default; i.MouseLeftButtonDown += (a, e) => { d = e.GetPosition(i); i.CaptureMouse(); e.Handled = true; }; i.MouseMove += (a, e) => { if (!i.IsMouseCaptured) return; var p = e.GetPosition(toile) - d; Canvas.SetLeft(i, p.X); Canvas.SetTop(i, p.Y); e.Handled = true; }; i.MouseLeftButtonUp += (a, e) => { i.ReleaseMouseCapture(); e.Handled = true; }; i.MouseWheel += (a, e) => { i.Width = Math.Max(20, Math.Min(Fond.PixelWidth, i.Width * (e.Delta > 0 ? 1.08 : .93))); e.Handled = true; }; Ajouter(i); }
    /// <summary>L'image et ses dessins, à la taille d'origine.</summary>
    public BitmapSource Rendre() {
      if (toile.Children.Count == 0) return Fond; return Peindre(true); }
    /// <summary>Les dessins seuls, sur fond transparent.</summary>
    public BitmapSource Calque() => Peindre(false);
    /// <summary>Un cache noir doit effacer ce qu'il y a dessous, pas seulement le couvrir.</summary>
    public bool Cache => toile.Children.OfType<Rectangle>().Any(r => r.Fill == Brushes.Black);
    BitmapSource Peindre(bool fond) { Keyboard.ClearFocus(); var v = new DrawingVisual(); int l = Fond.PixelWidth, h = Fond.PixelHeight; toile.Measure(new Size(l, h)); toile.Arrange(new Rect(0, 0, l, h)); toile.UpdateLayout(); using (var d = v.RenderOpen()) { if (fond) d.DrawImage(Fond, new Rect(0, 0, l, h)); d.DrawRectangle(new VisualBrush(toile) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top, ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, l, h) }, null, new Rect(0, 0, l, h)); } var r = new RenderTargetBitmap(l, h, 96, 96, PixelFormats.Pbgra32); r.Render(v); r.Freeze(); return r;
    }
    /// <summary>Les outils, dans l'ordre où l'on s'en sert.</summary>
    public IEnumerable<Button> Outils(bool recadrer = true) {
      var l = new List<Button>(); Button T(string id, string ic, string nom) { Button b = null; b = UI.Bouton(UI.Icone(ic, 17, "Herite"), () => { Outil = id; foreach (var x in l.Where(x => x.Tag != null)) x.SetResourceReference(StyleProperty, x == b ? "ToucheClaire" : "Touche"); toile.Cursor = id == "texte" ? Cursors.IBeam : Cursors.Cross; }, id == Outil ? "ToucheClaire" : "Touche"); b.Tag = id; l.Add(b); return Habiller(b, nom); }
      T("crayon", "crayon", "Crayon"); T("surligner", "surligner", "Surligner"); T("fleche", "fleche", "Flèche"); T("cadre", "cadre", "Cadre"); T("texte", "texte", "Texte"); T("cacher", "cacher", "Cacher sous du noir"); if (recadrer) T("recadrer", "recadrer", "Recadrer"); toile.Cursor = Cursors.Cross;
      Button c = null; var rond = new Ellipse { Width = 15, Height = 15, Fill = B }; c = UI.Bouton(rond, () => { var m = new ContextMenu(); foreach (var (n, x) in new[] { ("Rouge", "#FF3B30"), ("Bleu", "#1E7BFF"), ("Vert", "#22B14C"), ("Jaune", "#FFCC00"), ("Noir", "#111111"), ("Blanc", "#FFFFFF") }) m.Items.Add(UI.Entree(n, () => { Couleur = (Color)ColorConverter.ConvertFromString(x); rond.Fill = B; })); m.PlacementTarget = c; m.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom; m.IsOpen = true; }, "Touche"); l.Add(Habiller(c, "Couleur")); l.Add(Habiller(UI.Bouton(UI.Icone("retour", 17, "Herite"), Annuler, "Touche"), "Annuler le dernier trait")); return l;
    }
    static Button Habiller(Button b, string nom) { b.Width = b.Height = 32; b.Padding = new Thickness(0); b.Margin = new Thickness(3, 0, 0, 0); b.ToolTip = nom; b.Focusable = false; System.Windows.Automation.AutomationProperties.SetName(b, nom); System.Windows.Shell.WindowChrome.SetIsHitTestVisibleInChrome(b, true); return b; }
  }
}
