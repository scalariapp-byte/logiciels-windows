using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace Limpide {
  class Oublie { public string Chemin, Garde; public long Taille; public DateTime Touche; public bool Coche; public string Nom => Path.GetFileName(Chemin); }
  class Rayon { public string Titre, Aide; public List<Oublie> Fichiers = new List<Oublie>(); }
  class Dormeur { public Installe Qui; public DateTime? Vu; public long Poids; }

  /// <summary>Cherche dans le dossier de l'utilisateur ce qui ne sert plus. Ne supprime rien : tout passe par la corbeille, après un choix.</summary>
  static class Inutile {
    static readonly HashSet<string> Installeurs = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".exe", ".msi", ".msix", ".msixbundle", ".appx", ".appxbundle", ".iso", ".img", ".dmg", ".apk", ".crdownload", ".part", ".partial", ".opdownload" };
    /// <summary>Jamais proposés : courrier, mots de passe, machines virtuelles, bases de données. Leur date ne dit pas s'ils servent.</summary>
    static readonly HashSet<string> Precieux = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".pst", ".ost", ".kdbx", ".key", ".pem", ".vhd", ".vhdx", ".vdi", ".vmdk", ".qcow2", ".db", ".sqlite", ".sqlite3", ".mdb", ".accdb", ".lrcat", ".wallet", ".dat", ".lnk", ".url" };
    const long Mo = 1 << 20;

    /// <summary>Windows note-t-il quand un fichier est ouvert ? Sinon on ne peut parler que de modification.</summary>
    public static bool NoteLesOuvertures { get { try { using (var h = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)) using (var k = h.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\FileSystem")) return k?.GetValue("NtfsDisableLastAccessUpdate") is int v && (v & 1) == 0; } catch { return false; } } }
    public static string Profil => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    /// <summary>Le dossier Téléchargements, même déplacé.</summary>
    public static string Telechargements { get { try { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders")) if (k?.GetValue("{374DE290-123F-4565-9164-39C4925E467B}") is string s && s != "") return Environment.ExpandEnvironmentVariables(s); } catch { } return Path.Combine(Profil, "Downloads"); } }

    static bool Dans(string p, string d) => p.StartsWith(d.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase);
    /// <summary>Tous les fichiers à soi. Un dossier qui contient un programme ou un projet est laissé entier : en retirer un morceau le casserait.</summary>
    static void Marcher(string d, string tele, List<FileInfo> l, CancellationToken stop, bool racine) {
      if (stop.IsCancellationRequested) return; FileSystemInfo[] c; try { var i = new DirectoryInfo(d); if (!racine && (i.Attributes & (FileAttributes.ReparsePoint | FileAttributes.Hidden | FileAttributes.System)) != 0) return; c = i.GetFileSystemInfos(); } catch { return; }
      bool libre = racine || string.Equals(d.TrimEnd('\\'), tele.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase) || string.Equals(d, Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), StringComparison.OrdinalIgnoreCase);
      if (!libre && c.Any(x => x is DirectoryInfo ? x.Name == ".git" || x.Name == "node_modules" || x.Name == ".svn" : x.Name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || x.Name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) || x.Name.EndsWith(".sln", StringComparison.OrdinalIgnoreCase))) return;
      foreach (var x in c) try {
        const FileAttributes Nuage = (FileAttributes)0x441000; if ((x.Attributes & (FileAttributes.Hidden | FileAttributes.System | Nuage)) != 0) continue;       // fichiers en ligne seulement : ils ne prennent pas de place
        if (x is FileInfo f) { if ((f.Attributes & FileAttributes.ReparsePoint) == 0 && f.Length > 0 && !Precieux.Contains(f.Extension)) l.Add(f); } else if (!x.Name.StartsWith(".") && !(racine && (x.Name == "AppData" || x.Name == "scoop"))) Marcher(x.FullName, tele, l, stop, false);
      } catch { }
    }
    static DateTime Recent(FileInfo f, bool ouvertures) { var d = f.LastWriteTimeUtc > f.CreationTimeUtc ? f.LastWriteTimeUtc : f.CreationTimeUtc; return ouvertures && f.LastAccessTimeUtc > d ? f.LastAccessTimeUtc : d; }

    public static List<Rayon> Chercher(string racine, string tele, DateTime t, bool ouvertures, CancellationToken stop, Action<string> dire = null) {
      var l = new List<FileInfo>(); dire?.Invoke("Lecture de tes dossiers…"); Marcher(racine, tele, l, stop, true); if (!Dans(tele, racine) && Directory.Exists(tele)) Marcher(tele, tele, l, stop, true);
      var doubles = new Rayon { Titre = "En double", Aide = "Exactement le même fichier existe ailleurs : cet autre est gardé." }; var pris = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
      foreach (var g in l.Where(f => f.Length >= 2 * Mo).GroupBy(f => f.Length).Where(g => g.Count() > 1).OrderByDescending(g => g.Key)) {
        if (stop.IsCancellationRequested) break; dire?.Invoke("Recherche des doubles…"); foreach (var b in g.GroupBy(f => Empreinte(f, false)).Where(b => b.Key != null && b.Count() > 1)) foreach (var m in b.GroupBy(f => Empreinte(f, true)).Where(m => m.Key != null && m.Count() > 1)) {
          var o = m.OrderBy(f => Dans(f.FullName, tele)).ThenBy(f => f.CreationTimeUtc).ThenBy(f => f.FullName.Length).ToList(); pris.Add(o[0].FullName); foreach (var f in o.Skip(1)) { pris.Add(f.FullName); doubles.Fichiers.Add(new Oublie { Chemin = f.FullName, Taille = f.Length, Touche = Recent(f, ouvertures), Garde = o[0].FullName }); } }       // celui qu'on garde n'est proposé nulle part
      }
      var inst = new Rayon { Titre = "Installateurs", Aide = "Ils ont déjà servi, ou leur téléchargement ne s'est jamais fini." }; var vieux = new Rayon { Titre = "Téléchargements oubliés", Aide = "Dans Téléchargements, sans y toucher depuis plus de trois mois." }; var gros = new Rayon { Titre = "Gros fichiers qui dorment", Aide = "Plus de 100 Mo, sans y toucher depuis plus de six mois." };
      foreach (var f in l) { if (pris.Contains(f.FullName)) continue; var r = Recent(f, ouvertures); var j = (t - r).TotalDays; var o = new Oublie { Chemin = f.FullName, Taille = f.Length, Touche = r }; bool te = Dans(f.FullName, tele); if (te && j >= 30 && Installeurs.Contains(f.Extension)) inst.Fichiers.Add(o); else if (te && j >= 90) vieux.Fichiers.Add(o); else if (!te && j >= 180 && f.Length >= 100 * Mo) gros.Fichiers.Add(o); }
      var tous = new List<Rayon> { inst, vieux, gros, doubles }; foreach (var r in tous) r.Fichiers = r.Fichiers.OrderByDescending(f => f.Taille).ToList(); return tous.Where(r => r.Fichiers.Count > 0).ToList();
    }
    /// <summary>L'empreinte des deux bouts, ou du fichier entier. La date d'ouverture est remise : lire pour comparer n'est pas s'en servir.</summary>
    static string Empreinte(FileInfo f, bool entier) {
      try {
        var a = f.LastAccessTimeUtc; string r; using (var s = new FileStream(f.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 20, FileOptions.SequentialScan)) using (var h = SHA256.Create()) { if (entier) r = Convert.ToBase64String(h.ComputeHash(s)); else { var o = new byte[131072]; int n = s.Read(o, 0, 65536); s.Seek(-65536, SeekOrigin.End); n += s.Read(o, n, 65536); r = Convert.ToBase64String(h.ComputeHash(o, 0, n)); } }
        try { File.SetLastAccessTimeUtc(f.FullName, a); } catch { } return r;
      } catch { return null; }
    }
    /// <summary>Encore bon à jeter ? Un double n'est retiré que si celui qu'on garde est toujours là.</summary>
    public static bool Sur(Oublie o) { try { var f = new FileInfo(o.Chemin); return f.Exists && f.Length == o.Taille && (o.Garde == null || File.Exists(o.Garde) && new FileInfo(o.Garde).Length == o.Taille); } catch { return false; } }

    // ---- Programmes jamais ouverts ----
    public static string Rot13(string s) => new string(s.Select(c => c >= 'a' && c <= 'z' ? (char)('a' + (c - 'a' + 13) % 26) : c >= 'A' && c <= 'Z' ? (char)('A' + (c - 'A' + 13) % 26) : c).ToArray());
    /// <summary>Windows note, pour son menu Démarrer, la dernière ouverture de chaque programme par l'utilisateur.</summary>
    public static Dictionary<string, DateTime> Ouvertures() {
      var l = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase); string S(Environment.SpecialFolder f) => Environment.GetFolderPath(f); var ou = new Dictionary<string, string> { ["{6D809377-6AF0-444B-8957-A3773F02200E}"] = Environment.GetEnvironmentVariable("ProgramW6432") ?? S(Environment.SpecialFolder.ProgramFiles), ["{7C5A40EF-A0FB-4BFC-874A-C0F2E0B9FA8E}"] = S(Environment.SpecialFolder.ProgramFilesX86), ["{F38BF404-1D43-42F2-9305-67DE0B28FC23}"] = S(Environment.SpecialFolder.Windows), ["{1AC14E77-02E7-4E5D-B744-2EB1AE5198B7}"] = S(Environment.SpecialFolder.System) };
      try { using (var u = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\UserAssist")) foreach (var g in u?.GetSubKeyNames() ?? new string[0]) using (var k = u.OpenSubKey(g + @"\Count")) foreach (var n in k?.GetValueNames() ?? new string[0]) if (k.GetValue(n) is byte[] b && b.Length >= 68) { long f = BitConverter.ToInt64(b, 60); if (f <= 0) continue; DateTime d; try { d = DateTime.FromFileTimeUtc(f); } catch { continue; } var q = Rot13(n); if (q.Length > 38 && q[0] == '{' && ou.TryGetValue(q.Substring(0, 38).ToUpperInvariant(), out var r)) q = r + q.Substring(38); if (!l.TryGetValue(q, out var a) || d > a) l[q] = d; } } catch (Exception e) { Journal.Note("ouvertures", e); }
      return l;
    }
    static List<Appli> LesApplis() { if (Applis.Toutes.Count > 0) return Applis.Toutes; var l = new List<Appli>(); var t = new Thread(() => { try { l = Applis.DuSysteme(); } catch { } }) { IsBackground = true }; t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join(20000); return l; }
    static string Racine(Installe i) {
      var d = i.Dossier; if (string.IsNullOrWhiteSpace(d) && i.Image.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) try { d = Path.GetDirectoryName(i.Image); } catch { } if (string.IsNullOrWhiteSpace(d)) return null; d = d.Trim('"', ' ').TrimEnd('\\'); var win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
      if (d.Count(c => c == '\\') < 2 || d.StartsWith(win, StringComparison.OrdinalIgnoreCase) || d.IndexOf("Package Cache", StringComparison.OrdinalIgnoreCase) >= 0 || !Directory.Exists(d)) return null; return d;
    }
    /// <summary>Les programmes qui ont une icône à ouvrir, que rien ne lance tout seul, et que l'utilisateur n'a pas ouverts depuis trois mois.</summary>
    public static List<Dormeur> Programmes(DateTime t) {
      var r = new List<Dormeur>(); var applis = LesApplis(); var vus = Ouvertures(); if (vus.Count == 0) return r; var actifs = new List<string>(); foreach (var p in Process.GetProcesses()) using (p) { var c = Natif.CheminProcessus((uint)p.Id); if (c != "") actifs.Add(c); } try { actifs.AddRange(Demarrage.Lister().Where(x => x.Actif).Select(x => x.Exe ?? "")); } catch { }
      foreach (var i in Installe.Lister()) {
        var d = Racine(i); if (d == null || i.Nom.IndexOf("WebView2", StringComparison.OrdinalIgnoreCase) >= 0 || i.Nom.IndexOf("Limpide", StringComparison.OrdinalIgnoreCase) >= 0 || i.Nom == "Microsoft Edge") continue; var a = applis.Where(x => Dans(x.Cible, d)).ToList(); if (a.Count == 0 || actifs.Any(x => Dans(x, d))) continue;
        var q = vus.Where(v => Dans(v.Key, d) || a.Any(x => x.Id.Equals(v.Key, StringComparison.OrdinalIgnoreCase)) || v.Key.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) && a.Any(x => Applis.Simplifier(Path.GetFileNameWithoutExtension(v.Key.Substring(v.Key.LastIndexOf('\\') + 1))) == Applis.Simplifier(x.Nom))).Select(v => (DateTime?)v.Value).Max();
        DateTime pose; try { pose = Directory.GetCreationTimeUtc(d); } catch { continue; } if ((t - (q ?? pose)).TotalDays < 90 || (t - pose).TotalDays < 30) continue; r.Add(new Dormeur { Qui = i, Vu = q, Poids = i.Poids > 0 ? i.Poids : Nettoyage.Parcourir(d, TimeSpan.Zero, false) });
      }
      return r.OrderByDescending(x => x.Poids).ToList();
    }

    // ---- La page ----
    static readonly System.Globalization.CultureInfo Fr = new System.Globalization.CultureInfo("fr-FR");
    /// <summary>Les dossiers portent leur nom anglais sur le disque : on montre celui que l'Explorateur affiche.</summary>
    static string Joli(string p) { if (!Dans(p + "\\", Profil) || p.Length <= Profil.Length) return p; var m = p.Substring(Profil.Length + 1).Split('\\'); var n = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["Downloads"] = "Téléchargements", ["Pictures"] = "Images", ["Videos"] = "Vidéos", ["Music"] = "Musique", ["Desktop"] = "Bureau" }; if (n.TryGetValue(m[0], out var j)) m[0] = j; return string.Join(" › ", m); }
    public static string Quand(DateTime utc) { var d = utc.ToLocalTime(); return d.ToString("MMMM yyyy", Fr); }
    public static void Page(StackPanel s, Func<Window> fen) {
      StackPanel tete = new StackPanel(), sans = new StackPanel(), place = new StackPanel(); s.Children.Add(tete); s.Children.Add(sans); s.Children.Add(place); Action remesurer = null;
      void Jauge() { tete.Children.Clear(); try { var d = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory)); double p = 1 - (double)d.AvailableFreeSpace / d.TotalSize; var x = new StackPanel(); var t = UI.Texte(Nettoyage.Lisible(d.AvailableFreeSpace) + " libres", 22, "Texte", true); t.FontFamily = UI.Titres; x.Children.Add(t); x.Children.Add(UI.Texte("sur " + Nettoyage.Lisible(d.TotalSize) + ", disque " + d.Name.TrimEnd('\\'), 12.5, "Gris")); var j = new Grid { Height = 10, Margin = new Thickness(0, 12, 0, 2) }; var f = new Rainure { CornerRadius = new CornerRadius(5) }; f.SetResourceReference(Border.BackgroundProperty, "Eteint"); j.Children.Add(f); var k = new Grid(); k.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(p, GridUnitType.Star) }); k.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - p, GridUnitType.Star) }); var b = new Jonc { CornerRadius = new CornerRadius(4), Margin = new Thickness(1) }; if (p > .9) b.Background = new SolidColorBrush(Color.FromRgb(0xF0, 0x46, 0x3C)); else b.SetResourceReference(Border.BackgroundProperty, "Accent"); k.Children.Add(b); j.Children.Add(k); x.Children.Add(j); tete.Children.Add(UI.Carte(x, 16)); } catch { } }
      Jauge();
      // 1. Sans risque
      sans.Children.Add(Atelier.Rubrique("Sans risque")); var aide = UI.Texte("Windows et tes programmes recréent ces fichiers si besoin.", 12.5, "Gris"); aide.Margin = new Thickness(2, -4, 0, 9); sans.Children.Add(aide); var liste = new ContentControl { Focusable = false }; var total = UI.Texte("Calcul en cours…", 15, "Texte", true); Button go = null; List<Poste> postes = null;
      void Somme() { var t = postes.Where(p => p.Coche).Sum(p => p.Taille); total.Text = Nettoyage.Lisible(t) + " à libérer"; go.IsEnabled = t > 0; }
      async Task Analyser(string fini) {
        go.IsEnabled = false; postes = await Task.Run(() => { var l = Nettoyage.Postes(); Parallel.ForEach(l.Where(p => !p.Corbeille), new ParallelOptions { MaxDegreeOfParallelism = 3 }, Nettoyage.Mesurer); foreach (var p in l.Where(p => p.Corbeille)) Nettoyage.Mesurer(p); return l.Where(p => p.Taille > 0 || p.Corbeille || p.Titre == "Fichiers temporaires").ToList(); });
        liste.Content = UI.Groupe(postes.Select(p => { var x = new StackPanel { Orientation = Orientation.Horizontal }; var ta = UI.Texte(Nettoyage.Lisible(p.Taille), 13.5, "Gris"); ta.Margin = new Thickness(0, 0, 14, 0); x.Children.Add(ta); var i = UI.Inter(p.Coche, v => { p.Coche = v; Somme(); }, p.Titre); i.IsEnabled = p.Bloque == null; x.Children.Add(i); return (UIElement)UI.Ligne(null, p.Titre, p.Bloque ?? p.Detail, x); })); Somme(); if (fini != null) { total.Text = fini; Jauge(); }
      }
      go = UI.Bouton("Nettoyer", async () => {
        if (postes.Any(p => p.Corbeille && p.Coche && p.Taille > 0) && MessageBox.Show(fen(), "La corbeille sera vidée définitivement. Continuer ?", "Limpide", MessageBoxButton.OKCancel, MessageBoxImage.Warning, MessageBoxResult.Cancel) != MessageBoxResult.OK) return;
        go.IsEnabled = false; total.Text = "Nettoyage…"; var choisis = postes.Where(p => p.Coche).ToList(); long n = await Task.Run(() => choisis.Sum(p => Nettoyage.Nettoyer(p))); await Analyser(Nettoyage.Lisible(n) + " libérés");
      }, "Principal"); sans.Children.Add(liste); var bas = new DockPanel { Margin = new Thickness(4, 14, 0, 0) }; DockPanel.SetDock(go, Dock.Right); bas.Children.Add(go); bas.Children.Add(total); sans.Children.Add(bas); remesurer = () => _ = Analyser(null); remesurer();
      // 2. Ce qui ne sert plus
      place.Children.Add(Atelier.Rubrique("Ce qui ne te sert plus", 26)); var res = new StackPanel(); var dit = UI.Texte("Vieux installateurs, téléchargements oubliés, gros fichiers qui dorment, doubles, et programmes que tu n'ouvres jamais. Rien n'est coché d'avance, et les fichiers vont à la corbeille : tu peux les reprendre.", 13, "Gris"); dit.LineHeight = 19; var arret = new CancellationTokenSource(); s.Unloaded += (o, e) => arret.Cancel(); Button ch = null;
      ch = UI.Bouton("Chercher", async () => {
        ch.IsEnabled = false; res.Children.Clear(); arret = new CancellationTokenSource(); bool ouv = NoteLesOuvertures; var t = DateTime.UtcNow; void Dire(string x) => dit.Dispatcher.BeginInvoke(new Action(() => { if (!ch.IsEnabled) dit.Text = x; })); var jeton = arret.Token; List<Rayon> r = null; List<Dormeur> pg = null;
        try { var a = Task.Run(() => Chercher(Profil, Telechargements, t, ouv, jeton, Dire)); var b = Task.Run(() => Programmes(t)); r = await a; pg = await b; } catch (Exception e) { Journal.Note("ménage", e); }
        ch.IsEnabled = true; ch.Content = "Chercher encore"; if (jeton.IsCancellationRequested || r == null) return; Montrer(r, pg ?? new List<Dormeur>(), ouv);
      }, "Principal"); ch.VerticalAlignment = VerticalAlignment.Center; var ca = new DockPanel(); DockPanel.SetDock(ch, Dock.Right); ch.Margin = new Thickness(16, 0, 0, 0); ca.Children.Add(ch); ca.Children.Add(dit); place.Children.Add(UI.Carte(ca, 15)); place.Children.Add(res);
      void Montrer(List<Rayon> r, List<Dormeur> pg, bool ouv) {
        long tt = r.Sum(x => x.Fichiers.Sum(f => f.Taille)); dit.Text = r.Count + pg.Count == 0 ? "Rien trouvé. Ton dossier est déjà propre." : (r.Count > 0 ? Nettoyage.Lisible(tt) + " de fichiers à regarder. " : "") + (pg.Count > 0 ? pg.Count + (pg.Count > 1 ? " programmes peu utilisés. " : " programme peu utilisé. ") : "") + "Coche seulement ce que tu reconnais." + (ouv ? "" : " Windows ne note pas les ouvertures sur ce PC : les dates sont celles de la dernière modification."); var choix = UI.Texte("", 15, "Texte", true); Button jeter = null; var coches = new List<(CheckBox c, Oublie f)>();
        void Compter() { var l = r.SelectMany(x => x.Fichiers).Where(f => f.Coche).ToList(); choix.Text = l.Count == 0 ? "Rien de coché" : Nettoyage.Lisible(l.Sum(f => f.Taille)) + " dans " + l.Count + (l.Count > 1 ? " fichiers" : " fichier"); if (jeter != null) jeter.IsEnabled = l.Count > 0; }
        foreach (var ra in r) {
          var h = new DockPanel { Margin = new Thickness(2, 20, 0, 8) }; var tout = UI.Bouton("Tout cocher", () => { bool v = ra.Fichiers.Any(f => !f.Coche); foreach (var f in ra.Fichiers) f.Coche = v; foreach (var (c, f) in coches.Where(x => ra.Fichiers.Contains(x.f))) UI.Fixer(c, v); Compter(); }, "Second"); tout.Height = 30; System.Windows.Automation.AutomationProperties.SetName(tout, "Tout cocher : " + ra.Titre); DockPanel.SetDock(tout, Dock.Right); h.Children.Add(tout); var n = new StackPanel(); n.Children.Add(UI.Texte(ra.Titre + ", " + Nettoyage.Lisible(ra.Fichiers.Sum(f => f.Taille)), 14, "Texte", true)); n.Children.Add(UI.Texte(ra.Aide, 12.5, "Gris")); h.Children.Add(n); res.Children.Add(h); var boite = new ContentControl { Focusable = false }; res.Children.Add(boite); int combien = 8;
          void Remplir() { coches.RemoveAll(x => ra.Fichiers.Contains(x.f)); var l = ra.Fichiers.Take(combien).Select(f => { var d = new StackPanel { Orientation = Orientation.Horizontal }; var ta = UI.Texte(Nettoyage.Lisible(f.Taille), 13.5, "Texte", true); ta.Margin = new Thickness(0, 0, 10, 0); d.Children.Add(ta); var v = UI.Bouton(UI.Icone("loupe", 14), () => { try { Process.Start("explorer.exe", "/select,\"" + f.Chemin + "\""); } catch { } }); v.Width = v.Height = 30; v.Padding = new Thickness(0); v.ToolTip = "Le voir dans son dossier"; v.Margin = new Thickness(0, 0, 8, 0); System.Windows.Automation.AutomationProperties.SetName(v, "Voir " + f.Nom); d.Children.Add(v); var c = UI.Inter(f.Coche, x => { f.Coche = x; Compter(); }, f.Nom); coches.Add((c, f)); d.Children.Add(c); var dos = Path.GetDirectoryName(f.Chemin); dos = Joli(dos); return (UIElement)UI.Ligne(null, f.Nom, f.Garde != null ? "Gardé : " + Joli(f.Garde) + "\nEn trop : " + Joli(f.Chemin) : dos + " · " + (ouv ? "pas ouvert depuis " : "pas modifié depuis ") + Quand(f.Touche) + (f.Chemin.IndexOf("\\OneDrive", StringComparison.OrdinalIgnoreCase) > 0 ? " · il partira aussi de OneDrive" : ""), d); }).ToList(); if (ra.Fichiers.Count > combien) { var p = UI.Bouton("Voir " + Math.Min(40, ra.Fichiers.Count - combien) + " de plus, sur " + ra.Fichiers.Count, () => { combien += 40; Remplir(); }); p.HorizontalAlignment = HorizontalAlignment.Left; l.Add(p); } boite.Content = UI.Groupe(l); } Remplir();
        }
        if (r.Count > 0) { jeter = UI.Bouton("Mettre à la corbeille", async () => { var l = r.SelectMany(x => x.Fichiers).Where(f => f.Coche).ToList(); var bons = l.Where(Sur).ToList(); if (bons.Count == 0) return; jeter.IsEnabled = false; choix.Text = "En cours…"; bool ok = await Disque.Faire(Disque.Acte.Jeter, bons.Select(f => f.Chemin).ToList(), null, new System.Windows.Interop.WindowInteropHelper(fen()).Handle); foreach (var x in r) x.Fichiers.RemoveAll(f => !File.Exists(f.Chemin)); var reste = r.Where(x => x.Fichiers.Count > 0).ToList(); res.Children.Clear(); Montrer(reste, pg, ouv); dit.Text = ok ? "C'est dans la corbeille. La place revient quand tu la vides, en haut de cette page." : "Tout n'a pas pu être déplacé : un fichier est peut-être ouvert."; remesurer(); }, "Principal"); var b = new DockPanel { Margin = new Thickness(4, 16, 0, 0) }; DockPanel.SetDock(jeter, Dock.Right); b.Children.Add(jeter); b.Children.Add(choix); res.Children.Add(b); Compter(); }
        if (pg.Count > 0) { res.Children.Add(Atelier.Rubrique("Programmes que tu n'ouvres pas", 24)); res.Children.Add(UI.Groupe(pg.Take(20).Select(p => { var i = new Image { Width = 28, Height = 28 }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); if (p.Qui.Image.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && File.Exists(p.Qui.Image)) Applis.Icone(p.Qui.Image, x => i.Source = x); var b = UI.Bouton("Désinstaller", () => { if (MessageBox.Show(fen(), "Désinstaller « " + p.Qui.Nom + " » ?", "Limpide", MessageBoxButton.OKCancel, MessageBoxImage.Question, MessageBoxResult.Cancel) != MessageBoxResult.OK) return; try { p.Qui.Enlever(); } catch (System.ComponentModel.Win32Exception e) { if (e.NativeErrorCode != 1223) MessageBox.Show(fen(), "Son désinstalleur ne s'ouvre pas : " + e.Message, "Limpide"); } }, "Second"); System.Windows.Automation.AutomationProperties.SetName(b, "Désinstaller " + p.Qui.Nom); return (UIElement)UI.Ligne(i, p.Qui.Nom, (p.Poids > 0 ? Nettoyage.Lisible(p.Poids) + " · " : "") + (p.Vu is DateTime v ? "pas ouvert depuis " + Quand(v) : "aucune ouverture retrouvée"), b); }))); }
      }
      // 3. Encore plus
      s.Children.Add(Atelier.Rubrique("Pour aller plus loin", 26)); s.Children.Add(UI.Groupe(Avance.Outils.Where(o => o.Titre.Contains("anciennes mises à jour") || o.Titre.Contains("Nettoyage de disque")).Select(o => (UIElement)UI.Ligne(null, o.Titre, o.Detail, UI.Bouton(o.Bouton, () => Avance.Ouvrir(o), "Second"))).Concat(new UIElement[] { UI.Ligne(null, "Nettoyage automatique de Windows", "Il vide tout seul les fichiers temporaires et la corbeille, quand tu veux.", UI.Bouton("Régler", () => Applis.Lancer("ms-settings:storagepolicies"), "Second")) })));
    }
  }

  /// <summary>Les réglages conseillés, d'un coup. Chacun garde sa valeur d'origine et se remet.</summary>
  static class Optimiser {
    static readonly string[] Sur = { "edge", "widgets", "partage", "donnees", "inventaire", "services" };
    static bool Utile(Reglage r) => r.Titre.Contains("publici") || r.Titre.Contains("jeux") || r.Titre.Contains("Menus instantanés");
    public static (List<Reglage> ici, List<ReglagePC> pc) Reste() => (Reglage.Tous.Where(r => Utile(r) && !r.Actif).ToList(), Avance.Tous.Where(r => Sur.Contains(r.Id) && !r.Actif).ToList());
    public static UIElement Carte(Func<Window> fen, Action refaire) {
      var (ici, pc) = Reste(); int n = ici.Count + pc.Count; Button b = null; b = UI.Bouton("Tout optimiser", async () => {
        var l = ici.Select(r => r.Titre).Concat(pc.Select(r => r.Titre)).ToList(); if (MessageBox.Show(fen(), "Limpide va faire ceci :\n\n• " + string.Join("\n• ", l) + "\n\nTout peut se remettre comme avant, dans « Améliorer Windows »." + (pc.Count > 0 ? " Windows va demander ton autorisation." : ""), "Tout optimiser", MessageBoxButton.OKCancel, MessageBoxImage.None, MessageBoxResult.OK) != MessageBoxResult.OK) return;
        b.IsEnabled = false; bool ok = true; foreach (var r in ici) try { r.Mettre(true); ok &= r.Actif; } catch (Exception e) { Journal.Note(r.Titre, e); ok = false; } if (pc.Count > 0) ok &= await Avance.Demander(string.Join(",", pc.Select(r => r.Id + "=1"))); refaire(); MessageBox.Show(fen(), ok ? "C'est fait. Redémarre le PC pour sentir la différence." : "Tout n'a pas été appliqué : la demande a été refusée, ou Windows bloque un réglage sur ce PC.", "Tout optimiser");
      }, "Principal"); var i = UI.Icone(n == 0 ? "bouclier" : "plume", 26); return UI.Carte(UI.Ligne(i, n == 0 ? "Ce PC est bien réglé" : n == 1 ? "1 réglage conseillé" : n + " réglages conseillés", n == 0 ? "Moins de pubs, de pistage et de programmes cachés : tout est fait." : "Moins de pubs, de pistage et de programmes cachés. Tout se remet comme avant.", n == 0 ? null : b), 16);
    }
  }
}
