using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;

namespace Limpide {
  /// <summary>
  /// Enlever une appli comme sur Mac : sur la corbeille du Dock, ou par la croix dans la liste. Limpide trouve le désinstalleur, le lance sans ses questions
  /// quand il sait le faire, et vérifie que l'appli est bien partie.
  /// </summary>
  static class Desinstaller {
    public enum Genre { Programme, Store, Windows, Sans }
    public class Cible { public Genre G; public Appli A; public Installe I; public string Paquet; public List<string> Aussi = new List<string>(); }
    static readonly string WIN = Environment.GetFolderPath(Environment.SpecialFolder.Windows).TrimEnd('\\') + "\\";
    static string Plat(string t) => Regex.Replace(Applis.Simplifier(t ?? ""), "[^a-z0-9]", "");
    static readonly HashSet<string> EnCours = new HashSet<string>();

    /// <summary>Les dossiers partagés par plusieurs logiciels ne prouvent rien.</summary>
    static string Dossier(string d) {
      try { d = Path.GetFullPath(Environment.ExpandEnvironmentVariables((d ?? "").Trim('"', ' '))).TrimEnd('\\'); } catch { return null; } if (d.Length < 4 || d.Split('\\').Length < 3 || (d + "\\").StartsWith(WIN, StringComparison.OrdinalIgnoreCase)) return null;
      foreach (var s in new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.CommonProgramFiles, Environment.SpecialFolder.CommonProgramFilesX86, Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolder.ApplicationData, Environment.SpecialFolder.CommonApplicationData, Environment.SpecialFolder.UserProfile, Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.MyDocuments }) { var p = Environment.GetFolderPath(s).TrimEnd('\\'); if (p != "" && (p.Equals(d, StringComparison.OrdinalIgnoreCase) || (p + "\\Programs").Equals(d, StringComparison.OrdinalIgnoreCase) || p.StartsWith(d + "\\", StringComparison.OrdinalIgnoreCase))) return null; } return d + "\\";
    }
    /// <summary>À quel point ce programme installé est bien celui de cette appli. Zéro : aucun rapport.</summary>
    internal static int Accord(Appli a, Installe i) {
      string c = a.Cible ?? ""; int n = 0; if (c.Contains("\\")) foreach (var d in new[] { Dossier(i.Dossier), Dossier(Parent(i.Image)), Dossier(Parent(Installe.Decouper(i.Ordre ?? "").exe)) }) if (d != null && c.StartsWith(d, StringComparison.OrdinalIgnoreCase)) n = Math.Max(n, 100 + d.Length);
      string x = Plat(a.Nom), y = Plat(i.Nom), v = Plat(i.Version); if (x != "" && (x == y || v != "" && y == x + v)) return n + 90; if (n > 0) return n + (x.Length > 3 && y.Contains(x) ? 30 : 0);
      return x.Length > 4 && Regex.IsMatch(Applis.Simplifier(i.Nom), "^" + Regex.Escape(Applis.Simplifier(a.Nom)) + @"(\s+(version\s*)?[\d.]+)?(\s*\(.*\))?$") ? 80 : 0;
    }
    static string Parent(string p) { try { return string.IsNullOrEmpty(p) || !p.Contains("\\") ? null : Path.GetDirectoryName(p.Trim('"')); } catch { return null; } }
    internal static Cible Trouver(Appli a, List<Installe> tous, IEnumerable<Appli> applis) {
      var r = new Cible { A = a, G = Genre.Sans }; var store = Regex.Match(a.Id, @"^([^\\!]+_[a-z0-9]{13})!", RegexOptions.IgnoreCase); if (store.Success) { r.Paquet = store.Groups[1].Value; r.G = Genre.Store; return r; }
      if (a.Id == Applis.Explorateur || a.Id.StartsWith("Microsoft.Windows.", StringComparison.OrdinalIgnoreCase) || (a.Cible ?? "").StartsWith(WIN, StringComparison.OrdinalIgnoreCase)) { r.G = Genre.Windows; return r; }
      r.I = tous.Select(i => (i, n: Accord(a, i))).Where(x => x.n > 0).OrderByDescending(x => x.n).Select(x => x.i).FirstOrDefault(); if (r.I == null) return r; r.G = Genre.Programme;
      r.Aussi = applis.Where(b => b.Id != a.Id && !(b.Cible ?? "").StartsWith(WIN, StringComparison.OrdinalIgnoreCase)).Where(b => Accord(b, r.I) >= 100 && tous.Select(i => (i, n: Accord(b, i))).OrderByDescending(x => x.n).First().i == r.I).Select(b => b.Nom).Distinct().ToList(); return r;
    }

