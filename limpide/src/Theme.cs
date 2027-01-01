using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Limpide {
  /// <summary>Un thème : des couleurs, un décor pour les touches et un autre pour les fonds. « toile » est tracé, les autres sont des images de themes/.</summary>
  public class Theme {
    public string Id, Nom, Detail, Eclat;      // Eclat : couleur de l'éclairage des touches, l'accent par défaut
    public bool Clair, Png, Image = true;
    public double Arrondi = 1, Lisible = .34, Vif = .9, Fond = 1;       // arrondi des angles, force du décor sous un texte, sous une icône, et derrière les pages
    // Touche normale et touche choisie : flanc (haut, bas), dessus (haut, bas), arête, texte
    public string[] Normale, Choisie; public Dictionary<string, string> Couleurs;

    static Dictionary<string, string> Palette(string texte, string gris, string accent, string surAccent, string fond, string flanc, string carte, string eteint, string creux, string menu, string voile, string panneau, string goutte, bool clair = false) => new Dictionary<string, string> {
      ["Texte"] = texte, ["Gris"] = gris, ["Accent"] = accent, ["SurAccent"] = surAccent, ["Fond"] = fond, ["Flanc"] = flanc, ["Carte"] = carte, ["Eteint"] = eteint, ["Creux"] = creux, ["Menu"] = menu, ["Voile"] = voile, ["Panneau"] = panneau, ["Goutte"] = goutte,
      ["Bord"] = clair ? "#26000000" : "#24FFFFFF", ["Survol"] = clair ? "#14000000" : "#1AFFFFFF", ["Champ"] = clair ? "#0E000000" : "#12FFFFFF" };
    static readonly string[] Blanche = { "#D5D7DB", "#8F939B", "#E9EBEE", "#FFFFFF", "#FFFFFF", "#101114" };

    public static readonly Theme[] Tous = {
      new Theme { Id = "toile", Nom = "Toile", Detail = "Noir mat et fils blancs", Image = false, Lisible = .16, Vif = .8,
        Normale = new[] { "#555A62", "#24272B", "#2C2F34", "#3E4148", "#2EFFFFFF", "#F4F5F7" }, Choisie = Blanche,
        Couleurs = Palette("#F4F5F7", "#A3A7AF", "#F4F5F7", "#101114", "#17181B", "#0E0F11", "#1F2124", "#3C3F45", "#0B0C0D", "#FA151619", "#EC0C0D0F", "#F50E0F11", "#F4F5F7") },
      new Theme { Id = "trou", Nom = "Trou noir", Detail = "Lumière courbée et disque en feu", Lisible = .42, Vif = 1,
        Normale = new[] { "#3A281C", "#120A06", "#2A1C14", "#3D2A1E", "#40FFC98A", "#FFF3E4" }, Choisie = new[] { "#F0A552", "#8A3F12", "#FFD08A", "#FFEBC8", "#FFF6E6", "#241205" },
        Couleurs = Palette("#FFF3E4", "#BFA48E", "#FFC47A", "#241205", "#150D09", "#0D0805", "#21160F", "#4A382C", "#0A0604", "#FA1A110C", "#DE0D0805", "#F2100A06", "#FFF6E6") },
      new Theme { Id = "cafe", Nom = "Café renversé", Detail = "Touches ivoire et café qui coule", Clair = true, Png = true, Eclat = "#FF9A2E", Lisible = .45, Vif = 1, Fond = .75,
        Normale = new[] { "#DAD5C9", "#A39C8C", "#FBF9F4", "#EDE9DF", "#FFFFFF", "#2A1A10" }, Choisie = new[] { "#8A4A1A", "#2C1206", "#7A3C12", "#52240A", "#66FFD9A8", "#FFF4E6" },
        Couleurs = Palette("#2A1A10", "#75665A", "#6B3410", "#FFF4E6", "#F1EEE6", "#DFDACE", "#FBF9F5", "#C9C1B2", "#D8D2C5", "#FCF8F5EE", "#F0EFEBE2", "#F7ECE8DE", "#FFF4E6", true) },
      new Theme { Id = "blocs", Nom = "Blocs", Detail = "Herbe, terre et minerais en pixels", Arrondi = 0, Lisible = .42, Vif = 1,
        Normale = new[] { "#5F432F", "#2E1F14", "#4A3525", "#5A4230", "#50FFFFFF", "#FFFFFF" }, Choisie = new[] { "#4E8A2C", "#2C5416", "#6DB03E", "#5D9A33", "#90D8FFB0", "#FFFFFF" },
        Couleurs = Palette("#FFFFFF", "#C4B5A6", "#6DB03E", "#FFFFFF", "#2B2019", "#1E1610", "#382A20", "#5E4C3E", "#17100B", "#FC2B2019", "#D81E1610", "#F5241A13", "#5DECF5") },
      new Theme { Id = "maille", Nom = "Maille", Detail = "Tissu technique gris", Lisible = .55, Vif = .9,
        Normale = new[] { "#4A4746", "#1C1B1A", "#3A3837", "#4B4846", "#30FFFFFF", "#F6F4F2" }, Choisie = new[] { "#CFCAC4", "#87827C", "#E4E0DA", "#F7F4F0", "#FFFFFF", "#1B1A19" },
        Couleurs = Palette("#F6F4F2", "#B0ABA6", "#E4E0DA", "#1B1A19", "#232221", "#181716", "#2D2B2A", "#504D4A", "#121110", "#FC222120", "#D6181716", "#F51C1B1A", "#F6F4F2") },
      new Theme { Id = "jean", Nom = "Jean noir", Detail = "Denim délavé, surpiqûre cuivre", Lisible = .55, Vif = .95,
        Normale = new[] { "#45474D", "#17181B", "#33353A", "#43464C", "#30FFFFFF", "#F3F4F7" }, Choisie = new[] { "#D08A3C", "#7C4C18", "#E2A055", "#F0B974", "#FFE2BC", "#221406" },
        Couleurs = Palette("#F3F4F7", "#A9ACB5", "#E2A055", "#221406", "#1E1F23", "#141518", "#282A2F", "#4A4D55", "#0E0F11", "#FC1E1F23", "#D6141518", "#F5191A1D", "#F0B974") },
      new Theme { Id = "pluie", Nom = "Pluie", Detail = "Gouttes sur la vitre", Lisible = .5, Vif = 1,
        Normale = new[] { "#4A5753", "#161C1A", "#2E3937", "#3E4B48", "#48FFFFFF", "#F2F7F6" }, Choisie = new[] { "#B9CBCF", "#647679", "#D6E4E7", "#F1F8F9", "#FFFFFF", "#14201D" },
        Couleurs = Palette("#F2F7F6", "#A9B8B5", "#CFE3E6", "#14201D", "#18201E", "#101615", "#222C2A", "#43514E", "#0B100F", "#FA18201E", "#C8101615", "#F2131A18", "#FFFFFF") },
      new Theme { Id = "automne", Nom = "Automne", Detail = "Tapis de feuilles d'érable", Lisible = .40, Vif = 1,
        Normale = new[] { "#7A3414", "#2C0F06", "#4A2010", "#5E2A14", "#50FFD9A0", "#FFF5E6" }, Choisie = new[] { "#E08A14", "#8F4206", "#F9B92E", "#FFD460", "#FFF0B8", "#2E1204" },
        Couleurs = Palette("#FFF5E6", "#D0AE96", "#F9B92E", "#2E1204", "#26120B", "#1A0B06", "#351A10", "#63402F", "#140804", "#FC26120B", "#D01A0B06", "#F5200E08", "#FFF5E6") },
      new Theme { Id = "planche", Nom = "Planche-contact", Detail = "Pellicule et crayon rouge, comme le site", Arrondi = .35, Lisible = .17, Vif = .95,
        Normale = new[] { "#3A3A3C", "#0E0E0E", "#242424", "#343434", "#38FFFFFF", "#ECEBE7" }, Choisie = new[] { "#C01E23", "#6A0C10", "#E0262B", "#D12126", "#70FFB8B8", "#FFFFFF" },
        Couleurs = Palette("#ECEBE7", "#A4A4A0", "#E0262B", "#FFFFFF", "#121211", "#0B0B0A", "#1C1C1B", "#414140", "#060606", "#FC121211", "#D80B0B0A", "#F50B0B0A", "#FFFFFF") },
      new Theme { Id = "redless", Nom = "Redless", Detail = "Le jeu : néons et cases vertes", Arrondi = .35, Lisible = .34, Vif = .95,
        Normale = new[] { "#16455A", "#061019", "#0B1D2B", "#10293A", "#B036C9FF", "#D9F4FF" }, Choisie = new[] { "#19C96A", "#0A5A2E", "#2BFF8A", "#22DB77", "#B0D0FFE6", "#032213" },
        Couleurs = Palette("#D9F4FF", "#86AFC4", "#2BFF8A", "#032213", "#071420", "#040A11", "#0B1D2B", "#1F4257", "#02060A", "#FA071420", "#D0040A11", "#F2050D16", "#FFFFFF") },
    };

    public static Theme Actuel { get; private set; } = Tous[0];
    public static Theme ParId(string id) => Tous.FirstOrDefault(t => t.Id == id) ?? Tous[0];
    static readonly double[] Coins = { 5, 6, 7, 8, 9, 10, 12, 13 };

    /// <summary>Change de thème sans rien rouvrir : les couleurs suivent les ressources, les touches et les fonds se redessinent.</summary>
    public static void Appliquer(string id) {
      var t = ParId(id); Actuel = t; fond = null; idTouches = null; var r = Application.Current.Resources;
      foreach (var c in t.Couleurs) r[c.Key] = Uni(c.Value);
      var g = (Color)ColorConverter.ConvertFromString(t.Couleurs["Goutte"]); byte l = (byte)((g.R * .3 + g.G * .59 + g.B * .11) * .66); var gris = new SolidColorBrush(Color.FromRgb(l, l, (byte)Math.Min(255, l * 1.04))); gris.Freeze(); r["GoutteGrise"] = gris;
      foreach (var c in Coins) r["Coin" + c] = new CornerRadius(c * t.Arrondi);
      foreach (Window w in Application.Current.Windows) Redessiner(w);
      Memoire.Alleger();
    }
    /// <summary>Le choix du thème, pour les applis ouvertes sans Limpide.</summary>
    public static void Menu(System.Windows.Controls.Button sous, Action apres = null) { var m = new System.Windows.Controls.ContextMenu(); foreach (var t in Tous) { var e = UI.Entree(t.Nom, () => { Config.I.Theme = t.Id; Config.I.Ecrire(); Appliquer(t.Id); apres?.Invoke(); }); e.IsChecked = t == Actuel; m.Items.Add(e); } m.PlacementTarget = sous; m.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom; m.IsOpen = true; }
    public static UIElement Ligne() { System.Windows.Controls.Button b = null; b = UI.Bouton(Actuel.Nom, () => Menu(b, () => b.Content = Actuel.Nom), "Second"); System.Windows.Automation.AutomationProperties.SetName(b, "Thème"); return UI.Ligne(null, "Thème", "Les couleurs et le décor des touches.", b); }
    public static System.Windows.Controls.Button Petit() { System.Windows.Controls.Button b = null; b = UI.Bouton(UI.Icone("palette", 17, "Herite"), () => Menu(b), "Touche"); b.Width = b.Height = 32; b.Padding = new Thickness(0); b.ToolTip = "Changer de thème"; b.Focusable = false; System.Windows.Automation.AutomationProperties.SetName(b, "Changer de thème"); System.Windows.Shell.WindowChrome.SetIsHitTestVisibleInChrome(b, true); return b; }
    static void Redessiner(DependencyObject o) {
      if (o is Touche || o is Toile) ((UIElement)o).InvalidateVisual();
      for (int i = 0, n = VisualTreeHelper.GetChildrenCount(o); i < n; i++) Redessiner(VisualTreeHelper.GetChild(o, i));
    }

    public static SolidColorBrush Uni(string c) { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(c)); b.Freeze(); return b; }
    static Brush Degrade(string haut, string bas) { var b = new LinearGradientBrush((Color)ColorConverter.ConvertFromString(haut), (Color)ColorConverter.ConvertFromString(bas), 90); b.Freeze(); return b; }
    Aspect normale, choisie;
    internal Aspect Apparence(bool claire) => claire ? choisie ?? (choisie = new Aspect(Choisie)) : normale ?? (normale = new Aspect(Normale));
    Eclairage lumiere;
    internal Eclairage Lumiere => lumiere ?? (lumiere = new Eclairage((Color)ColorConverter.ConvertFromString(Eclat ?? Couleurs["Accent"])));
    /// <summary>Le rétroéclairage d'une touche : halo autour, flancs allumés, lueur qui monte sur le dessus.</summary>
    internal class Eclairage {
      public readonly Brush Halo, Flancs, Dessus; public readonly Pen Trait;
      public Eclairage(Color c) {
        Color A(byte a) => Color.FromArgb(a, c.R, c.G, c.B);
        Halo = new SolidColorBrush(A(0x30)); Flancs = new LinearGradientBrush(A(0x38), A(0xC8), 90); Dessus = new LinearGradientBrush(A(0x0C), A(0x48), 90); Trait = new Pen(new SolidColorBrush(A(0xD0)), 1.2);
        foreach (var x in new Freezable[] { Halo, Flancs, Dessus, Trait }) x.Freeze();
      }
    }
    internal class Aspect {
      public readonly Brush Flanc, Dessus, Texte; public readonly Pen Bord, Arete;
      public Aspect(string[] c) { Flanc = Degrade(c[0], c[1]); Dessus = Degrade(c[2], c[3]); Texte = Uni(c[5]); Arete = new Pen(Uni(c[4]), 1); Arete.Freeze(); Bord = new Pen(Uni("#A0000000"), 1); Bord.Freeze(); }
    }

    // ---- Images : seul le thème utilisé reste en mémoire, à la taille utile pour l'écran ----
    static int Largeur(int pleine, double utile) { if (!Config.I.Leger) return 0; Natif.EcranPrincipal(out var k); return (int)Math.Min(pleine, utile * Math.Max(1, k)); }
    static ImageSource touches, fond; static string idTouches; readonly WeakReference<ImageSource> petite = new WeakReference<ImageSource>(null);
    ImageSource Lire(string quoi, int largeur) {
      var i = new BitmapImage(); i.BeginInit(); i.UriSource = new Uri($"pack://application:,,,/themes/{Id}-{quoi}.{(Png ? "png" : "jpg")}"); i.CacheOption = BitmapCacheOption.OnLoad; if (largeur > 0) i.DecodePixelWidth = largeur; i.EndInit(); i.Freeze(); return i;
    }
    public ImageSource Touches() {
      if (this != Actuel) { if (!petite.TryGetTarget(out var p)) petite.SetTarget(p = Image ? Lire("touches", 800) : Toile.Dessiner(.6)); return p; }     // aperçu
      if (idTouches != Id) { touches = Image ? Lire("touches", Largeur(2100, 1400)) : Toile.Dessiner(0); idTouches = Id; }
      return touches;
    }
    public ImageSource Decor() => fond ?? (fond = Lire("fond", Largeur(1600, 1100)));
  }
}
