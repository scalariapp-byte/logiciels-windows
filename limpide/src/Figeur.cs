using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Limpide {
  /// <summary>
  /// Figer l'écran de l'iPhone : le PC garde l'image, et l'iPhone sert à autre chose. La fenêtre du récepteur n'est pas à nous :
  /// on en prend une photo, on la cache, et on montre la photo à sa place. Le son continue, sinon on ne l'entendrait plus nulle part.
  /// </summary>
  static class Figeur {
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Natif.POINT p); [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint f); [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr h, Natif.EnumFenetre f, IntPtr l);
    static IntPtr vivante; static DateTime depuis; static Window bouton; static EcranTelephone figee; static bool enCours; static DispatcherTimer montre;
    public static bool Possible => figee != null || vivante != IntPtr.Zero && Natif.IsWindow(vivante) && Natif.IsWindowVisible(vivante);

    /// <summary>La fenêtre de l'image, pas celle des réglages du récepteur : GStreamer, qui dessine l'image, signe ses fenêtres.</summary>
    static bool EstImage(IntPtr h) { bool G(IntPtr x) => Natif.Classe(x).StartsWith("gst", StringComparison.OrdinalIgnoreCase); if (G(h)) return true; bool oui = false; EnumChildWindows(h, (x, p) => !(oui = G(x)), IntPtr.Zero); return oui; }

    /// <summary>Appelé pour chaque fenêtre du récepteur, quand la liste des fenêtres change.</summary>
    public static void Voir(IntPtr h) {
      if (h == vivante || !EstImage(h)) return; vivante = h; depuis = DateTime.UtcNow;
      if (figee != null) { Natif.ShowWindowAsync(h, 0); return; }       // l'iPhone a tourné ou s'est relié de nouveau : toujours figé
      if (montre == null) { montre = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) }; montre.Tick += (s, e) => Suivre(); } montre.Start();
    }

    /// <summary>Le bouton se montre quelques secondes au début, puis quand la souris est sur l'image.</summary>
    static void Suivre() {
      if (enCours) return; if (figee != null || !Natif.IsWindow(vivante)) { if (figee == null) vivante = IntPtr.Zero; montre.Stop(); bouton?.Close(); bouton = null; return; }
      bool oui = false; if (Natif.IsWindowVisible(vivante) && !Natif.IsIconic(vivante) && Natif.GetCursorPos(out var p)) { var sous = GetAncestor(WindowFromPoint(p), 2); oui = sous == vivante || bouton != null && sous == UI.Poignee(bouton) || (DateTime.UtcNow - depuis).TotalSeconds < 8 && Natif.GetForegroundWindow() == vivante; }
      if (!oui) { if (bouton?.IsVisible == true) bouton.Hide(); return; }
      if (bouton == null) { var b = UI.Bouton("Figer", () => _ = Figer(), "Principal"); b.ToolTip = "Garder cette image sur le PC"; b.Focusable = false; bouton = UI.Calque(true); bouton.Title = "Figer l'iPhone"; bouton.Content = UI.Carte(b, 7); bouton.SizeToContent = SizeToContent.WidthAndHeight; }
      if (!bouton.IsVisible) bouton.Show(); var z = Ecran.Interieur(vivante); var h = UI.Poignee(bouton); Natif.GetWindowRect(h, out var r); Natif.SetWindowPos(h, new IntPtr(-1), z.X + (z.Width - (r.Right - r.Left)) / 2, z.Y + z.Height - (r.Bottom - r.Top) - 10, 0, 0, 0x11);       // 0x11 : même taille, sans prendre la main
    }

    public static void Basculer() { if (figee != null) figee.Close(); else if (Possible) _ = Figer(); else Annonce.Dire("Aucun écran d'iPhone ici", "Lance d'abord la recopie depuis l'iPhone.", null); }

    static async Task Figer() {
      if (enCours || figee != null || !Possible) return; enCours = true;
      try {
        var h = vivante; if (Natif.IsIconic(h)) { Natif.ShowWindowAsync(h, 4); await Task.Delay(400); } bouton?.Hide();
        var i = Ecran.DeFenetre(h); if (i == null) { Natif.SetForegroundWindow(h); await Task.Delay(200); i = Ecran.Photo(Ecran.Interieur(h)); }       // certaines cartes graphiques ne donnent pas l'image : on photographie l'écran
        Natif.GetWindowRect(h, out var r); var w = new EcranTelephone("l'iPhone, figé"); w.Figer(i, r); figee = w;
        w.Closed += (s, e) => { figee = null; Rendre(); }; await Task.Delay(120); Natif.ShowWindowAsync(h, 0);       // dans cet ordre, rien ne clignote
      } catch (Exception e) { Journal.Note("figer", e); Annonce.Dire("L'image n'a pas pu être figée", "", null); } finally { enCours = false; }
    }

    static void Rendre() { if (!Natif.IsWindow(vivante)) { vivante = IntPtr.Zero; return; } Natif.ShowWindowAsync(vivante, 5); Natif.SetForegroundWindow(vivante); depuis = DateTime.UtcNow; montre?.Start(); }
    /// <summary>En quittant : la fenêtre cachée n'est pas à nous, on la rend.</summary>
    public static void Quitter() { if (figee != null && Natif.IsWindow(vivante)) Natif.ShowWindowAsync(vivante, 5); }
  }
}
