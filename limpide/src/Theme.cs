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
      new Theme { Id = "confetti", Nom = "Confetti", Detail = "Plein de couleurs, et la fête", Lisible = .5, Vif = 1, Eclat = "#FFD45E",
        Normale = new[] { "#7A4BE0", "#1E1250", "#3A2590", "#5538B8", "#60FFFFFF", "#FFFFFF" }, Choisie = new[] { "#FFB45A", "#C4406A", "#FFD27A", "#FFB25E", "#FFF4D8", "#3A1030" },
        Couleurs = Palette("#FFFFFF", "#C9BFEA", "#FFC25C", "#3A1030", "#1D1442", "#170F38", "#2A1E5C", "#53438F", "#120B2C", "#FA1D1442", "#B8170F38", "#F2190F3C", "#FFD45E") },
      new Theme { Id = "trou", Nom = "Trou noir", Detail = "Lumière courbée et disque en feu", Lisible = .42, Vif = 1,
        Normale = new[] { "#3A281C", "#120A06", "#2A1C14", "#3D2A1E", "#40FFC98A", "#FFF3E4" }, Choisie = new[] { "#F0A552", "#8A3F12", "#FFD08A", "#FFEBC8", "#FFF6E6", "#241205" },
        Couleurs = Palette("#FFF3E4", "#BFA48E", "#FFC47A", "#241205", "#150D09", "#0D0805", "#21160F", "#4A382C", "#0A0604", "#FA1A110C", "#DE0D0805", "#F2100A06", "#FFF6E6") },
      new Theme { Id = "cafe", Nom = "Café renversé", Detail = "Touches ivoire et café qui coule", Clair = true, Png = true, Eclat = "#FF9A2E", Lisible = .45, Vif = 1, Fond = .75,
        Normale = new[] { "#DAD5C9", "#A39C8C", "#FBF9F4", "#EDE9DF", "#FFFFFF", "#2A1A10" }, Choisie = new[] { "#8A4A1A", "#2C1206", "#7A3C12", "#52240A", "#66FFD9A8", "#FFF4E6" },
        Couleurs = Palette("#2A1A10", "#75665A", "#6B3410", "#FFF4E6", "#F1EEE6", "#DFDACE", "#FBF9F5", "#C9C1B2", "#D8D2C5", "#FCF8F5EE", "#F0EFEBE2", "#F7ECE8DE", "#FFF4E6", true) },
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
      new Theme { Id = "aurore", Nom = "Aurore", Detail = "Lumières du nord sur les montagnes", Lisible = .42, Vif = 1, Eclat = "#6BFFC0",
        Normale = new[] { "#1F5A58", "#06141C", "#123038", "#1A4048", "#509CFFD8", "#EAFFF8" }, Choisie = new[] { "#3FD9A0", "#146A55", "#7CFFC4", "#5CEBB0", "#FFFFFF", "#04241C" },
        Couleurs = Palette("#EAFFF8", "#93B8B5", "#6BFFC0", "#04241C", "#08151D", "#040C12", "#0F232C", "#27454C", "#03080C", "#FA08151D", "#C8040C12", "#F2061118", "#D8FFF0") },
      new Theme { Id = "abysses", Nom = "Abysses", Detail = "Méduses et lumière sous la mer", Lisible = .45, Vif = 1, Eclat = "#5CE6F5",
        Normale = new[] { "#1C5A74", "#03101C", "#0C2C40", "#134058", "#5080E8FF", "#EAFAFF" }, Choisie = new[] { "#4CC8E0", "#135A74", "#8AEBFA", "#62DCF0", "#FFFFFF", "#04202C" },
        Couleurs = Palette("#EAFAFF", "#8FB4C6", "#62DCF0", "#04202C", "#05141F", "#030C14", "#0B2231", "#21475B", "#02070C", "#FA05141F", "#C8030C14", "#F2041019", "#FFC9F0") },
      new Theme { Id = "sakura", Nom = "Cerisier", Detail = "Fleurs roses dans la lumière du soir", Clair = true, Lisible = .5, Vif = 1, Fond = .9, Eclat = "#FF5C94",
        Normale = new[] { "#F0BFCB", "#C98A9C", "#FFF1F3", "#FBDDE3", "#FFFFFF", "#4A1F2E" }, Choisie = new[] { "#D9577F", "#8E2A4C", "#E0668C", "#CC4873", "#90FFE0EA", "#FFFFFF" },
        Couleurs = Palette("#43202C", "#85606C", "#BC3A66", "#FFFFFF", "#FCEBEE", "#F3D3DA", "#FFF8F9", "#E3B9C3", "#F0D0D7", "#FCFFF5F6", "#E8F9E2E6", "#F6F8DFE4", "#FFF4F6", true) },
      new Theme { Id = "dunes", Nom = "Dunes", Detail = "Soleil couchant sur le désert", Lisible = .42, Vif = 1, Eclat = "#FFB45E",
        Normale = new[] { "#8E3F4E", "#240F2C", "#4A2040", "#64304E", "#60FFC890", "#FFF3E6" }, Choisie = new[] { "#F2934A", "#98422E", "#FFC676", "#FFAE5C", "#FFF0D0", "#33120A" },
        Couleurs = Palette("#FFF3E6", "#D3ABAA", "#FFB45E", "#33120A", "#211029", "#160A1D", "#311A39", "#5E3B5C", "#100615", "#FA211029", "#CC160A1D", "#F51A0C22", "#FFD9A0") },
      new Theme { Id = "marbre", Nom = "Marbre noir", Detail = "Pierre sombre et veines d'or", Lisible = .5, Vif = 1, Eclat = "#FFC65A",
        Normale = new[] { "#4A4D56", "#0B0C0F", "#202329", "#2F333B", "#60FFE0A0", "#F8F4EA" }, Choisie = new[] { "#D9A84E", "#7A5318", "#F3D08A", "#E8BE6A", "#FFF6DC", "#241804" },
        Couleurs = Palette("#F8F4EA", "#ADABA6", "#E8BE6A", "#241804", "#131519", "#0B0C0F", "#1C1F25", "#41454E", "#07080A", "#FA131519", "#D00B0C0F", "#F50F1014", "#F3D08A") },
      new Theme { Id = "nebuleuse", Nom = "Nébuleuse", Detail = "Gaz violets et milliers d'étoiles", Lisible = .42, Vif = 1, Eclat = "#C58BFF",
        Normale = new[] { "#4C3A86", "#0C0A1A", "#221A40", "#33285C", "#58D0B0FF", "#F4EFFF" }, Choisie = new[] { "#A868F0", "#552A92", "#D0A4FF", "#BC86FA", "#FFFFFF", "#1E0A38" },
        Couleurs = Palette("#F4EFFF", "#AFA4CC", "#C58BFF", "#1E0A38", "#0E0B1B", "#080612", "#191430", "#3C3363", "#05040C", "#FA0E0B1B", "#C8080612", "#F50A0816", "#F0DCFF") },
      new Theme { Id = "papier", Nom = "Papier découpé", Detail = "Feuilles superposées, du corail à la nuit", Lisible = .34, Vif = 1, Eclat = "#FFB27A",
        Normale = new[] { "#8A3F7E", "#241A4C", "#44296A", "#5C3478", "#60FFD0A8", "#FFF4EC" }, Choisie = new[] { "#FF9A6B", "#B84A5C", "#FFC08E", "#FFA878", "#FFF0DC", "#34102A" },
        Couleurs = Palette("#FFF4EC", "#C6AFCB", "#FFA878", "#34102A", "#241A45", "#1A1236", "#33265A", "#5B4685", "#130D28", "#FA241A45", "#D01A1236", "#F51E153C", "#FFD9B8") },
    };

    public static Theme Actuel { get; private set; } = Tous[0];
    public static Theme ParId(string id) => Tous.FirstOrDefault(t => t.Id == id) ?? Tous[0];
    static readonly double[] Coins = { 5, 6, 7, 8, 9, 10, 12, 13 };

    /// <summary>Change de thème sans rien rouvrir : les couleurs suivent les ressources, les touches et les fonds se redessinent.</summary>
    public static void Appliquer(string id) {
      var t = ParId(id); Actuel = t; fond = null; foreach (var x in Tous) x.Oublier(); var r = Application.Current.Resources;
      foreach (var c in t.Couleurs) r[c.Key] = Uni(c.Value);
      var g = (Color)ColorConverter.ConvertFromString(t.Couleurs["Goutte"]); byte l = (byte)((g.R * .3 + g.G * .59 + g.B * .11) * .66); var gris = new SolidColorBrush(Color.FromRgb(l, l, (byte)Math.Min(255, l * 1.04))); gris.Freeze(); r["GoutteGrise"] = gris;
      foreach (var c in Coins) r["Coin" + c] = new CornerRadius((c < 10 ? c * 1.15 : c * 1.4) * t.Arrondi);
      Repeindre(); Memoire.Alleger();
    }
    /// <summary>Les couleurs choisies pour les touches viennent de changer.</summary>
    public static void Repeindre() {
      foreach (var x in Tous) x.Oublier(); var t = Actuel; var encre = t.Peinte == null ? null : t.Peinte[5];
      if (encre == null || encre == t.Normale[5]) SurTouche.Clear(); else { var c = Teinte.C(encre); SurTouche["Texte"] = Uni(encre); SurTouche["Gris"] = Uni(Teinte.S(Color.FromArgb(0xDC, c.R, c.G, c.B))); }
      foreach (Window w in Application.Current.Windows) Redessiner(w);
      if (Programme.Seul == null) Taches.Regler();
    }
    /// <summary>L'encre des touches quand leur couleur a été changée. Posée sur chaque touche, à la place de celle du thème.</summary>
    public static readonly ResourceDictionary SurTouche = new ResourceDictionary();
    /// <summary>Ce que l'utilisateur a choisi pour les touches de ce thème ; null = comme dessiné.</summary>
    internal Clavier Reglee => Config.I.Claviers.TryGetValue(Id, out var c) ? c : null;
    /// <summary>Les couleurs de ses touches, avec le choix de l'utilisateur.</summary>
    public string[] Encres => Peinte ?? Normale;
    string[] peinte; bool lue; string[] Peinte { get { if (!lue) { lue = true; peinte = Teinte.Peindre(Normale, Reglee); } return peinte; } }
    void Oublier() { lue = false; peinte = null; normale = choisie = null; lumiere = null; petite.SetTarget(null); if (this == Actuel || idTouches == Id) idTouches = null; }
    /// <summary>Le choix du thème, pour les applis ouvertes sans Limpide.</summary>
    public static void Menu(System.Windows.Controls.Button sous, Action apres = null) { var m = new System.Windows.Controls.ContextMenu(); foreach (var t in Tous) { var e = UI.Entree(t.Nom, () => { Config.I.Theme = t.Id; Config.I.Ecrire(); Appliquer(t.Id); apres?.Invoke(); }); e.IsChecked = t == Actuel; m.Items.Add(e); } m.PlacementTarget = sous; m.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom; m.IsOpen = true; }
    public static UIElement Ligne() { System.Windows.Controls.Button b = null; b = UI.Bouton(Actuel.Nom, () => Menu(b, () => b.Content = Actuel.Nom), "Second"); System.Windows.Automation.AutomationProperties.SetName(b, "Thème"); return UI.Ligne(null, "Thème", "Les couleurs et le décor des touches.", b); }
    public static System.Windows.Controls.Button Petit() { System.Windows.Controls.Button b = null; b = UI.Bouton(UI.Icone("palette", 17, "Herite"), () => Menu(b), "Touche"); b.Width = b.Height = 32; b.Padding = new Thickness(0); b.ToolTip = "Changer de thème"; b.Focusable = false; System.Windows.Automation.AutomationProperties.SetName(b, "Changer de thème"); System.Windows.Shell.WindowChrome.SetIsHitTestVisibleInChrome(b, true); return b; }
    static void Redessiner(DependencyObject o) {
      if (o is Touche || o is Toile || o is Plaque) ((UIElement)o).InvalidateVisual();
      for (int i = 0, n = VisualTreeHelper.GetChildrenCount(o); i < n; i++) Redessiner(VisualTreeHelper.GetChild(o, i));
    }

    public static SolidColorBrush Uni(string c) { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(c)); b.Freeze(); return b; }
    static Brush Degrade(string haut, string bas) { var b = new LinearGradientBrush((Color)ColorConverter.ConvertFromString(haut), (Color)ColorConverter.ConvertFromString(bas), 90); b.Freeze(); return b; }
    Aspect normale, choisie;
    internal Aspect Apparence(bool claire) => claire ? choisie ?? (choisie = new Aspect(Choisie)) : normale ?? (normale = new Aspect(Peinte ?? Normale));
    Eclairage lumiere;
    internal Eclairage Lumiere => lumiere ?? (lumiere = new Eclairage(Teinte.Lumiere(this), Reglee));
    /// <summary>Le rétroéclairage d'une touche : halo autour, flancs allumés, lueur qui monte sur le dessus.</summary>
    internal class Eclairage {
      public readonly Brush Halo, Flancs, Dessus; public readonly Pen Trait;
      /// <summary>Lueur permanente, sans la souris ; 0 = éteinte.</summary>
      public readonly double Veille;
      public Eclairage(Color c, Clavier r) {
        double f = r?.Force ?? 1; Veille = r != null && r.Toujours ? .5 : 0; Color A(int a) => Color.FromArgb((byte)Math.Min(255, a * f), c.R, c.G, c.B);
        Halo = new SolidColorBrush(A(0x12)); Flancs = new LinearGradientBrush(A(0x18), A(0x78), 90); Dessus = new LinearGradientBrush(A(0x08), A(0x3C), 90); Trait = new Pen(new LinearGradientBrush(A(0x50), A(0xC0), 90), 1);
        foreach (var x in new Freezable[] { Halo, Flancs, Dessus, Trait }) x.Freeze();
      }
    }
    internal class Aspect {
      public readonly Brush Flanc, Dessus, Texte; public readonly Pen Bord; public readonly bool EncreSombre;
      public Aspect(string[] c) { Flanc = Degrade(c[0], c[1]); Dessus = Degrade(c[3], c[2]); Texte = Uni(c[5]); var e = Teinte.C(c[5]); EncreSombre = e.R + e.G + e.B < 384; Bord = new Pen(Uni("#70000000"), 1); Bord.Freeze(); }
    }

    // ---- Images : seul le thème utilisé reste en mémoire, à la taille utile pour l'écran ----
    static int Largeur(int pleine, double utile) { if (!Config.I.Leger) return 0; Natif.EcranPrincipal(out var k); return (int)Math.Min(pleine, utile * Math.Max(1, k)); }
    static ImageSource touches, fond; static string idTouches; readonly WeakReference<ImageSource> petite = new WeakReference<ImageSource>(null);
    ImageSource Lire(string quoi, int largeur) {
      var i = new BitmapImage(); i.BeginInit(); i.UriSource = new Uri($"pack://application:,,,/themes/{Id}-{quoi}.{(Png ? "png" : "jpg")}"); i.CacheOption = BitmapCacheOption.OnLoad; if (largeur > 0) i.DecodePixelWidth = largeur; i.EndInit(); i.Freeze(); return i;
    }
    public ImageSource Touches() {
      if (this != Actuel) { if (!petite.TryGetTarget(out var p)) petite.SetTarget(p = Image ? Teinte.Image(Lire("touches", 800), this) : Toile.Dessiner(.6)); return p; }     // aperçu
      if (idTouches != Id) { touches = Image ? Teinte.Image(Lire("touches", Largeur(2100, 1400)), this) : Toile.Dessiner(0); idTouches = Id; }
      return touches;
    }
    public ImageSource Decor() => fond ?? (fond = Lire("fond", Largeur(1600, 1100)));
  }
}
