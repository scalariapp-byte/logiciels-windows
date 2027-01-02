using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;
using Path = System.IO.Path;

namespace Limpide {
  /// <summary>Photographier l'écran, avec les pixels exacts.</summary>
  static class Ecran {
    [DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr d, int x, int y, int l, int h, IntPtr s, int sx, int sy, int op); [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr d); [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr d); [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr d, IntPtr o); [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
    [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr d, ref Entete b, int u, out IntPtr bits, IntPtr s, int o); [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h); [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr d); [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
    [DllImport("user32.dll")] static extern bool GetCursorInfo(ref Curseur c); [DllImport("user32.dll")] static extern bool DrawIconEx(IntPtr d, int x, int y, IntPtr i, int l, int h, int s, IntPtr b, int f); [DllImport("user32.dll")] static extern bool GetIconInfo(IntPtr i, out Info o);
    [StructLayout(LayoutKind.Sequential)] struct Entete { public int Taille, L, H; public short Plans, Bits; public int Comp, Poids, X, Y, U, I, Reste; } [StructLayout(LayoutKind.Sequential)] struct Curseur { public int Taille, Etat; public IntPtr H; public int X, Y; } [StructLayout(LayoutKind.Sequential)] struct Info { public bool Icone; public int X, Y; public IntPtr Masque, Couleur; }
    public static Int32Rect Tout => new Int32Rect(GetSystemMetrics(76), GetSystemMetrics(77), GetSystemMetrics(78), GetSystemMetrics(79));
    /// <summary>Garde sa mémoire d'une image à l'autre, pour la vidéo.</summary>
    public sealed class Prise : IDisposable {
      readonly IntPtr ecran = GetDC(IntPtr.Zero), dc, bmp, avant; public readonly IntPtr Bits; public readonly Int32Rect Z; public int Poids => Z.Width * Z.Height * 4;
      public Prise(Int32Rect z) { Z = z; dc = CreateCompatibleDC(ecran); var e = new Entete { Taille = 40, L = z.Width, H = -z.Height, Plans = 1, Bits = 32 }; bmp = CreateDIBSection(ecran, ref e, 0, out Bits, IntPtr.Zero, 0); if (bmp == IntPtr.Zero) throw new OutOfMemoryException("capture"); avant = SelectObject(dc, bmp); }
      public void Prendre(bool curseur) { BitBlt(dc, 0, 0, Z.Width, Z.Height, ecran, Z.X, Z.Y, 0x40CC0020); if (!curseur) return; var c = new Curseur { Taille = Marshal.SizeOf(typeof(Curseur)) }; if (GetCursorInfo(ref c) && c.Etat == 1 && GetIconInfo(c.H, out var i)) { DeleteObject(i.Masque); if (i.Couleur != IntPtr.Zero) DeleteObject(i.Couleur); DrawIconEx(dc, c.X - i.X - Z.X, c.Y - i.Y - Z.Y, c.H, 0, 0, 0, IntPtr.Zero, 3); } }
      public bool Fenetre(IntPtr h) => PrintWindow(h, dc, 3);       // l'intérieur seulement, même dessiné par la carte graphique ou caché derrière une autre
      public void Dispose() { SelectObject(dc, avant); DeleteObject(bmp); DeleteDC(dc); ReleaseDC(IntPtr.Zero, ecran); }
    }
    static BitmapSource Image(Prise p) { var b = BitmapSource.Create(p.Z.Width, p.Z.Height, 96, 96, PixelFormats.Bgr32, null, p.Bits, p.Poids, p.Z.Width * 4); b.Freeze(); return b; }
    public static BitmapSource Photo(Int32Rect z) { using (var p = new Prise(z)) { p.Prendre(false); return Image(p); } }
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr d, uint f); [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out Natif.RECT r); [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref Natif.POINT p);
    /// <summary>L'intérieur d'une fenêtre, en pixels de l'écran.</summary>
    public static Int32Rect Interieur(IntPtr h) { GetClientRect(h, out var r); var p = new Natif.POINT(); ClientToScreen(h, ref p); return new Int32Rect(p.X, p.Y, Math.Max(1, r.Right), Math.Max(1, r.Bottom)); }
    /// <summary>La photo d'une fenêtre, ou rien si Windows n'en a donné que du noir.</summary>
    public static BitmapSource DeFenetre(IntPtr h) { using (var p = new Prise(Interieur(h))) { if (!p.Fenetre(h)) return null; for (int i = 0; i < p.Poids; i += 4 * 97) if ((Marshal.ReadInt32(p.Bits, i) & 0xFFFFFF) != 0) return Image(p); return null; } }
  }

