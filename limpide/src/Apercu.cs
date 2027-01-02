using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Limpide {
  /// <summary>
  /// Espace sur un fichier de l'Explorateur : on le voit sans l'ouvrir. La fenêtre ne prend pas la main,
  /// donc les flèches continuent de parcourir le dossier et l'aperçu suit.
  /// </summary>
  static class Apercu {
    public static volatile bool Ouvert;
    static Window F; static string chemin; static int tour; static DispatcherTimer suite, garde; static IntPtr explorateur; static MediaElement film;

    // ---- La sélection de l'Explorateur ----
    [ComImport, Guid("6D5140C1-7436-11CE-8034-00AA006009FA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IServiceProvider { [PreserveSig] int QueryService(ref Guid service, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out object o); }
    [ComImport, Guid("000214E2-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellBrowser { [PreserveSig] int GetWindow(out IntPtr h); }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr apres, string classe, string titre);

    /// <summary>Le fichier choisi dans la fenêtre au premier plan, ou null. À appeler hors de l'interface : l'Explorateur peut tarder à répondre.</summary>
    static string Selection(IntPtr h) {
      var fenetres = Com.Creer("Shell.Application").Appel("Windows"); object trouve = null; var c = Natif.Classe(h);
      if (c == "Progman" || c == "WorkerW") {
        var a = new object[] { 0, 0, 8, 0, 1 }; var m = new ParameterModifier(5); m[3] = true;
        trouve = fenetres.GetType().InvokeMember("FindWindowSW", BindingFlags.InvokeMethod, null, fenetres, a, new[] { m }, null, null);
      } else {
        var onglet = FindWindowEx(h, IntPtr.Zero, "ShellTabWindowClass", null); int n = Convert.ToInt32(fenetres.Lire("Count"));       // Windows 11 : plusieurs onglets partagent la même fenêtre, le premier est celui qu'on voit
        for (int i = 0; i < n && trouve == null; i++) try {
          var w = fenetres.Appel("Item", i); if (w == null || Convert.ToInt64(w.Lire("HWND")) != h.ToInt64()) continue;
          if (onglet != IntPtr.Zero) { var s = new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837"); var iid = typeof(IShellBrowser).GUID; if (((IServiceProvider)w).QueryService(ref s, ref iid, out var o) == 0 && o is IShellBrowser b && b.GetWindow(out var sien) == 0 && sien != onglet) continue; }
          trouve = w;
        } catch { }
      }
      var choix = trouve?.Lire("Document")?.Appel("SelectedItems"); if (choix == null || Convert.ToInt32(choix.Lire("Count")) == 0) return null;
      var p = (string)choix.Appel("Item", 0).Lire("Path"); return File.Exists(p) || Directory.Exists(p) ? p : null;
    }
    static Task<string> Choisi(IntPtr h) {
      var t = new TaskCompletionSource<string>(); var f = new Thread(() => { try { t.SetResult(Selection(h)); } catch (Exception e) { Journal.Note("sélection", e); t.SetResult(null); } }) { IsBackground = true }; f.SetApartmentState(ApartmentState.STA); f.Start(); return t.Task;
    }

    public static async void Ouvrir() {
      if (Ouvert) return; var h = Natif.GetForegroundWindow(); int ce = ++tour; await Task.Delay(40);       // l'Explorateur vient de recevoir la même touche
      var p = await Choisi(h); if (p == null || ce != tour || Natif.GetForegroundWindow() != h) return;
      explorateur = h; Montrer(p);
    }
    /// <summary>Après une flèche ou une lettre : montre le nouveau fichier choisi.</summary>
    public static void Suivre() {
      if (Fichiers.Ouvertes.Any(f => UI.Poignee(f) == explorateur)) return; if (suite == null) { suite = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(90) }; suite.Tick += async (s, e) => { suite.Stop(); if (!Ouvert) return; int ce = tour; var p = await Choisi(explorateur); if (Ouvert && ce == tour && p != null && p != chemin) Montrer(p); }; }
      suite.Stop(); suite.Start();
    }
    public static void Fermer() { tour++; if (!Ouvert && F == null) return; Ouvert = false; garde?.Stop(); suite?.Stop(); Couper(); chemin = null; var f = F; F = null; f?.Close(); Memoire.Alleger(); }
    static void Couper() { if (film == null) return; try { film.Stop(); film.Close(); } catch { } film = null; }

    // ---- La fenêtre ----
    static readonly string[] Images = { ".jpg", ".jpeg", ".jfif", ".png", ".gif", ".bmp", ".tif", ".tiff", ".ico", ".webp", ".heic", ".heif", ".avif" }, Films = { ".mp4", ".m4v", ".mov", ".avi", ".wmv", ".mkv", ".webm", ".mpg", ".mpeg" }, Sons = { ".mp3", ".wav", ".wma", ".m4a", ".aac", ".flac" },
      Textes = { ".txt", ".md", ".log", ".csv", ".json", ".xml", ".html", ".htm", ".css", ".js", ".ts", ".cs", ".py", ".java", ".c", ".cpp", ".h", ".ini", ".cfg", ".conf", ".yml", ".yaml", ".toml", ".bat", ".cmd", ".ps1", ".sh", ".sql", ".php", ".svg", ".srt", ".reg", ".gitignore" };
    /// <summary>Depuis notre explorateur, qui sait déjà quel fichier est choisi.</summary>
    public static void Montrer(IntPtr fenetre, string p) { explorateur = fenetre; if (p != chemin) Montrer(p); }
    static async void Montrer(string p) {
      int ce = ++tour; chemin = p; Ouvert = true; Couper();
      var mo = Moniteurs.De(explorateur); var ec = mo.Taille; double ml = ec.Width * .72, mh = ec.Height * .74; var x = System.IO.Path.GetExtension(p).ToLowerInvariant(); FrameworkElement vue = null; string detail = null;
      try {
        bool dossier = Directory.Exists(p), absent = !dossier && ((int)File.GetAttributes(p) & 0x441000) != 0;       // OneDrive : l'ouvrir le téléchargerait
        if (!dossier && !absent) {
          double k = mo.K;
          if (Images.Contains(x)) { var t = await Task.Run(() => LireImage(p, (int)(ml * k), (int)(mh * k))); if (ce != tour) return; if (t != null) { double e = Math.Min(1, Math.Min(ml / t.Item2, mh / t.Item3)); var i = new Image { Source = t.Item1, Width = Math.Max(1, t.Item2 * e), Height = Math.Max(1, t.Item3 * e), Stretch = Stretch.Fill, Margin = new Thickness(0) }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); vue = i; detail = $"{t.Item2} × {t.Item3}"; } }
          else if (x == ".pdf") { var t = await Pdf(p, Math.Min(ml, 820), mh, ce); if (ce != tour) return; vue = t?.Item1; detail = t == null ? null : t.Item2 == 1 ? "1 page" : t.Item2 + " pages"; }
          else if (Films.Contains(x) || Sons.Contains(x)) vue = Lecteur(p, Sons.Contains(x), ml, mh, ce);
          else if (Textes.Contains(x)) { var t = await Task.Run(() => LireTexte(p)); if (ce != tour) return; vue = new TextBox { Text = t, IsReadOnly = true, Focusable = false, FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 13, BorderThickness = new Thickness(0), Background = Brushes.Transparent, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Width = Math.Min(ml, 820), MaxHeight = mh, MinHeight = 120, Padding = new Thickness(14) }; vue.SetResourceReference(Control.ForegroundProperty, "Texte"); }
        }
      } catch (Exception e) { Journal.Note("aperçu", e); vue = null; }
      if (ce != tour) return;
      if (vue == null) { vue = Fiche(p); }
      Poser(p, vue, detail, ce);
    }
    static void Poser(string p, FrameworkElement vue, string detail, int ce) {
      if (F == null) {
        F = UI.Calque(true); F.Title = "Aperçu";
        garde = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) }; garde.Tick += (s, e) => { if (Natif.GetForegroundWindow() != explorateur) Fermer(); }; garde.Start();
      }
      var g = new DockPanel(); var haut = new DockPanel { Height = 40, Margin = new Thickness(7, 0, 7, 0) };
      Button B(string t, Action a) { var b = UI.Bouton(t, a, "Second"); b.Height = 28; b.Padding = new Thickness(12, 0, 12, 0); b.Focusable = false; b.VerticalAlignment = VerticalAlignment.Center; return b; }
      var fermer = B("Fermer", Fermer); var ouvrir = B("Ouvrir", () => { Fermer(); Applis.Lancer(p); }); DockPanel.SetDock(ouvrir, Dock.Right); DockPanel.SetDock(fermer, Dock.Left); haut.Children.Add(fermer); haut.Children.Add(ouvrir);
      long taille = 0; try { if (File.Exists(p)) taille = new FileInfo(p).Length; } catch { }
      var nom = UI.Texte(System.IO.Path.GetFileName(p.TrimEnd('\\')) is string n && n != "" ? n : p, 13.5, "Texte", true); nom.TextTrimming = TextTrimming.CharacterEllipsis; nom.TextWrapping = TextWrapping.NoWrap;
      var de = UI.Texte(string.Join("  ·  ", new[] { detail, taille > 0 ? Nettoyage.Lisible(taille) : null }.Where(s => s != null)), 12, "Gris"); de.Margin = new Thickness(10, 0, 0, 0); de.TextWrapping = TextWrapping.NoWrap;
      var titre = new DockPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(12, 0, 12, 0) }; DockPanel.SetDock(de, Dock.Right); titre.Children.Add(de); titre.Children.Add(nom); haut.Children.Add(titre);
      DockPanel.SetDock(haut, Dock.Top); g.Children.Add(haut); vue.Margin = new Thickness(7, 0, 7, 7); g.Children.Add(vue);
      var fond = new Plaque { Ombre = 0, BorderThickness = new Thickness(1), Child = g, MinWidth = 460, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }.Arrondir(12); fond.SetResourceReference(Border.BackgroundProperty, "Menu"); fond.SetResourceReference(Border.BorderBrushProperty, "Bord");
      F.Content = fond; F.Show(); var mo = Moniteurs.De(explorateur); var ec = mo.Taille; fond.Measure(new Size(ec.Width * .8, ec.Height * .84)); var d = fond.DesiredSize;
      double l = Math.Ceiling(Math.Max(460, d.Width)), h = Math.Ceiling(d.Height); UI.Placer(F, mo, (ec.Width - l) / 2, Math.Max(34, (ec.Height - h) / 2 - 20), l, h);
    }

    /// <summary>Image réduite à la taille utile et remise droite, avec ses dimensions d'origine.</summary>
    internal static Tuple<BitmapSource, int, int> LireImage(string p, int ml, int mh) {
      try {
        int l, h, sens = 1;
        using (var s = Lire(p)) {
          var f = BitmapDecoder.Create(s, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None).Frames[0]; l = f.PixelWidth; h = f.PixelHeight;
          try { if (f.Metadata is BitmapMetadata m && m.GetQuery("System.Photo.Orientation") is ushort o) sens = o; } catch { }
        }
        bool couche = sens >= 5; int dl = couche ? mh : ml, dh = couche ? ml : mh; double e = Math.Min((double)dl / l, (double)dh / h);
        using (var s = Lire(p)) {
          var b = new BitmapImage(); b.BeginInit(); b.StreamSource = s; b.CacheOption = BitmapCacheOption.OnLoad; b.CreateOptions = BitmapCreateOptions.IgnoreColorProfile; if (e < 1) b.DecodePixelWidth = Math.Max(1, (int)(l * e)); b.EndInit(); b.Freeze();
          BitmapSource r = b; int a = sens == 3 || sens == 4 ? 180 : sens == 6 || sens == 5 ? 90 : sens == 8 || sens == 7 ? 270 : 0; if (a != 0) { r = new TransformedBitmap(b, new RotateTransform(a)); r.Freeze(); }
          return Tuple.Create(r, couche ? h : l, couche ? l : h);
        }
      } catch { return null; }       // format inconnu de ce Windows, ou fichier abîmé : la fiche prend le relais
    }
    static FileStream Lire(string p) => new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
    internal static string LireTexte(string p) {
      const int max = 200000; byte[] o; bool coupe; using (var s = Lire(p)) { o = new byte[Math.Min(max, s.Length)]; int n = 0, r; while (n < o.Length && (r = s.Read(o, n, o.Length - n)) > 0) n += r; coupe = s.Length > max; }
      string t;
      if (o.Length > 1 && (o[0] == 0xFF && o[1] == 0xFE || o[0] == 0xFE && o[1] == 0xFF)) t = (o[0] == 0xFF ? Encoding.Unicode : Encoding.BigEndianUnicode).GetString(o, 2, o.Length - 2);
      else { var u = new UTF8Encoding(false, false).GetString(o).TrimStart('\uFEFF'); t = u.TrimEnd('\uFFFD').Contains('\uFFFD') ? Encoding.Default.GetString(o) : u; }       // vieux fichiers Windows
      t = t.Replace("\0", ""); return (t == "" ? "(fichier vide)" : t) + (coupe ? "\n\n… la suite en ouvrant le fichier." : "");
    }

    /// <summary>Les pages sont dessinées par Windows, seulement quand elles arrivent à l'écran.</summary>
    static async Task<Tuple<FrameworkElement, int>> Pdf(string p, double l, double h, int ce) {
      Windows.Data.Pdf.PdfDocument d;
      try { d = await Windows.Data.Pdf.PdfDocument.LoadFromFileAsync(await Windows.Storage.StorageFile.GetFileFromPathAsync(p)); } catch (Exception e) { Journal.Note("pdf", e); return null; }       // protégé par un mot de passe, abîmé
      Natif.EcranPrincipal(out var k); var pile = new StackPanel(); var pages = new List<Image>(); double larg = l - 24;
      for (uint i = 0; i < Math.Min(d.PageCount, 500); i++) using (var g = d.GetPage(i)) {
        var im = new Image { Width = larg, Height = larg * g.Size.Height / g.Size.Width, Stretch = Stretch.Fill }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); pages.Add(im); pile.Children.Add(new Border { Background = Brushes.White, Child = im, Margin = new Thickness(0, 0, 0, 8), Width = larg, HorizontalAlignment = HorizontalAlignment.Left });
      }
      var faites = new HashSet<int>(); var sv = new ScrollViewer { Content = pile, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Width = l, Height = Math.Min(h, pages.Sum(x => x.Height + 8)), Focusable = false };
      async Task Dessiner(int i) {
        if (!faites.Add(i)) return;
        try { using (var g = d.GetPage((uint)i)) using (var s = new Windows.Storage.Streams.InMemoryRandomAccessStream()) {
            await g.RenderToStreamAsync(s, new Windows.Data.Pdf.PdfPageRenderOptions { DestinationWidth = (uint)(larg * k) }); if (ce != tour || !faites.Contains(i)) return;
            var b = new BitmapImage(); b.BeginInit(); b.StreamSource = s.AsStreamForRead(); b.CacheOption = BitmapCacheOption.OnLoad; b.EndInit(); b.Freeze(); pages[i].Source = b; } } catch (Exception e) { Journal.Note("page", e); }
      }
      sv.ScrollChanged += (o, e) => { double y = 0; for (int i = 0; i < pages.Count; i++) { double f = y + pages[i].Height; if (f > e.VerticalOffset - 300 && y < e.VerticalOffset + sv.Height + 300) _ = Dessiner(i); else if (faites.Remove(i)) pages[i].Source = null; y = f + 8; } };
      await Dessiner(0); return Tuple.Create((FrameworkElement)sv, (int)d.PageCount);
    }

    static FrameworkElement Lecteur(string p, bool son, double ml, double mh, int ce) {
      var m = new MediaElement { LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Manual, Source = new Uri(p), Volume = .6, ScrubbingEnabled = true, Stretch = Stretch.Uniform }; film = m; bool joue = true, pose = false;
      var g = new Grid { Width = son ? 460 : Math.Min(ml, 960), Height = son ? 200 : Math.Min(mh, 540) + 46 }; g.RowDefinitions.Add(new RowDefinition()); g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(46) });
      if (son) { var i = new Image { Width = 110, Height = 110 }; Applis.Icone(p, s => i.Source = s); g.Children.Add(i); } else g.Children.Add(new Border { Background = Brushes.Black });
      g.Children.Add(m); var bas = new DockPanel { Margin = new Thickness(4, 6, 4, 0) }; Grid.SetRow(bas, 1); g.Children.Add(bas);
      var b = UI.Bouton(UI.Icone("pause", 18), () => { joue = !joue; if (joue) m.Play(); else m.Pause(); }, "Touche"); b.Width = 46; b.Focusable = false; System.Windows.Automation.AutomationProperties.SetName(b, "Lecture ou pause"); DockPanel.SetDock(b, Dock.Left); bas.Children.Add(b);
      var c = UI.Curseur(0, 1, 0, v => { if (!pose && m.NaturalDuration.HasTimeSpan) m.Position = TimeSpan.FromSeconds(v); }, "Position"); c.Margin = new Thickness(12, 0, 8, 0); c.VerticalAlignment = VerticalAlignment.Center; c.Focusable = false; bas.Children.Add(c);
      var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) }; t.Tick += (s, e) => { if (film != m) { t.Stop(); return; } if (Mouse.LeftButton == MouseButtonState.Released) { pose = true; c.Value = m.Position.TotalSeconds; pose = false; } }; t.Start();
      m.MediaOpened += (s, e) => { if (m.NaturalDuration.HasTimeSpan) { pose = true; c.Maximum = Math.Max(.1, m.NaturalDuration.TimeSpan.TotalSeconds); pose = false; } };
      m.MediaEnded += (s, e) => { joue = false; m.Pause(); }; m.MediaFailed += (s, e) => { if (ce == tour && Ouvert) { Couper(); Poser(p, Fiche(p), "Windows ne sait pas lire ce format", ce); } };
      m.Play(); return g;
    }

    /// <summary>Pour tout le reste : grande icône, type, date, contenu d'un dossier.</summary>
    static FrameworkElement Fiche(string p) {
      var s = new StackPanel { Width = 446, Margin = new Thickness(0) }; var i = new Image { Width = 128, Height = 128, Margin = new Thickness(0, 18, 0, 14) }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); Applis.Icone(p, x => i.Source = x); s.Children.Add(i);
      void L(string t, string c = "Gris") { var x = UI.Texte(t, 13, c); x.TextAlignment = TextAlignment.Center; x.Margin = new Thickness(0, 0, 0, 5); s.Children.Add(x); }
      try {
        if (Directory.Exists(p)) { int d = 0, f = 0; foreach (var e in Directory.EnumerateFileSystemEntries(p).Take(5000)) if (Directory.Exists(e)) d++; else f++; L((d + f >= 5000 ? "Plus de 5000 éléments" : d + f == 0 ? "Dossier vide" : $"{f} fichier{(f > 1 ? "s" : "")}, {d} dossier{(d > 1 ? "s" : "")}"), "Texte"); }
        else if (((int)File.GetAttributes(p) & 0x441000) != 0) L("Encore en ligne : ouvre-le pour le télécharger.", "Texte");
        L("Modifié le " + File.GetLastWriteTime(p).ToString("d MMMM yyyy 'à' HH:mm", new System.Globalization.CultureInfo("fr-FR")));
      } catch (UnauthorizedAccessException) { L("Accès refusé par Windows."); }
      return s;
    }
  }
}
