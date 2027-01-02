using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Limpide {
  /// <summary>La fenêtre qui montre l'écran du téléphone Android.</summary>
  sealed class EcranTelephone : Atelier {
    readonly Image image = new Image { Stretch = Stretch.Uniform }; readonly TextBlock attente = UI.Texte("En attente de l'image…", 14, "Gris"); readonly Border fond = new Border { Background = Brushes.Black, Margin = new Thickness(10, 2, 10, 10), CornerRadius = new CornerRadius(10) }; WriteableBitmap toile; public Action Couper; public object Qui; bool plein; Rect avant; DispatcherTimer adieu;

    public EcranTelephone(string nom) : base("Écran de " + nom, 420, 780) {
      MinWidth = 260; RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.LowQuality);       // l'autre, plus fin, occuperait tout un cœur à chaque image
       attente.HorizontalAlignment = HorizontalAlignment.Center; attente.VerticalAlignment = VerticalAlignment.Center; var g = new Grid(); g.Children.Add(attente); g.Children.Add(image); fond.Child = g; Corps(fond);
      EnHaut("ecran", "Plein écran (F11)", Plein, droite: true); EnHaut("capture", "Garder une photo de l'écran", Photo, droite: true); EnHaut("epingle", "Toujours devant", () => Topmost = !Topmost, droite: true); System.Windows.Automation.AutomationProperties.SetName(image, "Écran du téléphone");
      fond.MouseLeftButtonDown += (s, e) => { if (e.ClickCount == 2) Plein(); }; PreviewKeyDown += (s, e) => { if (e.Key == Key.F11 || e.Key == Key.Escape && plein) { e.Handled = true; Plein(); } }; Closed += (s, e) => { adieu?.Stop(); Couper?.Invoke(); };
    }
    public void Changer(string nom) { var c = Couper; Couper = null; c?.Invoke(); Title = "Écran de " + nom; adieu?.Stop(); attente.Text = "En attente de l'image…"; Activate(); }

    /// <summary>Le téléphone a tourné, ou on commence : la fenêtre prend ses proportions.</summary>
    public void Taille(int l, int h) => Dispatcher.BeginInvoke(new Action(() => {
      if (plein || WindowState != WindowState.Normal) return; var z = SystemParameters.WorkArea; double bordL = 20, bordH = 66, e = Math.Min(Math.Min((z.Height - 40 - bordH) / h, (z.Width - 40 - bordL) / l), Math.Max(l, h) > 0 ? 860.0 / Math.Max(l, h) : 1); double nl = Math.Max(MinWidth, l * e + bordL), nh = Math.Max(MinHeight, h * e + bordH), cx = Left + ActualWidth / 2, cy = Top + ActualHeight / 2;
      Width = nl; Height = nh; Left = Math.Max(z.Left + 8, Math.Min(cx - nl / 2, z.Right - nl - 8)); Top = Math.Max(z.Top + 8, Math.Min(cy - nh / 2, z.Bottom - nh - 8));
    }));
    /// <summary>Appelé par le fil du décodeur : il attend que l'image soit posée, et garde ainsi le rythme de l'affichage.</summary>
    public void Montrer(int[] o, int l, int h) => Dispatcher.Invoke(DispatcherPriority.Render, new Action(() => {
      if (toile == null || toile.PixelWidth != l || toile.PixelHeight != h) { image.Source = toile = new WriteableBitmap(l, h, 96, 96, PixelFormats.Bgr32, null); attente.Visibility = Visibility.Collapsed; image.Opacity = 1; }
      toile.WritePixels(new Int32Rect(0, 0, l, h), o, l * 4, 0); Images++;
    }));
    internal int Images;
    /// <summary>Une seule image, à la place exacte de la fenêtre qu'elle remplace.</summary>
    public void Figer(BitmapSource i, Natif.RECT r) {
      attente.Visibility = Visibility.Collapsed; image.Source = toile = new WriteableBitmap(i); RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality); EnHaut("Reprendre", "Revoir l'iPhone en direct", Close, "Principal");
      WindowStartupLocation = WindowStartupLocation.Manual; Show(); var h = UI.Poignee(this); Natif.SetWindowPos(h, IntPtr.Zero, r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top, 0x4); var m = Moniteurs.De(h); if (r.Right - r.Left >= m.Taille.Width && r.Bottom - r.Top >= m.Taille.Height) { Natif.SetWindowPos(h, IntPtr.Zero, r.Left + 80, r.Top + 60, (int)m.Taille.Width * 2 / 3, (int)m.Taille.Height * 2 / 3, 0x4); Plein(); } Activate();
    }
    /// <summary>Le téléphone a arrêté. On laisse le temps d'une reconnexion avant de fermer.</summary>
    public void Finir(object qui) { if (qui != Qui) return; Qui = null; Couper = null;       // une autre connexion a pris la suite
       image.Opacity = .45; attente.Text = "Terminé"; attente.Visibility = Visibility.Visible; toile = null; adieu?.Stop(); adieu = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) }; adieu.Tick += (s, e) => { adieu.Stop(); if (Couper == null) Close(); }; adieu.Start(); }

    void Plein() {
      plein = !plein; Haut.Visibility = plein ? Visibility.Collapsed : Visibility.Visible; fond.Margin = plein ? new Thickness(0) : new Thickness(10, 2, 10, 10); fond.CornerRadius = new CornerRadius(plein ? 0 : 10);
      if (plein) { avant = new Rect(Left, Top, ActualWidth, ActualHeight); Topmost = true; var m = Moniteurs.De(UI.Poignee(this)); UI.Placer(this, m, 0, 0, m.Taille.Width, m.Taille.Height); } else { Topmost = false; Left = avant.X; Top = avant.Y; Width = avant.Width; Height = avant.Height; }
    }
    void Photo() {
      if (toile == null) return; try { var d = Captures.Dossier; Directory.CreateDirectory(d); var p = Relais.Cible(d, "Téléphone " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss") + ".png"); var c = new PngBitmapEncoder(); c.Frames.Add(BitmapFrame.Create(toile)); using (var f = File.Create(p)) c.Save(f); Annonce.Dire("Photo de l'écran gardée", Path.GetFileName(p), () => Applis.Lancer(p)); } catch (Exception e) { Journal.Note("téléphone, photo", e); Annonce.Dire("La photo n'a pas pu être gardée", "", null); }
    }
  }
}