    /// <summary>L'ordre à lancer. Sans questions seulement quand on reconnaît le désinstalleur : une option inconnue ferait n'importe quoi.</summary>
    internal static (string exe, string options, bool seul) Ordre(Installe i, Func<string, string> genre = null) {
      var (e, a) = Installe.Decouper(i.Ordre); if (Path.GetFileNameWithoutExtension(e).Equals("msiexec", StringComparison.OrdinalIgnoreCase)) return (e, Regex.Replace(a, @"(?i)\s*/(passive|quiet|q[nbrf]?[+\-!]*|norestart)\b", "") + " /passive /norestart", true);
      if (!string.IsNullOrWhiteSpace(i.Silence)) { var (e2, a2) = Installe.Decouper(i.Silence); if (!Path.GetFileNameWithoutExtension(e2).Equals("cmd", StringComparison.OrdinalIgnoreCase)) return (e2, a2, true); } var g = (genre ?? Fabrique)(e);
      if (g == "inno") return (e, (a + " /SILENT /SUPPRESSMSGBOXES /NORESTART").Trim(), true); if (g == "nsis" && !Regex.IsMatch(a, @"(^|\s)/S(\s|$)")) return (e, ("/S " + a).Trim(), true); return (e, a, g == "nsis");
    }
    /// <summary>Les deux outils d'installation les plus courants laissent leur signature au début du fichier.</summary>
    static string Fabrique(string exe) {
      try { if (!File.Exists(exe)) return null; using (var f = new FileStream(exe, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) { var b = new byte[(int)Math.Min(f.Length, 6 << 20)]; int n = 0, k; while (n < b.Length && (k = f.Read(b, n, b.Length - n)) > 0) n += k; var t = System.Text.Encoding.ASCII.GetString(b, 0, n); if (t.Contains("Nullsoft.NSIS.exehead") || t.Contains("NullsoftInst")) return "nsis"; if (Regex.IsMatch(Path.GetFileName(exe), @"(?i)^unins\d{3}\.exe$") && File.Exists(Path.ChangeExtension(exe, ".dat"))) return "inno"; } } catch { } return null;
    }

    static bool Oui(Window w, string t, bool bouton = true) { var b = bouton ? MessageBoxButton.OKCancel : MessageBoxButton.OK; var i = bouton ? MessageBoxImage.Warning : MessageBoxImage.Information; var r = w != null && w.IsVisible ? MessageBox.Show(w, t, "Désinstaller", b, i, bouton ? MessageBoxResult.Cancel : MessageBoxResult.OK) : MessageBox.Show(t, "Désinstaller", b, i, bouton ? MessageBoxResult.Cancel : MessageBoxResult.OK); return r == MessageBoxResult.OK; }
    public static bool Possible(Appli a) => a != null && !string.IsNullOrEmpty(a.Id) && a.Id[0] != ':' && a.Id != Applis.Explorateur && a.Id != Applis.Parametres && !a.Id.StartsWith("Microsoft.Windows.", StringComparison.OrdinalIgnoreCase) && !(a.Cible ?? "").StartsWith(WIN, StringComparison.OrdinalIgnoreCase) && !a.Nom.Equals("Limpide", StringComparison.OrdinalIgnoreCase);

    /// <summary>Demande, enlève, vérifie. Vrai si l'appli est partie.</summary>
    public static async Task<bool> Lancer(Appli a, Window w = null, Action<bool> debut = null, Installe connu = null) {
      if (!Possible(a)) { Oui(w, a.Nom + " fait partie de Windows et ne s'enlève pas. Tu peux la masquer : clic droit, « Masquer cette appli ».", false); return false; } if (!EnCours.Add(a.Id)) return false;
      try {
        var applis = Applis.Toutes; var c = await Task.Run(() => connu != null ? new Cible { A = a, I = connu, G = Genre.Programme } : Trouver(a, Installe.Lister(), applis)); if (c.G == Genre.Sans) { Oui(w, a.Nom + " n'a pas de désinstalleur : c'est sans doute un programme simplement copié sur le PC. Pour ne plus la voir, clic droit, « Masquer cette appli »." + (File.Exists(a.Cible) ? "\n\nElle se trouve ici :\n" + a.Cible : ""), false); return false; }
        if (c.G == Genre.Store) { var p = await Paquets.Trouver(c.Paquet); if (p == null) { Oui(w, a.Nom + " est déjà partie, ou Windows ne la montre pas.", false); return false; } if (p.DeWindows) { Oui(w, a.Nom + " fait partie de Windows et ne s'enlève pas. Tu peux la masquer : clic droit, « Masquer cette appli ».", false); return false; } }
        var ouvertes = Ouvertes(c); var t = "Désinstaller " + a.Nom + " ?"; if (c.I != null && Plat(c.I.Nom) != Plat(a.Nom)) t += "\n\nElle fait partie de « " + c.I.Nom + " », qui sera enlevé en entier."; if (c.Aussi.Count > 0) t += "\n\nPartiront aussi : " + string.Join(", ", c.Aussi.Take(8)) + (c.Aussi.Count > 8 ? " et " + (c.Aussi.Count - 8) + " autres" : "") + "."; if (ouvertes.Count > 0) t += "\n\nElle est ouverte : Limpide va la fermer. Enregistre d'abord ton travail."; if (c.G == Genre.Store) t += "\n\nSes réglages et ses données sur ce PC partent avec elle."; if (!Oui(w, t)) return false;
        foreach (var f in ouvertes) Fenetres.Fermer(f.H); if (ouvertes.Count > 0) { for (int i = 0; i < 40 && Ouvertes(c).Any(f => Natif.IsWindow(f.H)); i++) await Task.Delay(250); if (Ouvertes(c).Any(f => Natif.IsWindow(f.H))) { Oui(w, a.Nom + " est encore ouverte. Ferme-la, puis recommence.", false); return false; } }
        debut?.Invoke(c.I == null || Ordre(c.I).seul); bool ok; string mal = null;
        if (c.G == Genre.Store) { try { await Paquets.Enlever(c.Paquet); } catch (Exception e) { Journal.Note("désinstaller", e); mal = e.Message.Trim(); } ok = await Paquets.Trouver(c.Paquet) == null; }
        else ok = await Enlever(c.I);
        if (ok) Oublier(a.Id); Applis.Recharger(); if (!ok && mal != null) Oui(w, a.Nom + " n'a pas pu être enlevée.\n\n" + mal, false); else if (ok) Annonce.Dire(a.Nom + " est désinstallée", c.G == Genre.Store ? "Ses données sont parties avec elle." : "Tes documents sont restés.", null); return ok;
      } catch (Exception e) { Journal.Note("désinstaller " + a.Id, e); Oui(w, a.Nom + " n'a pas pu être enlevée.\n\n" + e.Message, false); return false; } finally { EnCours.Remove(a.Id); }
    }
    /// <summary>La même chose depuis la liste des programmes des Paramètres.</summary>
    public static Task<bool> Lancer(Installe i, Window w) => Lancer(new Appli { Id = "programme " + i.Cle, Nom = i.Nom, Cible = "", Cle = "" }, w, null, i);
    static List<Fenetre> Ouvertes(Cible c) { var d = c.I == null ? null : Dossier(c.I.Dossier); return Fenetres.Ouvertes.Where(f => Natif.IsWindow(f.H) && (f.Appli?.Id == c.A.Id || !string.IsNullOrEmpty(c.A.Cible) && string.Equals(f.Exe, c.A.Cible, StringComparison.OrdinalIgnoreCase) || d != null && f.Exe != null && f.Exe.StartsWith(d, StringComparison.OrdinalIgnoreCase))).ToList(); }
    static void Oublier(string id) { Config.I.Dock?.RemoveAll(x => string.Equals(x, id, StringComparison.OrdinalIgnoreCase)); Config.I.Masquees?.RemoveAll(x => string.Equals(x, id, StringComparison.OrdinalIgnoreCase)); Config.I.Ecrire(); Programme.ChaqueDock(d => d.Relire()); }

    /// <summary>Beaucoup de désinstalleurs se recopient ailleurs et rendent la main tout de suite : seule la liste de Windows dit quand c'est fini.</summary>
    public static async Task<bool> Enlever(Installe i) {
      var (e, a, seul) = Ordre(i); Process p; try { p = await Task.Run(() => Process.Start(new ProcessStartInfo(e, a) { UseShellExecute = true, WindowStyle = Path.GetFileNameWithoutExtension(e).Equals("cmd", StringComparison.OrdinalIgnoreCase) ? ProcessWindowStyle.Hidden : ProcessWindowStyle.Normal })); } catch (System.ComponentModel.Win32Exception x) when (x.NativeErrorCode == 1223) { return false; }       // accord refusé
      var fin = DateTime.UtcNow.AddMinutes(20); DateTime? sorti = null; int vide = 0; using (p) while (DateTime.UtcNow < fin) { if (!i.Encore()) return true; bool parti; try { parti = p == null || p.HasExited; } catch { parti = true; } if (parti && sorti == null) sorti = DateTime.UtcNow; if (sorti != null && (DateTime.UtcNow - sorti.Value).TotalSeconds > (seul ? 20 : 8) && !await Task.Run(() => Travaille())) { if (++vide > 2) break; } else vide = 0; await Task.Delay(700); } return !i.Encore();
    }
    /// <summary>Un désinstalleur recopié dans le dossier temporaire est-il encore au travail ?</summary>
    static bool Travaille() { var l = Process.GetProcesses(); try { return l.Any(p => Regex.IsMatch(p.ProcessName, @"(?i)^(_iu|au_$|un_[a-z]?$|unins\d{3}|uninst)")); } finally { foreach (var p in l) p.Dispose(); } }
  }
}