  /// <summary>Choisir quoi prendre : on voit l'écran figé, on tire un cadre ou on clique une fenêtre.</summary>
  sealed class Viseur {
    static Viseur un; public static bool Ouvert => un != null; readonly Window F; readonly Int32Rect tout = Ecran.Tout; readonly BitmapSource image; readonly Canvas c = new Canvas(); readonly System.Windows.Shapes.Path voile = new System.Windows.Shapes.Path { Fill = new SolidColorBrush(Color.FromArgb(0x78, 0, 0, 0)) }; readonly Rectangle bord = new Rectangle { Stroke = Brushes.White, StrokeThickness = 2, IsHitTestVisible = false }; readonly List<Natif.RECT> fenetres = new List<Natif.RECT>(); Point? debut; bool tire; Int32Rect zone; readonly Action<BitmapSource, Int32Rect, string> fini; string mode;
    public static void Ouvrir(string mode, Action<BitmapSource, Int32Rect, string> fini) { if (un != null) { un.Fermer(); return; } un = new Viseur(mode, fini); }
    double K => c.ActualWidth / tout.Width;       // de pixels à l'unité de la fenêtre, quel que soit le zoom de Windows
    Viseur(string m, Action<BitmapSource, Int32Rect, string> f) {
      mode = m; fini = f; image = Ecran.Photo(tout); foreach (var x in Dessus()) fenetres.Add(x); F = new Window { Title = "Capture", WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, Topmost = true, ShowInTaskbar = false, Background = Brushes.Black, Cursor = Cursors.Cross, FontFamily = UI.Police, Left = tout.X, Top = tout.Y, Width = 400, Height = 300, WindowStartupLocation = WindowStartupLocation.Manual };
      var g = new Grid(); var i = new Image { Source = image, Stretch = Stretch.Fill }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.NearestNeighbor); g.Children.Add(i); c.Children.Add(voile); c.Children.Add(bord); g.Children.Add(c); var b = new StackPanel { Orientation = Orientation.Horizontal }; var choix = new List<Button>(); void Aide() => aide.Text = mode == "texte" ? "Entoure le texte à copier" : mode == "video" ? "Entoure ce que tu veux filmer, ou clique une fenêtre" : "Tire un cadre, ou clique une fenêtre";
      foreach (var (id, n) in new[] { ("image", "Photo"), ("texte", "Texte"), ("video", "Vidéo") }) { Button x = null; x = UI.Bouton(n, () => { mode = id; foreach (var y in choix) y.SetResourceReference(FrameworkElement.StyleProperty, y == x ? "Principal" : "Second"); Aide(); }, id == mode ? "Principal" : "Second"); x.Margin = new Thickness(0, 0, 6, 0); x.Focusable = false; choix.Add(x); b.Children.Add(x); } var te = UI.Bouton("Tout l'écran", () => Finir(tout), "Second"); te.Focusable = false; b.Children.Add(te); aide.Margin = new Thickness(14, 0, 4, 0); b.Children.Add(aide); Aide();
      var carte = UI.Carte(b, 10); carte.Cursor = Cursors.Arrow; carte.HorizontalAlignment = HorizontalAlignment.Left; carte.VerticalAlignment = VerticalAlignment.Top; var pr = Natif.EcranPrincipal(out _); g.Children.Add(carte); g.SizeChanged += (s, e) => { carte.Measure(new Size(2000, 200)); carte.Margin = new Thickness(Math.Max(0, (pr.Left - tout.X + (pr.Right - pr.Left) / 2) * K - carte.DesiredSize.Width / 2), (pr.Top - tout.Y) * K + 44, 0, 0); Viser(zone); }; F.Content = g;
      F.SourceInitialized += (s, e) => Natif.SetWindowPos(UI.Poignee(F), new IntPtr(-1), tout.X, tout.Y, tout.Width, tout.Height, 0x40); F.KeyDown += (s, e) => { if (e.Key == Key.Escape) Fermer(); else if (e.Key == Key.Enter) Finir(zone.Width > 4 ? zone : tout); }; F.MouseRightButtonUp += (s, e) => Fermer(); c.Background = Brushes.Transparent;
      c.MouseLeftButtonDown += (s, e) => { debut = e.GetPosition(c); tire = false; c.CaptureMouse(); }; c.MouseMove += (s, e) => { var p = e.GetPosition(c); if (debut is Point d) { if (!tire && (p - d).Length < 5) return; tire = true; var r = new Rect(d, p); Viser(new Int32Rect((int)(r.X / K), (int)(r.Y / K), (int)Math.Ceiling(r.Width / K), (int)Math.Ceiling(r.Height / K))); } else Viser(Sous(p)); }; c.MouseLeftButtonUp += (s, e) => { if (debut == null) return; debut = null; c.ReleaseMouseCapture(); if (!tire) Viser(Sous(e.GetPosition(c))); Finir(zone.Width > 4 && zone.Height > 4 ? zone : tout, false); };
      F.Closed += (s, e) => { un = null; Application.Current.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(Programme.FichiersFermes)); }; F.Show(); F.Activate(); Natif.SetForegroundWindow(UI.Poignee(F)); F.Focus();
    }
    readonly TextBlock aide = UI.Texte("", 13);
    void Fermer() { F.Close(); }
    static IEnumerable<Natif.RECT> Dessus() { var l = new List<Natif.RECT>(); foreach (var f in Fenetres.Empilees()) if (Natif.DwmGetWindowAttribute(f, 9, out Natif.RECT r, 16) == 0 || Natif.GetWindowRect(f, out r)) l.Add(r); return l; }
    Int32Rect Sous(Point p) { int x = (int)(p.X / K) + tout.X, y = (int)(p.Y / K) + tout.Y; foreach (var r in fenetres) if (x >= r.Left && x < r.Right && y >= r.Top && y < r.Bottom) { int a = Math.Max(r.Left, tout.X), b = Math.Max(r.Top, tout.Y); return new Int32Rect(a - tout.X, b - tout.Y, Math.Min(r.Right, tout.X + tout.Width) - a, Math.Min(r.Bottom, tout.Y + tout.Height) - b); } return new Int32Rect(0, 0, tout.Width, tout.Height); }
    void Viser(Int32Rect z) { zone = z; var g = new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(new Rect(0, 0, c.ActualWidth, c.ActualHeight)), new RectangleGeometry(new Rect(z.X * K, z.Y * K, z.Width * K, z.Height * K))); voile.Data = g; Canvas.SetLeft(bord, z.X * K - 2); Canvas.SetTop(bord, z.Y * K - 2); bord.Width = z.Width * K + 4; bord.Height = z.Height * K + 4; }
    void Finir(Int32Rect z, bool ecran = true) {
      if (ecran && z.Equals(tout)) z = new Int32Rect(0, 0, tout.Width, tout.Height); z.X = Math.Max(0, z.X); z.Y = Math.Max(0, z.Y); z.Width = Math.Min(z.Width, tout.Width - z.X); z.Height = Math.Min(z.Height, tout.Height - z.Y); if (z.Width < 2 || z.Height < 2) return; var m = mode; BitmapSource i = null; if (m != "video") { i = new WriteableBitmap(new CroppedBitmap(image, z)); i.Freeze(); } Fermer(); fini(i, new Int32Rect(z.X + tout.X, z.Y + tout.Y, z.Width, z.Height), m);
    }
  }

  /// <summary>L'appli : lancer une capture, retrouver et annoter les précédentes.</summary>
  sealed class Captures : Atelier {
    public static string Dossier => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Captures");
    static string Neuf(string ext) { Directory.CreateDirectory(Dossier); return Relais.Cible(Dossier, "Capture " + DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss") + ext); }
    public static void Ecrire(BitmapSource b, string p) { BitmapEncoder e = p.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) || p.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) ? new JpegBitmapEncoder { QualityLevel = 92 } : (BitmapEncoder)new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); using (var f = File.Create(p)) e.Save(f); }
    static Film film; static Window pastille;

    /// <summary>Depuis le raccourci ou la barre. Une vidéo en cours s'arrête au lieu d'en lancer une autre.</summary>
    public static void Viser(string mode = "image") {
      if (film != null) { _ = Arreter(); return; } Viseur.Ouvrir(mode, async (i, z, m) => { enVol++; try {
        if (m == "video") { await Task.Delay(250); Filmer(z); return; } if (m == "texte") { string t; try { t = await Lecture.Lire(i); } catch (Exception e) { Journal.Note("texte", e); t = null; } if (t == null) Annonce.Dire("Windows n'a pas de lecture de texte", "Ajoute « Reconnaissance optique » dans Langue et région.", null); else if (t.Trim() == "") Annonce.Dire("Aucun texte trouvé", "Essaie un cadre plus serré.", null); else { Copier(() => Clipboard.SetText(t)); Annonce.Dire("Texte copié", t.Length > 160 ? t.Substring(0, 160) + "…" : t, null); } return; }
        var p = Neuf(".png"); Ecrire(i, p); Copier(() => Clipboard.SetImage(i)); Annonce.Vignette(i, p); Une()?.Lister(); } catch (Exception e) { Journal.Note("capture", e); Annonce.Dire("La capture n'a pas marché", e.Message, null); } finally { enVol--; } });
    }
    static void Copier(Action a) { for (int k = 0; k < 5; k++) try { a(); return; } catch (COMException) { Thread.Sleep(40); } }
    static Captures Une() => Fonctions.Ouvertes.OfType<Captures>().FirstOrDefault();
    static string enregistre;
    static void Filmer(Int32Rect z) {
      enregistre = Neuf(".mp4"); film = new Film(z, enregistre); var t = UI.Texte("0:00", 14, "Texte", true); t.Margin = new Thickness(8, 0, 12, 0); var s = new StackPanel { Orientation = Orientation.Horizontal }; s.Children.Add(new Ellipse { Width = 11, Height = 11, Fill = Brushes.Red, Margin = new Thickness(4, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center }); s.Children.Add(t); var b = UI.Bouton("Arrêter", () => _ = Arreter(), "Principal"); System.Windows.Automation.AutomationProperties.SetName(b, "Arrêter la vidéo"); s.Children.Add(b);
      pastille = Annonce.Fenetre("Vidéo en cours", UI.Carte(s, 9)); Natif.SetWindowDisplayAffinity(UI.Poignee(pastille), 0x11); var h = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) }; h.Tick += (o, e) => { if (film == null) { h.Stop(); return; } t.Text = film.Duree.ToString(@"m\:ss"); if (film.Mort) { h.Stop(); _ = Arreter(); } }; h.Start();       // la pastille n'apparaît pas dans la vidéo
    }
    public static async Task Arreter() { var f = film; if (f == null) return; film = null; pastille?.Close(); pastille = null; try { await f.Arreter(); Annonce.Dire("Vidéo enregistrée", System.IO.Path.GetFileName(enregistre), () => Applis.Lancer(enregistre)); Une()?.Lister(); } catch (Exception e) { Journal.Note("vidéo", e); try { if (new FileInfo(enregistre).Length == 0) File.Delete(enregistre); } catch { } Annonce.Dire("La vidéo n'a pas marché", e.Message, null); } Programme.FichiersFermes(); }
    static int enVol; public static bool Occupe => film != null || enVol > 0 || Viseur.Ouvert;
    /// <summary>« image », « texte » ou « video » : on vise tout de suite, sans ouvrir la fenêtre.</summary>
    public static bool Direct(string q) { if (q != "image" && q != "texte" && q != "video") return false; Viser(q); return true; }

    readonly WrapPanel grille = new WrapPanel(); readonly ScrollViewer liste;
    public Captures(string quoi) : base("Captures", 860, 620) {
      liste = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }; var s = new StackPanel { Margin = new Thickness(22, 10, 22, 22) }; liste.Content = s; var g = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
      foreach (var (id, n, ic) in new[] { ("image", "Photo", "capture"), ("texte", "Copier un texte", "texte"), ("video", "Vidéo", "film") }) { var x = new StackPanel { Orientation = Orientation.Horizontal }; x.Children.Add(UI.Icone(ic, 18, "Herite")); var t = UI.Texte(n, 13.5, "Herite"); t.Margin = new Thickness(9, 0, 0, 0); x.Children.Add(t); var b = UI.Bouton(x, async () => { Hide(); await Task.Delay(180); Viser(id); Viens(); }, id == "image" ? "Principal" : "Second"); b.Height = 40; b.Padding = new Thickness(16, 0, 16, 0); b.Margin = new Thickness(0, 0, 8, 0); System.Windows.Automation.AutomationProperties.SetName(b, n); g.Children.Add(b); } s.Children.Add(g);
      s.Children.Add(UI.Texte(Programme.Seul == null ? (Programme.ToucheCapture == null ? "Active le bureau Limpide pour avoir un raccourci clavier." : Programme.ToucheCapture + " lance une capture depuis n'importe où.") : "Chaque photo est copiée, et rangée dans Images, Captures.", 12.5, "Gris")); s.Children.Add(Rubrique("Dernières captures")); s.Children.Add(grille); EnHaut("dossier", "Ouvrir le dossier", () => { Directory.CreateDirectory(Dossier); Applis.Lancer(Dossier); }, "Touche", true); Corps(liste); Lister(); if (!string.IsNullOrWhiteSpace(quoi)) Recevoir(quoi);
    }
    /// <summary>La fenêtre revient quand le viseur se ferme.</summary>
    void Viens() { var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) }; t.Tick += (s, e) => { if (Viseur.Ouvert) return; t.Stop(); if (!IsVisible) Show(); }; t.Start(); }
    public override void Recevoir(string q) { if (File.Exists(q)) new Retouche(q).Show(); }
    public void Lister() {
      grille.Children.Clear(); if (!Directory.Exists(Dossier)) { grille.Children.Add(UI.Texte("Rien pour l'instant.", 13, "Gris")); return; } var l = new DirectoryInfo(Dossier).GetFiles().Where(f => f.Extension == ".png" || f.Extension == ".jpg" || f.Extension == ".mp4").OrderByDescending(f => f.LastWriteTime).Take(40).ToList(); if (l.Count == 0) grille.Children.Add(UI.Texte("Rien pour l'instant.", 13, "Gris"));
      foreach (var f in l) { var i = new Image { Height = 104, Stretch = Stretch.Uniform }; Applis.Icone(f.FullName, x => { if (i.Source == null) i.Source = x; }); if (f.Extension != ".mp4") Task.Run(() => { try { using (var st = File.OpenRead(f.FullName)) { var b = new BitmapImage(); b.BeginInit(); b.StreamSource = st; b.DecodePixelHeight = 208; b.CacheOption = BitmapCacheOption.OnLoad; b.EndInit(); b.Freeze(); Dispatcher.BeginInvoke(new Action(() => i.Source = b)); } } catch { } }); var x0 = new StackPanel(); x0.Children.Add(i); var n = UI.Texte(f.LastWriteTime.ToString("d MMM, HH:mm") + (f.Extension == ".mp4" ? " · vidéo" : ""), 11.5, "Gris"); n.Margin = new Thickness(0, 7, 0, 0); n.HorizontalAlignment = HorizontalAlignment.Center; x0.Children.Add(n); var c = UI.Bouton(UI.Carte(x0, 9), () => { if (f.Extension == ".mp4") Applis.Lancer(f.FullName); else new Retouche(f.FullName).Show(); }, "Plat"); c.Width = 196; c.Padding = new Thickness(0); c.Margin = new Thickness(0, 0, 8, 8); c.HorizontalContentAlignment = HorizontalAlignment.Stretch; System.Windows.Automation.AutomationProperties.SetName(c, f.Name); c.ContextMenu = new ContextMenu(); c.ContextMenu.Items.Add(UI.Entree("Ouvrir", () => Applis.Lancer(f.FullName))); c.ContextMenu.Items.Add(UI.Entree("Mettre à la corbeille", async () => { await Disque.Faire(Disque.Acte.Jeter, new[] { f.FullName }, null, UI.Poignee(this), false); Lister(); })); grille.Children.Add(c); }
    }
  }

  /// <summary>Annoter une image, puis la copier ou l'enregistrer.</summary>
  sealed class Retouche : Atelier {
    public Retouche(string chemin, BitmapSource deja = null) : base(System.IO.Path.GetFileName(chemin), 980, 700) {
      BitmapSource b = deja; if (b == null) using (var f = File.OpenRead(chemin)) { var x = BitmapDecoder.Create(f, BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad).Frames[0]; b = new WriteableBitmap(x); b.Freeze(); }
      var a = new Ardoise(b) { Margin = new Thickness(20, 12, 20, 20) }; var sep = new Border { Width = 10 }; Haut.Children.Add(sep); foreach (var o in a.Outils()) Haut.Children.Add(o); EnHaut("Enregistrer", "Enregistrer", () => { try { Captures.Ecrire(a.Rendre(), chemin); Close(); Fonctions.Ouvertes.OfType<Captures>().FirstOrDefault()?.Lister(); } catch (Exception e) { MessageBox.Show(this, e.Message, "Captures"); } }, "Principal", true); EnHaut("Copier", "Copier l'image", () => { try { Clipboard.SetImage(a.Rendre()); } catch (COMException) { } }, "Second", true);
      EnHaut("Lire le texte", "Copier le texte de l'image", async () => { try { var t = await Lecture.Lire(a.Rendre()); if (!string.IsNullOrWhiteSpace(t)) { Clipboard.SetText(t); Annonce.Dire("Texte copié", t.Length > 160 ? t.Substring(0, 160) + "…" : t, null); } else Annonce.Dire("Aucun texte trouvé", "", null); } catch (Exception e) { Journal.Note("texte", e); } }, "Second", true); Corps(a); PreviewKeyDown += (s, e) => { if (e.Key == Key.Z && Keyboard.Modifiers == ModifierKeys.Control && !(Keyboard.FocusedElement is TextBox)) { a.Annuler(); e.Handled = true; } };
      Id = "Retouche"; Fonctions.Ouvertes.Add(this); Closed += (s, e) => { Fonctions.Ouvertes.Remove(this); Programme.FichiersFermes(); Memoire.Alleger(); };
    }
  }

  /// <summary>Nos petits messages, en bas à droite. Ils ne prennent pas le clavier.</summary>
  static class Annonce {
    static Window derniere;
    public static Window Fenetre(string titre, UIElement contenu) {
      var w = UI.Calque(true); w.Title = titre; w.Content = contenu; w.SizeToContent = SizeToContent.WidthAndHeight; w.Left = -9999; w.Top = -9999; w.Show(); void Ranger() { var z = SystemParameters.WorkArea; w.Left = z.Right - w.ActualWidth - 14; w.Top = z.Bottom - w.ActualHeight - 14; } w.SizeChanged += (s, e) => Ranger(); w.UpdateLayout(); Ranger(); return w;
    }
    static void Montrer(string titre, UIElement c, double s) { derniere?.Close(); var w = Fenetre(titre, c); derniere = w; var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(s) }; t.Tick += (a, b) => { if (w.IsMouseOver) return; t.Stop(); w.Close(); }; w.Closed += (a, b) => { t.Stop(); if (derniere == w) derniere = null; Programme.FichiersFermes(); }; t.Start(); }
    public static bool Visible => derniere != null;
    public static void Dire(string titre, string detail, Action clic) { var l = UI.Ligne(null, titre, detail, clic == null ? null : UI.Bouton("Ouvrir", () => { derniere?.Close(); clic(); }, "Second")); l.Width = 330; Montrer(titre, UI.Carte(l, 14), 6); }
    public static void Vignette(BitmapSource i, string p) { var s = new StackPanel(); var b = UI.Bouton(new Image { Source = i, MaxWidth = 230, MaxHeight = 150, Stretch = Stretch.Uniform }, () => { derniere?.Close(); new Retouche(p, i).Show(); }, "Plat"); b.Padding = new Thickness(0); b.Height = double.NaN; System.Windows.Automation.AutomationProperties.SetName(b, "Annoter la capture"); s.Children.Add(b); var t = UI.Texte("Copiée. Clique pour annoter.", 12, "Gris"); t.Margin = new Thickness(2, 7, 0, 0); s.Children.Add(t); Montrer("Capture prise", UI.Carte(s, 9), 6); }
    /// <summary>Un rappel reste affiché tant qu'on n'y a pas répondu.</summary>
    public static void Rappel(string titre, string detail, Action fait, Action plusTard) { Window w = null; var s = new StackPanel { Width = 330 }; s.Children.Add(UI.Texte(titre, 15, "Texte", true)); var d = UI.Texte(detail, 12.5, "Gris"); d.Margin = new Thickness(0, 3, 0, 12); s.Children.Add(d); var b = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right }; var p = UI.Bouton("Dans 10 minutes", () => { w.Close(); plusTard(); }, "Second"); p.Margin = new Thickness(0, 0, 8, 0); b.Children.Add(p); b.Children.Add(UI.Bouton("Fait", () => { w.Close(); fait(); }, "Principal")); s.Children.Add(b); w = Fenetre("Rappel", UI.Carte(s, 16)); System.Media.SystemSounds.Asterisk.Play(); }
  }
}
