using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Limpide {
  /// <summary>Les fonds d'écran assortis aux thèmes. Celui de l'utilisateur est retenu avant le premier changement, et se remet d'un clic.</summary>
  static class Fonds {
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool SystemParametersInfo(uint a, uint n, StringBuilder s, uint f);
    /// <summary>Peints en grand, dans fonds/. Les autres sont composés à partir du décor du thème.</summary>
    static readonly HashSet<string> Peints = new HashSet<string> { "aurore", "abysses", "sakura", "dunes", "marbre", "nebuleuse", "papier", "trou", "pluie", "automne", "redless" };
    const int L = 2560, H = 1440;
    static string Dossier => Path.Combine(Config.Dossier, "fonds");
    public static string Actuel { get { var s = new StringBuilder(520); return SystemParametersInfo(0x73, 520, s, 0) ? s.ToString() : ""; } }
    public static bool EnPlace(Theme t) => string.Equals(Actuel, Path.Combine(Dossier, t.Id + ".jpg"), StringComparison.OrdinalIgnoreCase);

    static BitmapImage Lire(string u, int largeur) { var i = new BitmapImage(); i.BeginInit(); i.UriSource = new Uri("pack://application:,,,/" + u); i.CacheOption = BitmapCacheOption.OnLoad; if (largeur > 0) i.DecodePixelWidth = largeur; i.EndInit(); i.Freeze(); return i; }
    /// <summary>L'image, à la largeur voulue.</summary>
    public static BitmapSource Image(Theme t, int l) {
      if (Peints.Contains(t.Id)) return Lire("fonds/" + t.Id + ".jpg", l); int h = l * H / L; var v = new DrawingVisual();
      using (var d = v.RenderOpen()) {
        var r = new Rect(0, 0, l, h); var a = (Color)ColorConverter.ConvertFromString(t.Couleurs["Carte"]); var b = (Color)ColorConverter.ConvertFromString(t.Couleurs["Flanc"]); d.DrawRectangle(new LinearGradientBrush(a, b, 60), null, r);
        if (t.Image) d.DrawRectangle(new ImageBrush(Lire("themes/" + t.Id + "-fond." + (t.Png ? "png" : "jpg"), l)) { Stretch = Stretch.UniformToFill, AlignmentY = AlignmentY.Top }, null, r);
        else { d.DrawRectangle(new RadialGradientBrush(Color.FromArgb(0x38, 255, 255, 255), Colors.Transparent) { Center = new Point(.74, .36), GradientOrigin = new Point(.74, .36), RadiusX = .6, RadiusY = .8 }, null, r); Toile.Tendre(d, new Point(l * .74, h * .36), l / 1500.0); }
      }
      var i = new RenderTargetBitmap(l, h, 96, 96, PixelFormats.Pbgra32); i.Render(v); i.Freeze(); return i;
    }
    public static bool Poser(Theme t) {
      try {
        var f = Path.Combine(Dossier, t.Id + ".jpg"); if (!File.Exists(f)) { Directory.CreateDirectory(Dossier); if (Peints.Contains(t.Id)) { using (var s = Application.GetResourceStream(new Uri("pack://application:,,,/fonds/" + t.Id + ".jpg")).Stream) using (var o = File.Create(f)) s.CopyTo(o); } else { var e = new JpegBitmapEncoder { QualityLevel = 90 }; e.Frames.Add(BitmapFrame.Create(Image(t, L))); using (var o = File.Create(f)) e.Save(o); } }
        if (Config.I.FondAvant == null || !Actuel.StartsWith(Dossier, StringComparison.OrdinalIgnoreCase)) { Config.I.FondAvant = Retenir(); Config.I.Ecrire(); }
        return Gestuelle.Fond(f);
      } catch (Exception e) { Journal.Note("fond d'écran", e); return false; }
    }
    /// <summary>Le fond de l'utilisateur. Si son fichier n'existe plus, la copie de Windows est mise à l'abri dans ses images.</summary>
    static string Retenir() {
      var a = Actuel; if (a == "" || File.Exists(a) && !a.StartsWith(Dossier, StringComparison.OrdinalIgnoreCase)) return a;
      var w = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Themes\TranscodedWallpaper"); if (!File.Exists(w)) return ""; var c = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Mon fond d'écran.jpg"); if (!File.Exists(c)) File.Copy(w, c); return c;
    }
    public static bool Changes => Config.I.FondAvant != null;
    /// <summary>Remet le sien. S'il en a choisi un autre entre-temps, on n'y touche pas.</summary>
    public static void Rendre() {
      if (Config.I.FondAvant == null) return; try { if (Actuel.StartsWith(Dossier, StringComparison.OrdinalIgnoreCase)) Gestuelle.Fond(Config.I.FondAvant); } catch (Exception e) { Journal.Note("fond d'écran", e); return; }
      Config.I.FondAvant = null; Config.I.FondAssorti = false; Config.I.Ecrire();
    }

    /// <summary>Dans la page Thèmes.</summary>
    public static void Page(StackPanel s, Action refaire) {
      var l = new List<UIElement> { UI.Ligne(null, "Assorti au thème", "Le fond d'écran change avec le thème.", UI.Inter(Config.I.FondAssorti, v => { Config.I.FondAssorti = v; Config.I.Ecrire(); if (v) Poser(Theme.Actuel); refaire(); }, "Fond d'écran assorti au thème")) };
      if (Changes) l.Add(UI.Ligne(null, "Ton fond d'écran d'avant", "Limpide l'a retenu.", UI.Bouton("Le remettre", () => { Rendre(); refaire(); }, "Second"))); s.Children.Add(UI.Groupe(l));
      var g = new System.Windows.Controls.Primitives.UniformGrid { Columns = 4, Margin = new Thickness(-5, 9, -5, 0) };
      foreach (var t in Theme.Tous) {
        var i = new Image { Stretch = Stretch.UniformToFill }; var c = new Border { Height = 84, CornerRadius = new CornerRadius(8), ClipToBounds = true, BorderThickness = new Thickness(EnPlace(t) ? 2 : 1), Child = i }; c.SetResourceReference(Border.BorderBrushProperty, EnPlace(t) ? "Accent" : "Bord");
        // une à la fois, à côté de l'interface : la page s'ouvre sans attendre les images
        async void Peindre() { try { i.Source = await System.Threading.Tasks.Task.Run(() => { lock (Peints) return Image(t, 320); }); } catch (Exception e) { Journal.Note("vignette", e); } } Peindre();
        var b = UI.Bouton(c, () => { Config.I.FondAssorti = Config.I.FondAssorti && t == Theme.Actuel; Poser(t); refaire(); }); b.Padding = new Thickness(0); b.Margin = new Thickness(5); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.ToolTip = t.Nom; System.Windows.Automation.AutomationProperties.SetName(b, "Fond d'écran " + t.Nom); g.Children.Add(b);
      }
      s.Children.Add(g);
    }
  }
}
