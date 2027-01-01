using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace Limpide {
  /// <summary>Écrire un PDF à partir de pages d'autres PDF et d'images. À part : lire cette classe charge PDFsharp.</summary>
  static class Assembleur {
    public sealed class Page { public string Source; public int Num, Tour; public byte[] Dessin, Image; public double L, H; }       // Dessin : par-dessus la page ; Image : à la place de la page. L et H en points, comme on la voit
    public static bool Lisible(string p) { try { using (var d = PdfReader.Open(p, PdfDocumentOpenMode.Import)) return d.PageCount > 0; } catch (Exception e) { Journal.Note("pdf " + Path.GetExtension(p), e); return false; } }
    public static void Ecrire(IList<Page> pages, string cible) {
      var ouverts = new Dictionary<string, PdfDocument>(StringComparer.OrdinalIgnoreCase); var tmp = cible + ".neuf"; try {
        using (var s = new PdfDocument()) {
          foreach (var p in pages) {
            if (p.Image != null) { var n = s.AddPage(); n.Width = XUnit.FromPoint(p.L); n.Height = XUnit.FromPoint(p.H); using (var g = XGraphics.FromPdfPage(n)) using (var i = XImage.FromStream(new MemoryStream(p.Image))) g.DrawImage(i, 0, 0, p.L, p.H); continue; }
            if (!ouverts.TryGetValue(p.Source, out var d)) ouverts[p.Source] = d = PdfReader.Open(p.Source, PdfDocumentOpenMode.Import); var x = s.AddPage(d.Pages[p.Num]); int tour = ((x.Rotate + p.Tour) % 360 + 360) % 360;
            if (p.Dessin != null) {       // on dessine sur la page telle qu'on la voit : rognée et tournée comme elle
              x.Rotate = 0; var m = x.MediaBox; var c = x.CropBox; if (c.IsEmpty || c.Width <= 0 || c.Height == 0) c = m; double l = Math.Abs(c.X2 - c.X1), h = Math.Abs(c.Y2 - c.Y1), ox = Math.Min(c.X1, c.X2), oy = x.Height.Point - Math.Max(c.Y1, c.Y2);
              using (var g = XGraphics.FromPdfPage(x, XGraphicsPdfPageOptions.Append)) using (var i = XImage.FromStream(new MemoryStream(p.Dessin))) { g.TranslateTransform(ox, oy); if (tour == 90) g.MultiplyTransform(new XMatrix(0, -1, 1, 0, 0, h)); else if (tour == 180) g.MultiplyTransform(new XMatrix(-1, 0, 0, -1, l, h)); else if (tour == 270) g.MultiplyTransform(new XMatrix(0, 1, -1, 0, l, 0)); bool droit = tour % 180 == 0; g.DrawImage(i, 0, 0, droit ? l : h, droit ? h : l); }
            } x.Rotate = tour;
          } s.Save(tmp);
        } if (File.Exists(cible)) File.Replace(tmp, cible, null); else File.Move(tmp, cible);
      } finally { foreach (var d in ouverts.Values) d.Dispose(); try { File.Delete(tmp); } catch { } }
    }
  }

  /// <summary>Voir, annoter, signer, recadrer, assembler et convertir des PDF et des images.</summary>
  sealed class Visionneuse : Atelier {
    sealed class Feuille { public string Source; public int Num = -1, Tour; public BitmapSource Image; public Ardoise A; public Image Vignette; public Button Bouton; public bool Pdf => Num >= 0; }
    readonly List<Feuille> feuilles = new List<Feuille>(); readonly Dictionary<string, PagesPdf> docs = new Dictionary<string, PagesPdf>(StringComparer.OrdinalIgnoreCase); Feuille ici; string premier; double zoom = 1; bool touche; int tour;
    readonly StackPanel bande = new StackPanel { Margin = new Thickness(12, 4, 8, 12) }; readonly ScrollViewer flanc, vue = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }; readonly Grid milieu = new Grid(); readonly StackPanel outils = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10, 0, 0, 0) }; readonly TextBlock info = UI.Texte("", 12, "Gris"); string outil = "crayon"; Color couleur = Color.FromRgb(0xFF, 0x3B, 0x30);
    static readonly string[] Images = { ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".tif", ".tiff", ".webp", ".heic", ".ico" }; public static bool Sait(string p) { var e = Path.GetExtension(p).ToLowerInvariant(); return e == ".pdf" || Images.Contains(e); }
    const string FILTRE = "PDF et images|*.pdf;*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff;*.webp;*.heic";

    public Visionneuse(string quoi) : base("Aperçu", 1080, 780) {
      EnHaut("dossier", "Ouvrir", () => Choisir(false)); EnHaut("plus", "Ajouter des pages", () => Choisir(true)); Haut.Children.Add(outils); EnHaut("Enregistrer…", "Enregistrer", Enregistrer, "Principal", true); EnHaut("texte", "Copier le texte de la page", LireTexte, "Touche", true); EnHaut("tourner", "Tourner la page", Tourner, "Touche", true); var si = EnHaut("signer", "Signer", Signer, "Touche", true); signer = si;
      flanc = new ScrollViewer { Content = bande, Width = 158, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false, Visibility = Visibility.Collapsed }; var d = new DockPanel(); DockPanel.SetDock(flanc, Dock.Left); d.Children.Add(flanc); info.Margin = new Thickness(18, 4, 18, 8); DockPanel.SetDock(info, Dock.Bottom); d.Children.Add(info); vue.Content = milieu; d.Children.Add(vue); Corps(d); vue.SizeChanged += (s, e) => Ajuster(); vue.PreviewMouseWheel += (s, e) => { if (Keyboard.Modifiers == ModifierKeys.Control) { zoom = Math.Max(1, Math.Min(6, zoom * (e.Delta > 0 ? 1.15 : .87))); Ajuster(); e.Handled = true; } };
      AllowDrop = true; DragOver += (s, e) => { e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None; e.Handled = true; }; Drop += (s, e) => { if (e.Data.GetData(DataFormats.FileDrop) is string[] f) _ = Ajouter(f); };
      PreviewKeyDown += (s, e) => { if (Keyboard.FocusedElement is TextBox) return; e.Handled = true; if (e.Key == Key.Z && Keyboard.Modifiers == ModifierKeys.Control) ici?.A?.Annuler(); else if (e.Key == Key.S && Keyboard.Modifiers == ModifierKeys.Control) Enregistrer(); else if (e.Key == Key.O && Keyboard.Modifiers == ModifierKeys.Control) Choisir(false); else if (e.Key == Key.PageDown || e.Key == Key.Right) Voisine(1); else if (e.Key == Key.PageUp || e.Key == Key.Left) Voisine(-1); else e.Handled = false; };
      Closed += (s, e) => { tour++; foreach (var d in docs.Values) d.Dispose(); docs.Clear(); };
      Closing += (s, e) => { if (touche && MessageBox.Show(this, "Fermer sans enregistrer ?", "Aperçu", MessageBoxButton.OKCancel) != MessageBoxResult.OK) e.Cancel = true; }; Vide(); if (!string.IsNullOrWhiteSpace(quoi)) Recevoir(quoi);
    }
    readonly Button signer;
    void Vide() { milieu.Children.Clear(); var s = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center }; var i = UI.Icone("fichier", 54, "Gris", 1.2); s.Children.Add(i); var t = UI.Texte("Glisse ici un PDF ou des images", 17, "Texte", true); t.Margin = new Thickness(0, 14, 0, 4); t.HorizontalAlignment = HorizontalAlignment.Center; s.Children.Add(t); var d = UI.Texte("Plusieurs fichiers à la fois : ils sont assemblés.", 13, "Gris"); d.HorizontalAlignment = HorizontalAlignment.Center; s.Children.Add(d); var b = UI.Bouton("Ouvrir…", () => Choisir(false), "Principal"); b.Margin = new Thickness(0, 16, 0, 0); b.HorizontalAlignment = HorizontalAlignment.Center; s.Children.Add(b); milieu.Children.Add(s); info.Text = ""; outils.Children.Clear(); }
    public override void Recevoir(string q) => _ = Ajouter(q.Split('|').Where(File.Exists).ToArray());
    void Choisir(bool ajouter) { var o = new OpenFileDialog { Multiselect = true, Filter = FILTRE }; if (o.ShowDialog(this) != true) return; if (!ajouter) { if (touche && MessageBox.Show(this, "Abandonner les changements ?", "Aperçu", MessageBoxButton.OKCancel) != MessageBoxResult.OK) return; feuilles.Clear(); tour++; foreach (var d in docs.Values) d.Dispose(); docs.Clear(); bande.Children.Clear(); ici = null; premier = null; touche = false; } _ = Ajouter(o.FileNames); }

    public static BitmapSource Charger(string p) { using (var f = File.OpenRead(p)) { var x = BitmapDecoder.Create(f, BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad).Frames[0]; int sens = 0; try { if ((x.Metadata as BitmapMetadata)?.GetQuery("/app1/ifd/{ushort=274}") is ushort o) sens = o == 6 ? 90 : o == 3 ? 180 : o == 8 ? 270 : 0; } catch { } BitmapSource b = x; double k = Math.Min(1, 6000.0 / Math.Max(x.PixelWidth, x.PixelHeight)); if (sens != 0 || k < 1) { var t = new TransformGroup(); t.Children.Add(new ScaleTransform(k, k)); t.Children.Add(new RotateTransform(sens)); b = new TransformedBitmap(x, t); } var c = new WriteableBitmap(new FormatConvertedBitmap(b, PixelFormats.Bgra32, null, 0)); c.Freeze(); return c; } }       // une photo de téléphone est souvent couchée, avec son sens noté à côté
    async Task Ajouter(string[] f) {
      int ce = ++tour; bool debut = feuilles.Count == 0; Feuille cible = null; foreach (var p in f) try { if (Path.GetExtension(p).ToLowerInvariant() == ".pdf") { if (!docs.TryGetValue(p, out var d)) docs[p] = d = await PagesPdf.Ouvrir(p); for (int i = 0; i < d.Nombre; i++) { var x = new Feuille { Source = p, Num = i }; feuilles.Add(x); cible = cible ?? x; } } else if (Sait(p)) { var x = new Feuille { Source = p, Image = Charger(p) }; feuilles.Add(x); cible = cible ?? x; } else continue; premier = premier ?? p; } catch (Exception e) { Journal.Note("aperçu", e); MessageBox.Show(this, Path.GetFileName(p) + " ne s'ouvre pas." + (Path.GetExtension(p).ToLowerInvariant() == ".pdf" ? " Il est peut-être protégé par un mot de passe." : ""), "Aperçu"); }
      if (cible == null) return; if (!debut) touche = true; Title = Path.GetFileName(premier) + " – Aperçu"; Bande(); await Montrer(cible); Vignettes();
    }
    void Bande() {
      bande.Children.Clear(); flanc.Visibility = feuilles.Count > 1 ? Visibility.Visible : Visibility.Collapsed; int n = 0; foreach (var f in feuilles) { n++; if (f.Vignette == null) { f.Vignette = new Image { MaxWidth = 104, MaxHeight = 140 }; RenderOptions.SetBitmapScalingMode(f.Vignette, BitmapScalingMode.HighQuality); if (!f.Pdf) f.Vignette.Source = f.Image; } (f.Vignette.Parent as Panel)?.Children.Clear(); var s = new StackPanel(); s.Children.Add(f.Vignette); var t = UI.Texte(n.ToString(), 11.5, "Herite"); t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, 5, 0, 0); s.Children.Add(t);
        var b = UI.Bouton(s, () => _ = Montrer(f), "Plat"); if (f == ici) b.SetResourceReference(BackgroundProperty, "Survol"); b.Height = double.NaN; b.MinHeight = 60; b.Padding = new Thickness(8); b.Margin = new Thickness(0, 0, 0, 4); System.Windows.Automation.AutomationProperties.SetName(b, "Page " + n); f.Bouton = b; var m = new ContextMenu(); void A(string nom, Action a, bool ok = true) => m.Items.Add(UI.Entree(nom, a, null, ok)); int r = n - 1; void Bouge(int v) { feuilles.RemoveAt(r); feuilles.Insert(r + v, f); touche = true; Bande(); } A("Monter", () => Bouge(-1), r > 0); A("Descendre", () => Bouge(1), r < feuilles.Count - 1); A("Enlever cette page", () => { feuilles.RemoveAt(r); touche = true; Bande(); if (ici == f) _ = Montrer(feuilles[Math.Min(r, feuilles.Count - 1)]); }, feuilles.Count > 1); A("Enregistrer seulement cette page…", () => Sortir(new List<Feuille> { f })); b.ContextMenu = m; bande.Children.Add(b); }
    }
    async void Vignettes() { int ce = tour; foreach (var f in feuilles.Where(x => x.Pdf && x.Vignette?.Source == null).Take(400).ToList()) { if (ce != tour || !docs.ContainsKey(f.Source)) return; try { f.Vignette.Source = await docs[f.Source].Page(f.Num, 208); } catch { } } }
    async Task Montrer(Feuille f) {
      if (ici != null && ici != f && ici.A != null) { outil = ici.A.Outil; couleur = ici.A.Couleur; if (!ici.A.Touchee && ici.Pdf) ici.A = null; } ici = f; foreach (var x in feuilles) if (x == f) x.Bouton?.SetResourceReference(BackgroundProperty, "Survol"); else x.Bouton?.ClearValue(BackgroundProperty); f.Bouton?.BringIntoView();
      if (f.A == null) { BitmapSource i; try { i = f.Pdf ? Tournee(await docs[f.Source].Page(f.Num, 1700), f.Tour) : f.Image; } catch (Exception e) { Journal.Note("page", e); info.Text = "Cette page ne s'affiche pas."; return; } if (ici != f) return; f.A = new Ardoise(i, true) { Outil = outil, Couleur = couleur, Margin = new Thickness(18, 6, 18, 6) }; f.A.Change += () => { touche = true; if (!f.Pdf) f.Vignette.Source = f.A.Rendre(); Ajuster(); }; }
      milieu.Children.Clear(); (f.A.Parent as Panel)?.Children.Clear(); milieu.Children.Add(f.A); outils.Children.Clear(); foreach (var b in f.A.Outils(!f.Pdf)) outils.Children.Add(b); zoom = 1; Ajuster(); info.Text = (feuilles.Count > 1 ? "Page " + (feuilles.IndexOf(f) + 1) + " sur " + feuilles.Count + " · " : "") + Path.GetFileName(f.Source) + " · Ctrl et molette pour zoomer";
    }
    static BitmapSource Tournee(BitmapSource i, int t) { if (t % 360 == 0) return i; var b = new WriteableBitmap(new TransformedBitmap(i, new RotateTransform(t))); b.Freeze(); return b; }
    void Ajuster() { if (ici?.A == null || vue.ActualWidth < 50) return; var i = ici.A.Fond; double k = Math.Min((vue.ActualWidth - 40) / i.PixelWidth, (vue.ActualHeight - 16) / i.PixelHeight); k = Math.Min(k, 1.6) * zoom; ici.A.Width = Math.Max(20, i.PixelWidth * k); ici.A.Height = Math.Max(20, i.PixelHeight * k); }
    void Voisine(int s) { int i = feuilles.IndexOf(ici) + s; if (ici != null && i >= 0 && i < feuilles.Count) _ = Montrer(feuilles[i]); }
    async void Tourner() { if (ici?.A == null) return; var f = ici; if (!f.Pdf) { f.A.Tourner(); return; } if (f.A.Touchee) { f.Image = Tournee(f.A.Rendre(), 90); f.Num = -1; f.Vignette.Source = f.Image; } else { f.Tour = (f.Tour + 90) % 360; f.Vignette.Source = Tournee((BitmapSource)f.Vignette.Source ?? f.A.Fond, 90); } f.A = null; touche = true; await Montrer(f); }
    async void LireTexte() { if (ici?.A == null) return; try { var t = await Lecture.Lire(ici.A.Rendre()); if (string.IsNullOrWhiteSpace(t)) info.Text = t == null ? "Windows n'a pas de lecture de texte : ajoute « Reconnaissance optique » dans Langue et région." : "Aucun texte trouvé."; else { Clipboard.SetText(t); info.Text = "Texte copié (" + t.Length + " caractères)."; } } catch (Exception e) { Journal.Note("texte", e); info.Text = "La lecture n'a pas marché."; } }

    // ---- Signature : dessinée une fois, gardée chiffrée pour ce compte Windows ----
    static string Signature => Path.Combine(Config.Dossier, "signature.dat");
    void Signer() {
      if (ici?.A == null) return; byte[] o = null; try { if (File.Exists(Signature)) o = ProtectedData.Unprotect(File.ReadAllBytes(Signature), null, DataProtectionScope.CurrentUser); } catch { } if (o == null) { Dessiner(); return; }
      var m = new ContextMenu(); m.Items.Add(UI.Entree("Poser ma signature", () => Poser(o))); m.Items.Add(UI.Entree("En dessiner une autre…", Dessiner)); m.Items.Add(UI.Entree("Oublier ma signature", () => { try { File.Delete(Signature); } catch { } })); m.Items.Add(new Separator()); m.Items.Add(UI.Entree("Licences", () => Pieces.Licences(this))); m.PlacementTarget = signer; m.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom; m.IsOpen = true;
    }
    void Poser(byte[] o) { var b = new BitmapImage(); b.BeginInit(); b.StreamSource = new MemoryStream(o); b.CacheOption = BitmapCacheOption.OnLoad; b.EndInit(); b.Freeze(); ici.A.Coller(b); info.Text = "Glisse la signature à sa place. La molette change sa taille."; }
    void Dessiner() {
      var w = new Window { Owner = this, Title = "Signature", SizeToContent = SizeToContent.WidthAndHeight, WindowStartupLocation = WindowStartupLocation.CenterOwner, ResizeMode = ResizeMode.NoResize, WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, ShowInTaskbar = false, FontFamily = UI.Police }; var s = new StackPanel(); s.Children.Add(UI.Texte("Signe avec la souris, le doigt ou un stylet", 16, "Texte", true)); var i = new InkCanvas { Width = 560, Height = 210, Background = Brushes.White }; i.DefaultDrawingAttributes = new DrawingAttributes { Color = Color.FromRgb(0x12, 0x1A, 0x4A), Width = 3.2, Height = 3.2, FitToCurve = true }; s.Children.Add(new Border { Child = i, CornerRadius = new CornerRadius(8), Background = Brushes.White, Margin = new Thickness(0, 14, 0, 14), Padding = new Thickness(4) });
      var b = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right }; void B(string n, Action a, string st) { var x = UI.Bouton(n, a, st); x.Margin = new Thickness(8, 0, 0, 0); b.Children.Add(x); } B("Annuler", () => w.Close(), "Second"); B("Effacer", () => i.Strokes.Clear(), "Second"); B("Poser", () => { if (i.Strokes.Count == 0) return; var r = i.Strokes.GetBounds(); r.Inflate(6, 6); var v = new DrawingVisual(); using (var c = v.RenderOpen()) { c.PushTransform(new ScaleTransform(3, 3)); c.PushTransform(new TranslateTransform(-r.X, -r.Y)); i.Strokes.Draw(c); } var t = new RenderTargetBitmap((int)(r.Width * 3), (int)(r.Height * 3), 96, 96, PixelFormats.Pbgra32); t.Render(v); var o = Octets(t, true); try { File.WriteAllBytes(Signature, ProtectedData.Protect(o, null, DataProtectionScope.CurrentUser)); } catch (Exception e) { Journal.Note("signature", e); } w.Close(); Poser(o); }, "Principal"); s.Children.Add(b); w.Content = UI.Carte(s, 20); w.ShowDialog();
    }

    // ---- Enregistrer ----
    static byte[] Octets(BitmapSource b, bool png) { BitmapEncoder e = png ? new PngBitmapEncoder() : (BitmapEncoder)new JpegBitmapEncoder { QualityLevel = 90 }; e.Frames.Add(BitmapFrame.Create(b)); using (var m = new MemoryStream()) { e.Save(m); return m.ToArray(); } }
    /// <summary>Un JPEG n'a pas de transparence : on met du blanc derrière.</summary>
    static BitmapSource Opaque(BitmapSource b) { if (b.Format == PixelFormats.Bgr32) return b; var v = new DrawingVisual(); var r = new Rect(0, 0, b.PixelWidth, b.PixelHeight); using (var d = v.RenderOpen()) { d.DrawRectangle(Brushes.White, null, r); d.DrawImage(b, r); } var t = new RenderTargetBitmap(b.PixelWidth, b.PixelHeight, 96, 96, PixelFormats.Pbgra32); t.Render(v); return t; }
    async Task<BitmapSource> Finale(Feuille f) => f.A != null ? f.A.Rendre() : f.Pdf ? Tournee(await docs[f.Source].Page(f.Num, 1700), f.Tour) : f.Image;
    void Enregistrer() { if (feuilles.Count > 0) Sortir(feuilles); }
    async void Sortir(List<Feuille> l) {
      bool pdf = l.Count > 1 || l[0].Pdf; var o = new SaveFileDialog { FileName = Path.GetFileNameWithoutExtension(premier) + " modifié", InitialDirectory = Path.GetDirectoryName(Path.GetFullPath(premier)), Filter = pdf ? "PDF|*.pdf|Images PNG, une par page|*.png|Images JPEG, une par page|*.jpg" : "PNG|*.png|JPEG|*.jpg|PDF|*.pdf", AddExtension = true, DefaultExt = pdf ? "pdf" : "png" }; if (o.ShowDialog(this) != true) return; info.Text = "Enregistrement…"; IsEnabled = false;
      try {
        var x = Path.GetExtension(o.FileName).ToLowerInvariant(); if (x == ".pdf") await EnPdf(l, o.FileName); else for (int i = 0; i < l.Count; i++) { var p = l.Count == 1 ? o.FileName : Disque.Libre(Path.GetDirectoryName(o.FileName), Path.GetFileNameWithoutExtension(o.FileName) + " " + (i + 1), x); var b = await Finale(l[i]); File.WriteAllBytes(p, x == ".png" ? Octets(b, true) : Octets(Opaque(b), false)); } if (l.Count == feuilles.Count) touche = false; info.Text = "Enregistré : " + Path.GetFileName(o.FileName);
      } catch (Exception e) { Journal.Note("enregistrer", e); info.Text = ""; MessageBox.Show(this, "L'enregistrement n'a pas marché : " + e.Message, "Aperçu"); } finally { IsEnabled = true; }
    }
    async Task EnPdf(List<Feuille> l, string cible) {
      var sait = new Dictionary<string, bool>(); foreach (var s in l.Where(f => f.Pdf).Select(f => f.Source).Distinct()) sait[s] = await Task.Run(() => Assembleur.Lisible(s)); var pages = new List<Assembleur.Page>();
      foreach (var f in l) { var p = new Assembleur.Page { Source = f.Source, Num = f.Num, Tour = f.Tour }; if (f.Pdf && sait[f.Source] && !(f.A?.Cache ?? false)) { if (f.A != null && f.A.Touchee) p.Dessin = Octets(f.A.Calque(), true); } else { var b = await Finale(f); p.Image = Octets(Opaque(b), false); double k = f.Pdf ? 0 : Math.Min(595.0 / b.PixelWidth, 842.0 / b.PixelHeight); if (b.PixelWidth > b.PixelHeight && !f.Pdf) k = Math.Min(842.0 / b.PixelWidth, 595.0 / b.PixelHeight); if (f.Pdf) { var t = docs[f.Source].Taille(f.Num); k = (f.Tour % 180 == 0 ? t.Width : t.Height) / b.PixelWidth; } p.L = b.PixelWidth * k; p.H = b.PixelHeight * k; } pages.Add(p); }
      await Task.Run(() => Assembleur.Ecrire(pages, cible));
    }
  }
}
