using System;
using System.Linq;
using System.Runtime.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Limpide {
  /// <summary>Les touches d'un thème, comme l'utilisateur les veut.</summary>
  [DataContract]
  class Clavier {
    [DataMember(EmitDefaultValue = false)] public string Couleur, Lueur;       // null = celle du thème
    [DataMember] public double Force = 1, Clarte;                              // éclairage de 0 à 2 ; clarté des touches de -1 à 1
    [DataMember] public bool Toujours;                                         // allumé même sans la souris
    [OnDeserializing] void Defauts(StreamingContext c) => Force = 1;
    public Clavier Copie() => (Clavier)MemberwiseClone();
    public bool Neuf => Couleur == null && Lueur == null && !Toujours && Math.Abs(Force - 1) < .01 && Math.Abs(Clarte) < .01;
  }

  /// <summary>Change la couleur des touches sans perdre leur relief ni leur motif.</summary>
  static class Teinte {
    public static Color C(string s) => (Color)ColorConverter.ConvertFromString(s);
    public static string S(Color c) => $"#{c.A:X2}{c.R:X2}{c.G:X2}{c.B:X2}";
    static double Clair(Color c) => (c.R * .299 + c.G * .587 + c.B * .114) / 255;
    static byte B(double x) => (byte)Math.Max(0, Math.Min(255, Math.Round(x)));
    static Color Mele(Color a, Color b, double t) => Color.FromArgb(a.A, B(a.R + (b.R - a.R) * t), B(a.G + (b.G - a.G) * t), B(a.B + (b.B - a.B) * t));
    /// <summary>La couleur, plus ou moins éclairée. r = 1 : elle-même ; 0 : noir ; au-delà de 1, vers le blanc.</summary>
    static Color Ombrer(Color c, double r) => r <= 1 ? Mele(Color.FromArgb(c.A, 0, 0, 0), c, r) : Mele(c, Color.FromArgb(c.A, 255, 255, 255), .8 * (1 - Math.Exp(-(r - 1) * .6)));
    static Color Regler(Color c, double k) => k >= 0 ? Mele(c, Color.FromArgb(c.A, 255, 255, 255), k * .62) : Mele(c, Color.FromArgb(c.A, 0, 0, 0), -k * .7);

    static double Lineaire(byte v) { double x = v / 255.0; return x <= .04045 ? x / 12.92 : Math.Pow((x + .055) / 1.055, 2.4); }
    public static double Contraste(Color a, Color b) { double L(Color c) => .2126 * Lineaire(c.R) + .7152 * Lineaire(c.G) + .0722 * Lineaire(c.B); double x = L(a), y = L(b); return (Math.Max(x, y) + .05) / (Math.Min(x, y) + .05); }

    // ---- OKLab : des écarts de clarté que l'œil juge égaux. Un jaune foncé reste doré et un bleu clair reste bleu, là où mêler du noir ou du blanc les salit. ----
    public static (double l, double c, double h) Oklch(Color x) {
      double r = Lineaire(x.R), g = Lineaire(x.G), b = Lineaire(x.B); double Q(double v) => Math.Pow(Math.Max(0, v), 1 / 3.0);
      double l = Q(.4122214708 * r + .5363325363 * g + .0514459929 * b), m = Q(.2119034982 * r + .6806995451 * g + .1073969566 * b), s = Q(.0883024619 * r + .2817188376 * g + .6299787005 * b);
      double A = 1.9779984951 * l - 2.4285922050 * m + .4505937099 * s, B2 = .0259040371 * l + .7827717662 * m - .8086757660 * s; return (.2104542553 * l + .7936177850 * m - .0040720468 * s, Math.Sqrt(A * A + B2 * B2), Math.Atan2(B2, A));
    }
    public static Color Oklch(double L, double c, double h) {
      L = Math.Max(0, Math.Min(1, L));
      for (int n = 0; ; n++, c *= .92) {       // une couleur que l'écran ne sait pas montrer perd un peu d'intensité, jamais sa teinte
        double a = c * Math.Cos(h), b = c * Math.Sin(h), l = Math.Pow(L + .3963377774 * a + .2158037573 * b, 3), m = Math.Pow(L - .1055613458 * a - .0638541728 * b, 3), s = Math.Pow(L - .0894841775 * a - 1.2914855480 * b, 3);
        double r = 4.0767416621 * l - 3.3077115913 * m + .2309699292 * s, g = -1.2684380046 * l + 2.6097574011 * m - .3413193965 * s, u = -.0041960863 * l - .7034186147 * m + 1.7076147010 * s;
        if (n < 60 && (Math.Min(r, Math.Min(g, u)) < -.002 || Math.Max(r, Math.Max(g, u)) > 1.002)) continue;
        double V(double x) { x = Math.Max(0, Math.Min(1, x)); return 255 * (x <= .0031308 ? 12.92 * x : 1.055 * Math.Pow(x, 1 / 2.4) - .055); } return Color.FromRgb(B(V(r)), B(V(g)), B(V(u)));
      }
    }

    /// <summary>Les six couleurs d'une touche (flancs, dessus, arête, texte), tirées d'une seule. L'encre garde un soupçon de la teinte et reste toujours lisible.</summary>
    public static string[] Peindre(string[] n, Clavier r) {
      if (r == null || r.Couleur == null && Math.Abs(r.Clarte) < .01) return null;
      var l = n.Select(C).ToArray();
      if (r.Couleur == null) for (int i = 0; i < 4; i++) l[i] = Regler(l[i], r.Clarte);
      else {
        var (L, c, h) = Oklch(C(r.Couleur)); L = Math.Max(.2, Math.Min(.97, L + r.Clarte * (r.Clarte > 0 ? (.97 - L) * .7 : (L - .2) * .8)));
        double creux = .09 + .09 * L;       // les touches claires ont des flancs plus marqués, sinon elles paraissent plates
        l[3] = Oklch(Math.Min(.995, L + .03), c * .97, h); l[2] = Oklch(L - .025, c, h); l[0] = Oklch(Math.Max(.1, L - creux), c * .98, h); l[1] = Oklch(Math.Max(.07, L - creux * 2), c * .9, h);
      }
      Color dessus = Mele(l[2], l[3], .5);
      if (Contraste(l[5], dessus) < 4.5) { var (_, c, h) = Oklch(dessus); Color clair = Oklch(.985, Math.Min(.02, c), h), sombre = Oklch(.2, Math.Min(.045, c), h); l[5] = Contraste(clair, dessus) >= Math.Min(4.5, Contraste(sombre, dessus)) ? clair : sombre; }
      return l.Select(S).ToArray();
    }
    /// <summary>La lumière : celle choisie, sinon celle de la couleur des touches, sinon celle du thème.</summary>
    public static Color Lumiere(Theme t) { var r = t.Reglee; if (r?.Lueur != null) return C(r.Lueur); if (r?.Couleur == null) return C(t.Eclat ?? t.Couleurs["Accent"]); var (h, s, _) = Tsl(C(r.Couleur)); return De(h, s, 1); }

    /// <summary>Le motif des touches dans la couleur choisie : on garde ses ombres et ses lumières, on remplace le reste.</summary>
    public static ImageSource Image(ImageSource image, Theme t) {
      var r = t.Reglee; if (r == null || t.Png || r.Couleur == null && Math.Abs(r.Clarte) < .01 || !(image is BitmapSource b)) return image;
      if (b.Format != PixelFormats.Bgr32) { b = new FormatConvertedBitmap(b, PixelFormats.Bgr32, null, 0); }
      int l = b.PixelWidth, h = b.PixelHeight, pas = l * 4; var p = new byte[pas * h]; b.CopyPixels(p, pas, 0);
      if (r.Couleur == null) { var table = new byte[256]; for (int i = 0; i < 256; i++) table[i] = Regler(Color.FromRgb((byte)i, 0, 0), r.Clarte).R; for (int i = 0; i < p.Length; i++) p[i] = table[p[i]]; }
      else {
        long somme = 0; for (int i = 0; i < p.Length; i += 4) somme += (p[i] * 29 + p[i + 1] * 150 + p[i + 2] * 77) >> 8; double moyen = Math.Max(18, somme / (p.Length / 4.0));
        var c = C(r.Couleur); var table = Enumerable.Range(0, 256).Select(i => Regler(Ombrer(c, .25 + .75 * i / moyen), r.Clarte)).ToArray();
        for (int i = 0; i < p.Length; i += 4) { var x = table[(p[i] * 29 + p[i + 1] * 150 + p[i + 2] * 77) >> 8]; p[i] = x.B; p[i + 1] = x.G; p[i + 2] = x.R; }
      }
      var s = BitmapSource.Create(l, h, 96, 96, PixelFormats.Bgr32, null, p, pas); s.Freeze(); return s;
    }

    // ---- Teinte (0 à 360), intensité et éclat (0 à 1) ----
    public static (double t, double s, double v) Tsl(Color c) { double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0, M = Math.Max(r, Math.Max(g, b)), m = Math.Min(r, Math.Min(g, b)), d = M - m; double t = d == 0 ? 0 : M == r ? (g - b) / d : M == g ? 2 + (b - r) / d : 4 + (r - g) / d; return ((t * 60 + 360) % 360, M == 0 ? 0 : d / M, M); }
    public static Color De(double t, double s, double v) { double F(double n) { double k = (n + t / 60) % 6; return v - v * s * Math.Max(0, Math.Min(1, Math.Min(k, 4 - k))); } return Color.FromRgb(B(F(5) * 255), B(F(3) * 255), B(F(1) * 255)); }

    // ---- Dans la page Thèmes ----
    static readonly (string nom, string c)[] Touches = { ("Blanc", "#F1F2F4"), ("Gris", "#8B9099"), ("Noir", "#26282C"), ("Rouge", "#C4373C"), ("Orange", "#E07A2E"), ("Jaune", "#E8B93A"), ("Vert", "#3E9C5B"), ("Turquoise", "#2A9DA3"), ("Bleu", "#3A74D0"), ("Violet", "#7B54C9"), ("Rose", "#DB6A9C") },
      Lueurs = { ("Blanche", "#FFFFFF"), ("Chaude", "#FFC98A"), ("Rouge", "#FF4A4A"), ("Orange", "#FF9A2E"), ("Jaune", "#FFE14A"), ("Verte", "#4AFF8C"), ("Turquoise", "#3CF5E6"), ("Bleue", "#4AA8FF"), ("Violette", "#A66BFF"), ("Rose", "#FF6BC0") };

    static Button Pastille(string nom, string couleur, bool choisie, Action clic) {
      var g = new Grid { Width = 26, Height = 26 }; if (couleur == null) g.Children.Add(UI.Icone("palette", 17, "Texte")); else g.Children.Add(new Ellipse { Fill = Theme.Uni(couleur), Margin = new Thickness(3) });
      var tour = new Ellipse { StrokeThickness = choisie ? 2 : 1 }; tour.SetResourceReference(Shape.StrokeProperty, choisie ? "Accent" : "Bord"); g.Children.Add(tour);
      var b = UI.Bouton(g, clic); b.Padding = new Thickness(0); b.Margin = new Thickness(3, 2, 3, 2); b.ToolTip = nom; System.Windows.Automation.AutomationProperties.SetName(b, nom); return b;
    }

    /// <summary>Couleur des touches et éclairage du thème en place. Chaque geste se voit tout de suite, sur toutes les touches.</summary>
    public static UIElement Reglages(Action refaire) {
      var t = Theme.Actuel; var r = t.Reglee?.Copie() ?? new Clavier(); var tout = new StackPanel(); Button remettre = null, partout = null; var lignes = new System.Collections.Generic.List<UIElement>();
      var bientot = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(45) }; var garder = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
      bientot.Tick += (s, e) => { bientot.Stop(); Poser(); }; garder.Tick += (s, e) => { garder.Stop(); Config.I.Ecrire(); Memoire.Alleger(); };
      void Poser() { if (r.Neuf) Config.I.Claviers.Remove(t.Id); else Config.I.Claviers[t.Id] = r; remettre.IsEnabled = partout.IsEnabled = !r.Neuf; Theme.Repeindre(); garder.Stop(); garder.Start(); }
      void Vite() { if (!bientot.IsEnabled) bientot.Start(); }
      FrameworkElement Choix(string titre, (string nom, string c)[] l, Func<string> lire, Action<string> mettre, string genre) {
        var rang = new WrapPanel { Margin = new Thickness(-3, 6, 0, 0) }; var fin = new StackPanel { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 8, 0, 2) }; bool libre = false;
        void Remplir() {
          rang.Children.Clear(); var ici = lire(); void P(string nom, string c, bool oui, Action a) => rang.Children.Add(Pastille(genre + " : " + nom, c, oui, a));
          P("celle du thème", titre[0] == 'C' ? t.Normale[3] : S(Lumiere(new Theme { Id = "", Eclat = t.Eclat, Couleurs = t.Couleurs })), ici == null, () => { libre = false; fin.Visibility = Visibility.Collapsed; mettre(null); Poser(); Remplir(); });
          foreach (var x in l) P(x.nom, x.c, ici == x.c, () => { libre = false; fin.Visibility = Visibility.Collapsed; mettre(x.c); Poser(); Remplir(); });
          bool autre = libre || ici != null && !l.Any(x => x.c == ici); P("une autre", autre && ici != null ? ici : null, autre, () => { libre = true; Regler3(); fin.Visibility = Visibility.Visible; });
        }
        void Regler3() {
          var (te, sa, ec) = Tsl(C(lire() ?? "#3A74D0")); fin.Children.Clear(); void Dire() { mettre(S(De(te, sa, ec))); Vite(); Remplir(); }
          UIElement K(string nom, double max, double v, Action<double> a) { var k = UI.Curseur(0, max, v, x => { a(x); Dire(); }, genre + ", " + nom.ToLower()); var d = new DockPanel { Margin = new Thickness(0, 2, 0, 2) }; var n = UI.Texte(nom, 12.5, "Gris"); n.Width = 74; n.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(n, Dock.Left); d.Children.Add(n); d.Children.Add(k); return d; }
          fin.Children.Add(K("Teinte", 359, te, x => te = x)); fin.Children.Add(K("Intensité", 1, sa, x => sa = x)); if (titre[0] == 'C') fin.Children.Add(K("Éclat", 1, ec, x => ec = x));
        }
        Remplir(); var p = new StackPanel { Margin = new Thickness(0, 10, 0, 10) }; p.Children.Add(UI.Texte(titre, 13.5, "Texte")); p.Children.Add(rang); p.Children.Add(fin); return p;
      }
      FrameworkElement Reglette(string titre, string detail, double min, double max, double v, Action<double> a) { var k = UI.Curseur(min, max, v, x => { a(x); Vite(); }, titre); k.Width = 190; return UI.Ligne(null, titre, detail, k); }
      lignes.Add(Choix("Couleur des touches", Touches, () => r.Couleur, c => r.Couleur = c, "Touches")); lignes.Add(Reglette("Clarté des touches", "Plus foncées à gauche, plus claires à droite.", -1, 1, r.Clarte, x => r.Clarte = Math.Abs(x) < .06 ? 0 : x));
      lignes.Add(Choix("Éclairage", Lueurs, () => r.Lueur, c => r.Lueur = c, "Lumière")); lignes.Add(Reglette("Force de l'éclairage", "Tout à gauche, il est éteint.", 0, 2, r.Force, x => r.Force = x));
      lignes.Add(UI.Ligne(null, "Toujours allumé", "Les touches restent éclairées, même sans la souris dessus.", UI.Inter(r.Toujours, v => { r.Toujours = v; Poser(); }, "Toujours allumé")));
      remettre = UI.Bouton("Comme au début", () => { Config.I.Claviers.Remove(t.Id); Config.I.Ecrire(); Theme.Repeindre(); refaire(); }, "Second"); partout = UI.Bouton("Mettre sur tous les thèmes", () => { foreach (var x in Theme.Tous) Config.I.Claviers[x.Id] = r.Copie(); Config.I.Ecrire(); Theme.Repeindre(); refaire(); }, "Second"); remettre.IsEnabled = partout.IsEnabled = !r.Neuf; partout.Margin = new Thickness(0, 0, 8, 0);
      var bas = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right }; bas.Children.Add(partout); bas.Children.Add(remettre); tout.Children.Add(UI.Groupe(lignes)); bas.Margin = new Thickness(0, 12, 0, 0); tout.Children.Add(bas);
      tout.Unloaded += (s, e) => { bientot.Stop(); if (garder.IsEnabled) { garder.Stop(); Config.I.Ecrire(); } }; return tout;
    }
  }
}
