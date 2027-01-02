using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Limpide {
  /// <summary>Lire le texte d'une image, avec la reconnaissance de Windows : rien ne part sur internet.</summary>
  static class Lecture {
    public static async Task<string> Lire(BitmapSource image) {
      var max = (int)Windows.Media.Ocr.OcrEngine.MaxImageDimension; double k = Math.Min(1.0 * max / Math.Max(image.PixelWidth, image.PixelHeight), image.PixelHeight < 900 ? 2 : 1); var g = new FormatConvertedBitmap(k == 1 ? image : new TransformedBitmap(image, new ScaleTransform(k, k)), PixelFormats.Bgra32, null, 0); int l = g.PixelWidth, h = g.PixelHeight; var o = new byte[l * h * 4]; g.CopyPixels(o, l * 4, 0);
      using (var b = new Windows.Graphics.Imaging.SoftwareBitmap(Windows.Graphics.Imaging.BitmapPixelFormat.Bgra8, l, h, Windows.Graphics.Imaging.BitmapAlphaMode.Ignore)) {
        b.CopyFromBuffer(o.AsBuffer()); var m = Windows.Media.Ocr.OcrEngine.TryCreateFromUserProfileLanguages() ?? (Windows.Media.Ocr.OcrEngine.AvailableRecognizerLanguages.Count > 0 ? Windows.Media.Ocr.OcrEngine.TryCreateFromLanguage(Windows.Media.Ocr.OcrEngine.AvailableRecognizerLanguages[0]) : null); if (m == null) return null; var r = await m.RecognizeAsync(b); return string.Join("\r\n", r.Lines.Select(x => x.Text));
      }
    }
  }

  /// <summary>Les notifications gardées par Windows. Null : il ne donne pas l'accès.</summary>
  static class Boite {
    static Windows.UI.Notifications.Management.UserNotificationListener L => Windows.UI.Notifications.Management.UserNotificationListener.Current;
    public static async Task<List<Avis>> Lire() {
      Fin.Net = true; var q = L.GetAccessStatus(); if (q == Windows.UI.Notifications.Management.UserNotificationListenerAccessStatus.Unspecified) q = await L.RequestAccessAsync(); if (q != Windows.UI.Notifications.Management.UserNotificationListenerAccessStatus.Allowed) { if (Notifs.Permis != false) Aspiration.Noter("notifications : Windows répond " + q); return null; }
      var r = new List<Avis>(); foreach (var n in await L.GetNotificationsAsync(Windows.UI.Notifications.NotificationKinds.Toast)) try {
        var t = n.Notification.Visual.GetBinding(Windows.UI.Notifications.KnownNotificationBindings.ToastGeneric)?.GetTextElements().Select(x => x.Text ?? "").ToList() ?? new List<string>(); string nom = "", id = ""; try { nom = n.AppInfo.DisplayInfo.DisplayName; id = n.AppInfo.AppUserModelId; } catch { }
        r.Add(new Avis { Id = n.Id, Appli = nom == "" ? "Windows" : nom, AppId = id ?? "", Quand = n.CreationTime.LocalDateTime, Titre = t.Count > 0 ? t[0].Trim() : "", Texte = string.Join("\n", t.Skip(1).Where(x => x.Trim() != "")) });
      } catch { } return r;
    }
    public static void Effacer(uint id) => L.RemoveNotification(id);
  }

  /// <summary>Les applis du Microsoft Store de ce compte.</summary>
  static class Paquets {
    public class Paquet { public string Entier; public bool DeWindows; }
    public static Task<Paquet> Trouver(string famille) => Task.Run(() => { var p = new Windows.Management.Deployment.PackageManager().FindPackagesForUser("", famille).FirstOrDefault(); return p == null ? null : new Paquet { Entier = p.Id.FullName, DeWindows = p.SignatureKind == Windows.ApplicationModel.PackageSignatureKind.System }; });
    public static async Task Enlever(string famille) { var p = await Trouver(famille); if (p == null) return; var r = await new Windows.Management.Deployment.PackageManager().RemovePackageAsync(p.Entier); if (r.ExtendedErrorCode != null) throw new InvalidOperationException(string.IsNullOrWhiteSpace(r.ErrorText) ? r.ExtendedErrorCode.Message : r.ErrorText); }
  }

  /// <summary>Une vidéo MP4 de l'écran, fabriquée par les codecs de Windows. Sans le son.</summary>
  sealed class Film {
    volatile bool stop; Task fini; readonly System.Diagnostics.Stopwatch temps = new System.Diagnostics.Stopwatch(); public TimeSpan Duree => temps.Elapsed;
    public Film(Int32Rect z, string cible) { z.Width &= ~1; z.Height &= ~1; fini = Task.Run(() => Faire(z, cible)); }
    public async Task Arreter() { stop = true; try { await fini; } finally { await Task.Run(() => { GC.Collect(); GC.WaitForPendingFinalizers(); }); } } public bool Mort => fini.IsCompleted; public Exception Erreur => fini.Exception?.GetBaseException();
    async Task Faire(Int32Rect z, string cible) {
      const int HZ = 30; var p = Windows.Media.MediaProperties.VideoEncodingProperties.CreateUncompressed(Windows.Media.MediaProperties.MediaEncodingSubtypes.Bgra8, (uint)z.Width, (uint)z.Height); p.FrameRate.Numerator = HZ; p.FrameRate.Denominator = 1; p.Properties[new Guid("644b4e48-1e02-4516-b0eb-c01ca9d49ac6")] = (uint)(z.Width * 4);      // lignes rangées de haut en bas
      var s = new Windows.Media.Core.MediaStreamSource(new Windows.Media.Core.VideoStreamDescriptor(p)) { BufferTime = TimeSpan.Zero, IsLive = false }; var prise = new Ecran.Prise(z); long n = 0; var o = new byte[prise.Poids];
      Windows.Foundation.TypedEventHandler<Windows.Media.Core.MediaStreamSource, Windows.Media.Core.MediaStreamSourceStartingEventArgs> debut = (a, e) => { temps.Start(); e.Request.SetActualStartPosition(TimeSpan.Zero); };
      Windows.Foundation.TypedEventHandler<Windows.Media.Core.MediaStreamSource, Windows.Media.Core.MediaStreamSourceSampleRequestedEventArgs> image = (a, e) => { try { if (stop) { e.Request.Sample = null; return; } var quand = TimeSpan.FromTicks(n * 10000000 / HZ); var attend = quand - temps.Elapsed; if (attend.TotalMilliseconds > 1) Thread.Sleep(attend); else if (attend.TotalMilliseconds < -100) { n = (long)(temps.Elapsed.TotalSeconds * HZ); quand = TimeSpan.FromTicks(n * 10000000 / HZ); } prise.Prendre(true); Marshal.Copy(prise.Bits, o, 0, o.Length); var x = Windows.Media.Core.MediaStreamSample.CreateFromBuffer(((byte[])o.Clone()).AsBuffer(), quand); x.Duration = TimeSpan.FromTicks(10000000 / HZ); e.Request.Sample = x; n++; } catch (Exception x) { Journal.Note("vidéo", x); stop = true; e.Request.Sample = null; } }; s.Starting += debut; s.SampleRequested += image;
      var profil = Windows.Media.MediaProperties.MediaEncodingProfile.CreateMp4(Windows.Media.MediaProperties.VideoEncodingQuality.HD1080p); profil.Audio = null; profil.Video.Width = (uint)z.Width; profil.Video.Height = (uint)z.Height; profil.Video.FrameRate.Numerator = HZ; profil.Video.FrameRate.Denominator = 1; profil.Video.Bitrate = (uint)Math.Min(20000000, Math.Max(2500000, (long)z.Width * z.Height * 5)); profil.Video.PixelAspectRatio.Numerator = profil.Video.PixelAspectRatio.Denominator = 1;
      try { Directory.CreateDirectory(Path.GetDirectoryName(cible)); var d = await Windows.Storage.StorageFolder.GetFolderFromPathAsync(Path.GetDirectoryName(cible)); var f = await d.CreateFileAsync(Path.GetFileName(cible), Windows.Storage.CreationCollisionOption.ReplaceExisting); using (var w = await f.OpenAsync(Windows.Storage.FileAccessMode.ReadWrite)) { var t = new Windows.Media.Transcoding.MediaTranscoder { HardwareAccelerationEnabled = true }; var r = await t.PrepareMediaStreamSourceTranscodeAsync(s, w, profil); if (!r.CanTranscode) throw new InvalidOperationException("vidéo : " + r.FailureReason); await r.TranscodeAsync(); } } finally { temps.Stop(); stop = true; s.Starting -= debut; s.SampleRequested -= image; prise.Dispose(); }
    }
  }

  /// <summary>Les pages d'un PDF, dessinées par Windows. Le fichier est lu d'un coup : il reste libre, on peut l'enregistrer par-dessus.</summary>
  sealed class PagesPdf : IDisposable {
    Windows.Data.Pdf.PdfDocument d; Windows.Storage.Streams.InMemoryRandomAccessStream flux; public int Nombre => (int)d.PageCount;
    public static async Task<PagesPdf> Ouvrir(string p) { Fin.Net = true; var s = new Windows.Storage.Streams.InMemoryRandomAccessStream(); await s.WriteAsync(File.ReadAllBytes(p).AsBuffer()); s.Seek(0); try { return new PagesPdf { d = await Windows.Data.Pdf.PdfDocument.LoadFromStreamAsync(s), flux = s }; } catch { s.Dispose(); throw; } }
    /// <summary>Rend le document tout de suite : laissé au ramasse-miettes, Windows plante parfois à la fermeture du programme.</summary>
    public void Dispose() { finie = true; if (rendus == 0) Lacher(); }
    bool finie; int rendus;                               // jamais pendant qu'une page se dessine
    void Lacher() { var x = d; d = null; if (x == null) return; try { System.Runtime.InteropServices.Marshal.FinalReleaseComObject(x); } catch { } flux.Dispose(); }
    /// <summary>En points, comme dans le PDF (72 par pouce).</summary>
    public Size Taille(int i) { using (var g = d.GetPage((uint)i)) return new Size(g.Size.Width * .75, g.Size.Height * .75); }
    public async Task<BitmapSource> Page(int i, int largeur) { if (finie) throw new ObjectDisposedException("pdf"); rendus++; try { return await Dessiner(i, largeur); } finally { if (--rendus == 0 && finie) Lacher(); } }
    async Task<BitmapSource> Dessiner(int i, int largeur) { using (var g = d.GetPage((uint)i)) using (var s = new Windows.Storage.Streams.InMemoryRandomAccessStream()) { await g.RenderToStreamAsync(s, new Windows.Data.Pdf.PdfPageRenderOptions { DestinationWidth = (uint)largeur }); var b = new BitmapImage(); b.BeginInit(); b.StreamSource = s.AsStreamForRead(); b.CacheOption = BitmapCacheOption.OnLoad; b.EndInit(); var c = new FormatConvertedBitmap(b, PixelFormats.Bgr32, null, 0); var w = BitmapSource.Create(c.PixelWidth, c.PixelHeight, 96, 96, PixelFormats.Bgr32, null, Pixels(c), c.PixelWidth * 4); w.Freeze(); return w; } }
    static byte[] Pixels(BitmapSource c) { var o = new byte[c.PixelWidth * c.PixelHeight * 4]; c.CopyPixels(o, c.PixelWidth * 4, 0); return o; }
  }
}
