using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Limpide {
  [DataContract] class PlanSauvegarde { [DataMember] public string Disque; [DataMember] public List<string> Dossiers; [DataMember] public bool Auto; [DataMember] public int Heures = 24; [DataMember] public DateTime? Derniere; [DataMember] public string Resume; }

  /// <summary>
  /// Une copie simple, lisible sans Limpide : « Actuel » est le miroir des dossiers, « Versions » garde ce qui a été remplacé ou effacé, par date.
  /// Un fichier n'est jamais effacé du disque de sauvegarde, sauf les versions les plus anciennes quand la place manque.
  /// </summary>
  static class Copies {
    static string Chemin => Path.Combine(Config.Dossier, "sauvegarde.json"); static PlanSauvegarde plan; static DataContractJsonSerializer S => new DataContractJsonSerializer(typeof(PlanSauvegarde), new DataContractJsonSerializerSettings { DateTimeFormat = new DateTimeFormat("yyyy-MM-dd'T'HH:mm:ss") });
    public static string[] Possibles => new[] { Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.MyPictures, Environment.SpecialFolder.MyVideos, Environment.SpecialFolder.MyMusic }.Select(Environment.GetFolderPath).Where(p => p != "" && Directory.Exists(p)).ToArray();
    public static PlanSauvegarde Plan { get { if (plan != null) return plan; try { using (var f = File.OpenRead(Chemin)) plan = (PlanSauvegarde)S.ReadObject(f); } catch { } if (plan == null) plan = new PlanSauvegarde(); if (plan.Dossiers == null) plan.Dossiers = Possibles.Take(3).ToList(); if (plan.Heures < 1) plan.Heures = 24; return plan; } }
    public static void Ecrire() { Directory.CreateDirectory(Config.Dossier); var n = Chemin + ".neuf"; using (var f = File.Create(n)) S.WriteObject(f, Plan); if (File.Exists(Chemin)) File.Replace(n, Chemin, null); else File.Move(n, Chemin); }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool GetVolumeInformation(string r, StringBuilder n, int tn, out uint serie, out uint a, out uint b, StringBuilder f, int tf);
    /// <summary>Un disque est reconnu par son numéro : sa lettre peut changer d'une fois sur l'autre.</summary>
    public static string Serie(string racine) => GetVolumeInformation(racine, null, 0, out var s, out _, out _, null, 0) ? s.ToString("X8") : null;
    public static List<(string racine, string nom, string id)> Disques() { var l = new List<(string, string, string)>(); var w = Path.GetPathRoot(Environment.SystemDirectory); foreach (var d in DriveInfo.GetDrives()) try { if (d.DriveType != DriveType.Fixed && d.DriveType != DriveType.Removable || !d.IsReady || string.Equals(d.Name, w, StringComparison.OrdinalIgnoreCase)) continue; l.Add((d.Name, (d.VolumeLabel == "" ? "Disque" : d.VolumeLabel) + " (" + d.Name.TrimEnd('\\') + "), " + Nettoyage.Lisible(d.AvailableFreeSpace) + " libres", Serie(d.Name))); } catch { } return l; }
    public static string Racine() { if (Plan.Disque == null) return null; var d = Disques().FirstOrDefault(x => x.id == Plan.Disque); return d.racine == null ? null : Dans(d.racine); }
    public static string Dans(string disque) => Path.Combine(disque, "Sauvegarde Limpide", Environment.MachineName);

    public sealed class Bilan { public int Copies, Versions, Erreurs, Vus; public long Octets; public string Premiere; public bool Arret, Plein; }
    static string Long(string p) => p.StartsWith(@"\\") ? p : @"\\?\" + p;
    /// <summary>Le nom du dossier dans la sauvegarde. Deux dossiers du même nom ne se mélangent pas.</summary>
    public static Dictionary<string, string> Noms(IEnumerable<string> d) { var r = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); foreach (var x in d) { var n = Path.GetFileName(x.TrimEnd('\\')); if (string.IsNullOrEmpty(n)) n = "Disque " + x[0]; var m = n; for (int i = 2; r.Values.Contains(m, StringComparer.OrdinalIgnoreCase); i++) m = n + " " + i; r[x] = m; } return r; }
    public static Bilan Faire(IList<string> dossiers, string racine, DateTime quand, CancellationToken stop, Action<Bilan, string> dire = null) {
      var b = new Bilan(); var actuel = Path.Combine(racine, "Actuel"); var version = Path.Combine(racine, "Versions", quand.ToString("yyyy-MM-dd HH'h'mm")); Directory.CreateDirectory(actuel); var noms = Noms(dossiers); void Mal(string p, Exception e) { b.Erreurs++; if (b.Premiere == null) b.Premiere = Path.GetFileName(p) + " : " + e.Message; }
      void Ranger(string rel, bool dossier) { var a = Path.Combine(actuel, rel); var v = Path.Combine(version, rel); Directory.CreateDirectory(Long(Path.GetDirectoryName(v))); if (dossier) Directory.Move(Long(a), Long(v)); else File.Move(Long(a), Long(v)); b.Versions++; }
      void Un(string src, string rel) {
        if (stop.IsCancellationRequested || b.Plein) { b.Arret = true; return; } List<Element> ici; try { ici = Disque.Lister(src, true); } catch (Exception e) { Mal(src, e); return; }       // un dossier illisible n'est pas un dossier vide : on ne touche pas à sa copie
        var dst = Path.Combine(actuel, rel); var la = new Dictionary<string, Element>(StringComparer.OrdinalIgnoreCase); if (Directory.Exists(Long(dst))) foreach (var e in Disque.Lister(dst, true)) la[e.Nom] = e; else Directory.CreateDirectory(Long(dst)); var restes = new HashSet<string>(la.Keys, StringComparer.OrdinalIgnoreCase);
        foreach (var e in ici) {
          if (stop.IsCancellationRequested || b.Plein) { b.Arret = true; return; } restes.Remove(e.Nom); var s = Path.Combine(src, e.Nom); var r = Path.Combine(rel, e.Nom); la.TryGetValue(e.Nom, out var y);
          if (e.Dossier) { if ((e.Attributs & 0x400) != 0 && !e.EnLigne) continue; try { if (y != null && !y.Dossier) Ranger(r, false); } catch (Exception x) { Mal(s, x); continue; } Un(s, r); continue; }
          b.Vus++; if (e.EnLigne || e.Nom.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase) || e.Nom.Equals("Thumbs.db", StringComparison.OrdinalIgnoreCase) || e.Nom.StartsWith("~$")) continue; if (b.Vus % 200 == 0) dire?.Invoke(b, e.Nom); if (y != null && !y.Dossier && y.Taille == e.Taille && Math.Abs(y.Date - e.Date) <= 20000000) continue;       // FAT arrondit à deux secondes
          var cible = Path.Combine(dst, e.Nom); var tmp = cible + ".limpide-neuf"; try { if (!Place(racine, e.Taille, version)) { b.Plein = true; b.Arret = true; return; } File.Copy(Long(s), Long(tmp), true); File.SetAttributes(Long(tmp), FileAttributes.Normal); File.SetLastWriteTimeUtc(Long(tmp), DateTime.FromFileTimeUtc(e.Date)); if (y != null) Ranger(r, y.Dossier); File.Move(Long(tmp), Long(cible)); b.Copies++; b.Octets += e.Taille; dire?.Invoke(b, e.Nom); } catch (Exception x) { try { File.Delete(Long(tmp)); } catch { } Mal(s, x); if (!Directory.Exists(racine)) { b.Arret = true; return; } }
        }
        foreach (var n in restes) { if (n.EndsWith(".limpide-neuf")) { try { File.Delete(Long(Path.Combine(dst, n))); } catch { } continue; } try { Ranger(Path.Combine(rel, n), la[n].Dossier); } catch (Exception x) { Mal(n, x); } }
      }
      foreach (var d in dossiers) { if (!Directory.Exists(d)) { b.Erreurs++; b.Premiere = b.Premiere ?? Path.GetFileName(d) + " est introuvable"; continue; } Un(d, noms[d]); if (b.Arret) break; } return b;
    }
    /// <summary>De la place pour ce fichier, en retirant s'il le faut les versions les plus anciennes, jamais celle en cours.</summary>
    static bool Place(string racine, long taille, string version) { var d = new DriveInfo(Path.GetPathRoot(racine)); long faut = taille + (100L << 20); while (d.AvailableFreeSpace < faut) { var v = Path.Combine(racine, "Versions"); var plus = Directory.Exists(v) ? Directory.GetDirectories(v).Where(x => !string.Equals(x, version, StringComparison.OrdinalIgnoreCase)).OrderBy(x => Path.GetFileName(x), StringComparer.Ordinal).FirstOrDefault() : null; if (plus == null) return false; Directory.Delete(Long(plus), true); } return true; }

    /// <summary>Toutes les versions des fichiers dont le nom contient ces mots : l'actuelle, puis les anciennes.</summary>
    public static List<(string chemin, string rel, DateTime? remplace)> Retrouver(string racine, string mots, CancellationToken stop) {
      var l = new List<(string, string, DateTime?)>(); void Un(string r, DateTime? q) { if (!Directory.Exists(r)) return; foreach (var e in Disque.Chercher(r, mots, true, stop, 400)) if (!e.Dossier) l.Add((Path.Combine(r, e.Nom), e.Nom, q)); } Un(Path.Combine(racine, "Actuel"), null); var v = Path.Combine(racine, "Versions"); if (Directory.Exists(v)) foreach (var d in Directory.GetDirectories(v).OrderByDescending(x => x, StringComparer.Ordinal)) { if (stop.IsCancellationRequested || l.Count > 800) break; if (DateTime.TryParseExact(Path.GetFileName(d), "yyyy-MM-dd HH'h'mm", null, System.Globalization.DateTimeStyles.None, out var q)) Un(d, q); } return l;
    }
    /// <summary>Remet une version à côté de l'original, sans rien écraser.</summary>
    public static string Reprendre(string source, string rel, IList<string> dossiers, DateTime date) { var c = rel.Split('\\'); var d = Noms(dossiers).FirstOrDefault(x => string.Equals(x.Value, c[0], StringComparison.OrdinalIgnoreCase)).Key; if (d == null) throw new InvalidOperationException("Son dossier d'origine n'est plus dans la sauvegarde."); var la = Path.GetDirectoryName(Path.Combine(new[] { d }.Concat(c.Skip(1)).ToArray())); Directory.CreateDirectory(Long(la)); var n = c.Last(); var p = Path.Combine(la, n); if (File.Exists(Long(p))) p = Disque.Libre(la, Path.GetFileNameWithoutExtension(n) + " (version du " + date.ToString("d MMM yyyy HH'h'mm", new System.Globalization.CultureInfo("fr-FR")) + ")", Path.GetExtension(n)); File.Copy(Long(source), Long(p), false); return p; }

    // ---- En silence ----
    static DispatcherTimer veille; public static bool EnCours; public static event Action Change;
    public static void Veiller(bool oui) { if (!oui) { veille?.Stop(); veille = null; return; } if (veille != null) return; veille = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMinutes(5) }; veille.Tick += (s, e) => { veille.Interval = TimeSpan.FromMinutes(30); if (Plan.Auto && !EnCours && (Plan.Derniere == null || (DateTime.Now - Plan.Derniere.Value).TotalHours >= Plan.Heures) && Racine() != null) _ = Lancer(CancellationToken.None, null); }; veille.Start(); }
    public static async Task<Bilan> Lancer(CancellationToken stop, Action<Bilan, string> dire) {
      if (EnCours) return null; var r = Racine(); if (r == null) return null; EnCours = true; Change?.Invoke(); var d = Plan.Dossiers.ToList(); var t = new TaskCompletionSource<Bilan>(); new Thread(() => { try { Fond(true); t.SetResult(Faire(d, r, DateTime.Now, stop, dire)); } catch (Exception e) { t.SetException(e); } }) { IsBackground = true, Priority = ThreadPriority.Lowest }.Start();
      try { var b = await t.Task; Plan.Resume = b.Plein ? "Le disque est plein" : (b.Copies == 0 ? "Rien de nouveau" : b.Copies + (b.Copies > 1 ? " fichiers copiés, " : " fichier copié, ") + Nettoyage.Lisible(b.Octets)) + (b.Erreurs > 0 ? " · " + b.Erreurs + (b.Erreurs > 1 ? " fichiers non copiés" : " fichier non copié") + " (" + b.Premiere + ")" : "") + (b.Arret ? " · arrêtée avant la fin" : ""); if (!b.Arret) Plan.Derniere = DateTime.Now; Ecrire(); return b; } catch (Exception e) { Journal.Note("sauvegarde", e); Plan.Resume = "Elle n'a pas marché : " + e.Message; return null; } finally { EnCours = false; Change?.Invoke(); }
    }
    [DllImport("kernel32.dll")] static extern bool SetThreadPriority(IntPtr h, int p); [DllImport("kernel32.dll")] static extern IntPtr GetCurrentThread();
    static void Fond(bool oui) { try { SetThreadPriority(GetCurrentThread(), oui ? 0x10000 : 0x20000); } catch { } }       // le disque aussi passe après le reste
  }

  sealed class Sauvegarde : Atelier {
    readonly StackPanel s = new StackPanel { Margin = new Thickness(26, 12, 26, 26), MaxWidth = 720 }; CancellationTokenSource stop; TextBlock etat; CancellationTokenSource quete; readonly DispatcherTimer attente = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
    public Sauvegarde(string quoi) : base("Sauvegarde", 780, 700) { Corps(new ScrollViewer { Content = s, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }); void Ch() => Dispatcher.BeginInvoke(new Action(Dessiner)); Copies.Change += Ch; Activated += (x, e) => { if (Copies.Plan.Disque == null || disques != string.Join("|", Copies.Disques().Select(d => d.id))) Dessiner(); }; Closed += (x, e) => { Copies.Change -= Ch; stop?.Cancel(); quete?.Cancel(); attente.Stop(); }; Dessiner(); Copies.Veiller(true); }
    string disques; static string Nom(string d) { foreach (var (f, n) in new[] { (Environment.SpecialFolder.MyDocuments, "Documents"), (Environment.SpecialFolder.DesktopDirectory, "Bureau"), (Environment.SpecialFolder.MyPictures, "Images"), (Environment.SpecialFolder.MyVideos, "Vidéos"), (Environment.SpecialFolder.MyMusic, "Musique") }) if (string.Equals(Environment.GetFolderPath(f), d, StringComparison.OrdinalIgnoreCase)) return n; return Path.GetFileName(d.TrimEnd('\\')); }
    void Dessiner() {
      var p = Copies.Plan; s.Children.Clear(); var l = Copies.Disques(); disques = string.Join("|", l.Select(d => d.id)); bool la = l.Any(d => d.id == p.Disque); etat = UI.Texte(Copies.EnCours ? "Sauvegarde en cours…" : p.Disque == null ? "Choisis un disque" : !la ? "Branche le disque de sauvegarde" : p.Derniere is DateTime t ? Agenda.Jour(t) + " à " + t.ToString("HH:mm") : "Pas encore faite", 18, "Texte", true); detail = UI.Texte(Copies.EnCours ? "" : p.Resume ?? "Tes fichiers sont copiés tels quels sur un autre disque. Les versions remplacées ou effacées restent, rangées par date.", 12.5, "Gris"); detail.Margin = new Thickness(0, 3, 0, 0);
      var h = new DockPanel(); var b = Copies.EnCours ? UI.Bouton("Arrêter", () => stop?.Cancel(), "Second") : UI.Bouton("Sauvegarder", Lancer, "Principal"); b.IsEnabled = la || Copies.EnCours; b.VerticalAlignment = VerticalAlignment.Center; b.Margin = new Thickness(16, 0, 0, 0); DockPanel.SetDock(b, Dock.Right); h.Children.Add(b); var g = new StackPanel(); g.Children.Add(etat); g.Children.Add(detail); h.Children.Add(g); s.Children.Add(UI.Carte(h, 20)); if (Copies.EnCours) return;
      s.Children.Add(Rubrique("Disque")); if (l.Count == 0) s.Children.Add(UI.Texte("Aucun autre disque. Branche un disque dur externe ou une clé USB.", 13, "Gris")); else s.Children.Add(UI.Groupe(l.Select(d => (UIElement)UI.Ligne(UI.Icone("disque", 20), d.nom, null, d.id == p.Disque ? UI.Texte("Choisi", 13, "Gris") : (UIElement)UI.Bouton("Choisir", () => { p.Disque = d.id; Copies.Ecrire(); Dessiner(); }, "Second"))).ToArray()));
      s.Children.Add(Rubrique("Dossiers")); var ds = Copies.Possibles.Concat(p.Dossiers).Distinct(StringComparer.OrdinalIgnoreCase); s.Children.Add(UI.Groupe(ds.Select(d => (UIElement)UI.Ligne(UI.Icone("dossier", 20), Nom(d), d, UI.Inter(p.Dossiers.Contains(d, StringComparer.OrdinalIgnoreCase), v => { p.Dossiers.RemoveAll(x => string.Equals(x, d, StringComparison.OrdinalIgnoreCase)); if (v) p.Dossiers.Add(d); Copies.Ecrire(); }, Nom(d)))).ToArray())); var aj = UI.Bouton("Ajouter un dossier…", Ajouter, "Second"); aj.HorizontalAlignment = HorizontalAlignment.Left; aj.Margin = new Thickness(0, 10, 0, 0); s.Children.Add(aj);
      s.Children.Add(Rubrique("Automatique")); s.Children.Add(UI.Groupe(new UIElement[] { UI.Ligne(UI.Icone("sauvegarde", 20), "Tous les jours, quand le disque est branché", Programme.Seul == null ? "En silence, avec le bureau Limpide actif." : "Pendant que Sauvegarde est ouverte. Avec Limpide, c'est toujours.", UI.Inter(p.Auto, v => { p.Auto = v; Copies.Ecrire(); }, "Sauvegarde automatique")) }));
      if (!la) return; s.Children.Add(Rubrique("Retrouver un fichier")); var q = Champ("Un mot de son nom", out var cadre, 38); s.Children.Add(cadre); var r = new StackPanel { Margin = new Thickness(0, 10, 0, 0) }; s.Children.Add(r); attente.Stop(); q.TextChanged += (o, e) => { attente.Stop(); attente.Tag = new Action(() => Chercher(q.Text.Trim(), r)); attente.Start(); }; attente.Tick -= Tic; attente.Tick += Tic;
      var ou = UI.Bouton("Ouvrir la sauvegarde", () => { var x = Copies.Racine(); if (x != null && Directory.Exists(x)) Applis.Lancer(x); }, "Second"); ou.HorizontalAlignment = HorizontalAlignment.Left; ou.Margin = new Thickness(0, 10, 0, 0); s.Children.Add(ou);
    }
    TextBlock detail; void Tic(object o, EventArgs e) { attente.Stop(); ((Action)attente.Tag)(); }
    async void Lancer() { stop = new CancellationTokenSource(); var dit = DateTime.MinValue; await Copies.Lancer(stop.Token, (b, n) => { if ((DateTime.UtcNow - dit).TotalMilliseconds < 200) return; dit = DateTime.UtcNow; var t = b.Vus + " fichiers vus, " + b.Copies + " copiés (" + Nettoyage.Lisible(b.Octets) + ")"; Dispatcher.BeginInvoke(new Action(() => { if (Copies.EnCours) detail.Text = t; })); }); }
    void Ajouter() { using (var d = new Dossiers()) { var x = d.Choisir(this); if (x != null && !Copies.Plan.Dossiers.Contains(x, StringComparer.OrdinalIgnoreCase)) { if (string.Equals(x, Path.GetPathRoot(x), StringComparison.OrdinalIgnoreCase)) { MessageBox.Show(this, "Choisis un dossier, pas un disque entier.", "Sauvegarde"); return; } var r = Copies.Racine(); if (r != null && string.Equals(Path.GetPathRoot(r), Path.GetPathRoot(x), StringComparison.OrdinalIgnoreCase)) { MessageBox.Show(this, "Ce dossier est déjà sur le disque de sauvegarde.", "Sauvegarde"); return; } Copies.Plan.Dossiers.Add(x); Copies.Ecrire(); Dessiner(); } } }
    async void Chercher(string q, StackPanel r) {
      quete?.Cancel(); r.Children.Clear(); if (q.Length < 2) return; quete = new CancellationTokenSource(); var t = quete.Token; var racine = Copies.Racine(); if (racine == null) return; r.Children.Add(UI.Texte("Recherche…", 13, "Gris")); var l = await Task.Run(() => Copies.Retrouver(racine, q, t)); if (t.IsCancellationRequested) return; r.Children.Clear(); if (l.Count == 0) r.Children.Add(UI.Texte("Rien trouvé.", 13, "Gris"));
      foreach (var f in l.GroupBy(x => x.rel, StringComparer.OrdinalIgnoreCase).Take(30)) foreach (var v in f.Take(8)) { DateTime d = File.GetLastWriteTime(v.chemin); var c = new StackPanel { Orientation = Orientation.Horizontal }; var o = UI.Bouton("Voir", () => Applis.Lancer(v.chemin), "Second"); o.Margin = new Thickness(0, 0, 8, 0); c.Children.Add(o); c.Children.Add(UI.Bouton("Reprendre", () => { try { var n = Copies.Reprendre(v.chemin, v.rel, Copies.Plan.Dossiers, d); MessageBox.Show(this, "Remis ici :\n" + n, "Sauvegarde"); } catch (Exception e) { MessageBox.Show(this, e.Message, "Sauvegarde"); } }, "Second")); var k = UI.Carte(UI.Ligne(null, Path.GetFileName(v.rel), Path.GetDirectoryName(v.rel) + " · du " + d.ToString("d MMM yyyy, HH:mm", new System.Globalization.CultureInfo("fr-FR")) + (v.remplace == null ? " · actuelle" : " · gardée le " + v.remplace.Value.ToString("d MMM", new System.Globalization.CultureInfo("fr-FR"))), c), 11); k.Margin = new Thickness(0, 0, 0, 7); r.Children.Add(k); }
    }
  }

  /// <summary>La fenêtre de Windows pour choisir un dossier.</summary>
  sealed class Dossiers : IDisposable {
    [ComImport, Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7")] class Boite { }
    [ComImport, Guid("42F85136-DB7E-439C-85F1-E4075D135FC8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDialogue { [PreserveSig] int Show(IntPtr h); void b(); void c(); void d(); void e(); void f(); void SetOptions(uint o); void GetOptions(out uint o); void g(); void h(); void i(); void j(); void k(); void l(); void m(); void n(); void o(); void GetResult(out IObjet r); }
    [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IObjet { void a(); void b(); void GetDisplayName(uint t, [MarshalAs(UnmanagedType.LPWStr)] out string n); }
    public string Choisir(Window w) { var d = (IDialogue)new Boite(); d.GetOptions(out var o); d.SetOptions(o | 0x20 | 0x40); if (d.Show(UI.Poignee(w)) != 0) return null; d.GetResult(out var r); r.GetDisplayName(0x80058000, out var n); return n; }
    public void Dispose() { }
  }
}
