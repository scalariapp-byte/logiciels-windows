using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Limpide {
  class Appli { public string Id, Nom, Cible = ""; public bool Args; public string Cle; }

  /// <summary>Applications installées (classiques et du Store), leurs icônes, et leur lancement.</summary>
  static class Applis {
    public const string Explorateur = "Microsoft.Windows.Explorer", Parametres = "windows.immersivecontrolpanel_cw5n1h2txyewy!microsoft.windows.immersivecontrolpanel";
    public static List<Appli> Toutes = new List<Appli>();
    public static event Action Change;
    /// <summary>Même liste, autre présentation : ceux qui l'affichent la redessinent.</summary>
    public static void Rafraichir() { if (Toutes.Count > 0) Toutes = Toutes.ToList(); }
    static readonly BlockingCollection<Action> Travaux = new BlockingCollection<Action>();
    static readonly ConcurrentDictionary<string, WeakReference<ImageSource>> Cache = new ConcurrentDictionary<string, WeakReference<ImageSource>>();     // faible : une icône que plus rien n'affiche est oubliée

    /// <summary>L'API du Bureau Windows veut un fil dédié (STA) : tout y passe, l'interface ne bloque jamais.</summary>
    public static void Demarrer(bool tout = true) {
      var t = new Thread(() => { foreach (var a in Travaux.GetConsumingEnumerable()) try { a(); } catch (Exception e) { Journal.Note("applis", e); } }) { IsBackground = true, Name = "applis" };
      t.SetApartmentState(ApartmentState.STA); t.Start();
      if (tout) { Recharger(); Guetter(); }
    }
    static readonly List<FileSystemWatcher> guets = new List<FileSystemWatcher>(); static Timer calme;
    /// <summary>Une appli installée ou enlevée change le menu Démarrer : la liste se remet à jour deux secondes après.</summary>
    static void Guetter() {
      calme = new Timer(_ => Recharger()); foreach (var d in new[] { Environment.SpecialFolder.CommonPrograms, Environment.SpecialFolder.Programs }) try { var g = new FileSystemWatcher(Environment.GetFolderPath(d), "*.lnk") { IncludeSubdirectories = true, NotifyFilter = NotifyFilters.FileName }; void Va(object s, FileSystemEventArgs e) => calme.Change(2000, Timeout.Infinite); g.Created += Va; g.Deleted += Va; g.Renamed += (s, e) => Va(s, e); g.EnableRaisingEvents = true; guets.Add(g); } catch (Exception e) { Journal.Note("applis", e); }
    }
    public static void Recharger() => Travaux.Add(() => {
      var l = DuSysteme();
      if (l.Count < 3) l.AddRange(DuMenu());
      var neuf = l.GroupBy(a => a.Id).Select(g => g.First()).OrderBy(a => a.Nom, StringComparer.CurrentCultureIgnoreCase).ToList();
      if (!neuf.Select(a => a.Id + a.Nom).SequenceEqual(Toutes.Select(a => a.Id + a.Nom))) Toutes = neuf;
      Application.Current?.Dispatcher.BeginInvoke(new Action(() => Change?.Invoke()));
    });

    static bool Utile(string nom, string id) {
      var n = Simplifier(nom);
      return n != "" && !id.StartsWith("http", StringComparison.OrdinalIgnoreCase) && !new[] { "uninstall", "desinstall", "readme", "lisez-moi", "release notes" }.Any(n.Contains);
    }

    /// <summary>Le menu Démarrer mélange applis, notices, pages web et dossiers : on ne garde que les applis.</summary>
    static bool EstNotice(string cible) {
      if (cible == "") return false;                         // appli du Store
      string ext; try { ext = Path.GetExtension(cible).ToLowerInvariant(); } catch { return false; }
      return new[] { ".chm", ".txt", ".html", ".htm", ".url", ".pdf", ".rtf", ".md", ".ini", ".log", ".css", ".xml" }.Contains(ext) || cible.Contains("://") || ext == "" && Directory.Exists(cible);
    }

    internal static List<Appli> DuSysteme() {
      var l = new List<Appli>();
      try {
        var d = Com.Creer("Shell.Application").Appel("NameSpace", "shell:AppsFolder");
        if (d == null) return l;
        foreach (var x in (System.Collections.IEnumerable)d.Appel("Items")) try {          // une appli bancale ne doit pas cacher les autres
          string nom = (string)x.Lire("Name"), id = (string)x.Lire("Path"), cible = "", args = "";
          try { cible = x.Appel("ExtendedProperty", "System.Link.TargetParsingPath") as string ?? ""; args = x.Appel("ExtendedProperty", "System.Link.Arguments") as string ?? ""; } catch { }
          if (id == Explorateur) cible = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
          if (Utile(nom, id) && !EstNotice(cible) && !Deguise.EstAirPlay(cible)) l.Add(new Appli { Id = id, Nom = nom, Cible = cible, Args = args != "", Cle = Simplifier(nom) });
        } catch (Exception e) { Journal.Note("appli illisible", e); }
      } catch (Exception e) { Journal.Note("AppsFolder", e); }
      return l;
    }
    /// <summary>Secours : les raccourcis du menu Démarrer.</summary>
    static List<Appli> DuMenu() {
      var l = new List<Appli>();
      foreach (var d in new[] { Environment.SpecialFolder.CommonPrograms, Environment.SpecialFolder.Programs })
        try { foreach (var f in Directory.GetFiles(Environment.GetFolderPath(d), "*.lnk", SearchOption.AllDirectories)) {
          var n = Path.GetFileNameWithoutExtension(f);
          if (Utile(n, f)) l.Add(new Appli { Id = f, Nom = n, Cible = Cible(f), Cle = Simplifier(n) });
        } } catch { }
      return l;
    }
    static string Cible(string lnk) { try { return (string)Com.Creer("WScript.Shell").Appel("CreateShortcut", lnk).Lire("TargetPath") ?? ""; } catch { return ""; } }

    /// <summary>Le Dock de départ : Explorateur, ce qui est épinglé à la barre des tâches, un navigateur, Paramètres.</summary>
    public static List<string> DockDeDepart() {
      var ids = new List<string> { ":fichiers", ":navigateur", ":applis" };
      var ep = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar");
      try { foreach (var f in Directory.GetFiles(ep, "*.lnk")) { var a = Trouver("", Cible(f)) ?? Toutes.FirstOrDefault(x => x.Nom == Path.GetFileNameWithoutExtension(f)); if (a != null) ids.Add(a.Id); } } catch { }
      foreach (var n in new[] { "chrome.exe", "firefox.exe", "msedge.exe" }) {
        var a = Toutes.FirstOrDefault(x => !x.Args && x.Cible.EndsWith("\\" + n, StringComparison.OrdinalIgnoreCase));
        if (a != null) { ids.Add(a.Id); break; }
      }
      if (Toutes.Any(a => a.Id == Parametres)) ids.Add(Parametres);
      ids.Add(":limpide");
      return ids.Distinct().ToList();
    }

    public static Appli ParId(string id) => Toutes.FirstOrDefault(a => a.Id == id)
      ?? (id.Length > 2 && id[1] == ':' && File.Exists(id) ? new Appli { Id = id, Nom = NomExe(id), Cible = id, Cle = Simplifier(NomExe(id)) } : null);
    public static Appli Trouver(string aumid, string exe) =>
      (string.IsNullOrEmpty(aumid) ? null : Toutes.FirstOrDefault(a => string.Equals(a.Id, aumid, StringComparison.OrdinalIgnoreCase)))
      ?? (string.IsNullOrEmpty(exe) ? null : Toutes.Where(a => string.Equals(a.Cible, exe, StringComparison.OrdinalIgnoreCase)).OrderBy(a => a.Args).FirstOrDefault(a => !a.Args));

    static readonly ConcurrentDictionary<string, string> Noms = new ConcurrentDictionary<string, string>();
    public static string NomExe(string exe) => Noms.GetOrAdd(exe ?? "", e => {
      try { var d = FileVersionInfo.GetVersionInfo(e).FileDescription; if (!string.IsNullOrWhiteSpace(d)) return d.Trim(); } catch { }
      return Path.GetFileNameWithoutExtension(e);
    });

    public static void Lancer(string id) {
      Programme.ChaqueDock(d => d.Enfoncer(id));             // sa touche s'enfonce, d'où que vienne l'ordre
      try {
        if (id == ":applis") { Programme.OuvrirLanceur(); return; }
        if (id == ":fichiers") { Programme.OuvrirFichiers(null, Fichiers.Ouvertes.Count > 0); return; }
        if (Config.I.NosFichiers && id.Length > 2 && id[1] == ':' && Directory.Exists(id)) { Programme.OuvrirFichiers(id, true); return; }
        if (id == ":navigateur") { Programme.OuvrirNavigateur(null, Programme.Navigateurs.Count > 0); return; }
        if (id.StartsWith(":b:")) { var p = Disposition.ParDock(id); if (p != null) Disposition.Activer(p); return; }
        if (id == ":limpide") { Programme.OuvrirPrincipal(); return; }
        if (Annuaire.Detourner(id)) return;
        if (id.Length > 2 && id[1] == ':' || id.Contains("://") || id.StartsWith("ms-")) Process.Start(new ProcessStartInfo(id) { UseShellExecute = true });
        else Process.Start("explorer.exe", "shell:AppsFolder\\" + id);
      } catch (Exception e) { Journal.Note("lancer " + id, e); }
    }

    /// <summary>Charge l'icône sans attendre, puis la donne à l'interface.</summary>
    public static void Icone(string id, Action<ImageSource> recu) {
      if (Deguise.Dessin(id) is string de) { recu(Deguise.Image(de)); return; }
      if (EnCache(id) is ImageSource c) { recu(c); return; }
      var d = Application.Current.Dispatcher;
      Travaux.Add(() => {
        var i = EnCache(id); if (i == null) { i = ImageDe(id); if (i != null && i != DeRechange) Cache[id] = new WeakReference<ImageSource>(i); }
        if (i != null) d.BeginInvoke(new Action(() => recu(i)));
      });
    }

    static ImageSource EnCache(string id) => Cache.TryGetValue(id, out var r) && r.TryGetTarget(out var i) ? i : null;

    internal static ImageSource ImageDe(string id) {
      Natif.EcranPrincipal(out var k); int taille = k < 1.3 ? 128 : 256;            // Windows n'a que du 48 et du 256 : on réduit depuis le grand, jamais l'inverse
      bool fichier = id.Length > 2 && id[1] == ':';
      try {
        var iid = typeof(Natif.IShellItemImageFactory).GUID;
        if (Natif.SHCreateItemFromParsingName(fichier ? id : "shell:AppsFolder\\" + id, IntPtr.Zero, ref iid, out var f) == 0 && f != null)
          try {
            BitmapSource b = null;
            for (int essai = 0; essai < 4 && b == null; essai++) { if (essai > 0) Thread.Sleep(120 * essai); b = Prendre(f, taille); }      // Windows répond parfois « pas encore prête »
            if (b != null && Encadree(b)) b = Prendre(f, 48) ?? b;
            if (b != null) return b;
          } finally { Marshal.ReleaseComObject(f); }
      } catch { }
      try { if (fichier) using (var ic = System.Drawing.Icon.ExtractAssociatedIcon(id)) { var s = Imaging.CreateBitmapSourceFromHIcon(ic.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); s.Freeze(); return s; } } catch { }
      return DeRechange;
    }
    /// <summary>Miniature d'un fichier, à la taille exacte où elle s'affiche.</summary>
    internal static ImageSource Vignette(string p, int taille) {
      var iid = typeof(Natif.IShellItemImageFactory).GUID; if (Natif.SHCreateItemFromParsingName(p, IntPtr.Zero, ref iid, out var f) != 0 || f == null) return null;
      try { if (f.GetImage(new Natif.SIZE { cx = taille, cy = taille }, 0, out var h) != 0) return null; try { return Bitmap(h); } finally { Natif.DeleteObject(h); } } finally { Marshal.ReleaseComObject(f); }
    }
    /// <summary>Icône de programme ordinaire : une touche n'est jamais vide.</summary>
    internal static readonly ImageSource DeRechange = Ordinaire();
    static ImageSource Ordinaire() { try { using (var ic = System.Drawing.SystemIcons.Application) using (var g = new System.Drawing.Icon(ic, 256, 256)) { var s = Imaging.CreateBitmapSourceFromHIcon(g.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); s.Freeze(); return s; } } catch { return null; } }
    static BitmapSource Prendre(Natif.IShellItemImageFactory f, int t) {
      if (f.GetImage(new Natif.SIZE { cx = t, cy = t }, 0x4, out var h) != 0) return null;
      try { return Bitmap(h); } finally { Natif.DeleteObject(h); }
    }
    /// <summary>Quand une appli n'a qu'une petite icône, Windows la pose au milieu d'un cadre vide.</summary>
    static bool Encadree(BitmapSource b) {
      int l = b.PixelWidth, h = b.PixelHeight; if (l < 64 || h < 64) return false;
      var p = new byte[l * h * 4]; b.CopyPixels(p, l * 4, 0);
      bool Plein(int x, int y) => p[(y * l + x) * 4 + 3] > 40;
      bool Bord(Func<int, bool> f) => Enumerable.Range(0, 5).Any(f);
      bool cadre = Bord(i => Plein(i, h / 2)) && Bord(i => Plein(l - 1 - i, h / 2)) && Bord(i => Plein(l / 2, i)) && Bord(i => Plein(l / 2, h - 1 - i));
      int m = l / 8; return cadre && Enumerable.Range(m, l - 2 * m).All(i => !Plein(i, m) && !Plein(m, i) && !Plein(i, h - 1 - m) && !Plein(l - 1 - m, i));
    }
    /// <summary>La conversion toute faite de WPF perd la transparence : on relit les pixels.</summary>
    static BitmapSource Bitmap(IntPtr h) {
      if (Natif.GetObject(h, Marshal.SizeOf(typeof(Natif.BITMAP)), out var b) == 0 || b.bmWidth <= 0) return null;
      int l = b.bmWidth, ht = Math.Abs(b.bmHeight); var px = new byte[l * ht * 4];
      var i = new Natif.BITMAPINFO { biSize = 40, biWidth = l, biHeight = -ht, biPlanes = 1, biBitCount = 32 };
      var dc = Natif.GetDC(IntPtr.Zero);
      try { if (Natif.GetDIBits(dc, h, 0, (uint)ht, px, ref i, 0) == 0) return null; } finally { Natif.ReleaseDC(IntPtr.Zero, dc); }
      if (px.All(o => o == 0)) return null;                             // image vide : on passera par l'autre méthode
      bool opaque = true;
      for (int n = 3; n < px.Length; n += 4) if (px[n] != 0) { opaque = false; break; }
      if (opaque) for (int n = 3; n < px.Length; n += 4) px[n] = 255;   // vieille icône sans couche de transparence
      var s = BitmapSource.Create(l, ht, 96, 96, PixelFormats.Pbgra32, null, px, l * 4); s.Freeze();
      return s;
    }

    public static string Simplifier(string t) {
      var s = new StringBuilder();
      foreach (var c in (t ?? "").Normalize(NormalizationForm.FormD)) if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) s.Append(char.ToLowerInvariant(c));
      return s.ToString().Trim();
    }
    /// <summary>Pertinence d'un nom pour une recherche ; 0 = aucun rapport.</summary>
    public static int Note(string cle, string q) {
      if (q == "") return 0;
      if (cle == q) return 100;
      if (cle.StartsWith(q)) return 90;
      if (cle.Contains(" " + q)) return 75;
      if (q.Length > 1 && string.Concat(cle.Split(new[] { ' ', '-' }, StringSplitOptions.RemoveEmptyEntries).Select(m => m[0])).StartsWith(q)) return 65;   // « vsc » → Visual Studio Code
      if (q.Length > 1 && cle.Contains(q)) return 50;
      var mots = q.Split(' ');
      return mots.Length > 1 && mots.All(cle.Contains) ? 40 : 0;
    }
  }
}
