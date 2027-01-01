using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Limpide {
  class MiseAJour { public string Nom, Id, Version, Nouvelle; }

  /// <summary>Met à jour les logiciels avec winget, l'outil de Microsoft livré avec Windows. Rien ne part tant qu'on ne clique pas.</summary>
  static class MisesAJour {
    static string Winget => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WindowsApps\winget.exe");
    public static bool Possible => File.Exists(Winget) || Ailleurs != null;
    static string Ailleurs => (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';').Select(d => { try { return Path.Combine(d.Trim(), "winget.exe"); } catch { return ""; } }).FirstOrDefault(f => f != "" && Path.IsPathRooted(f) && File.Exists(f));

    static Task<(int code, string texte)> Lancer(string args, int minutes) => Task.Run(() => {
      var s = new ProcessStartInfo(File.Exists(Winget) ? Winget : Ailleurs, args + " --accept-source-agreements --disable-interactivity") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8 };
      using (var p = Process.Start(s)) { var t = p.StandardOutput.ReadToEndAsync(); if (!p.WaitForExit(minutes * 60000)) return (-1, ""); return (p.ExitCode, t.Wait(5000) ? t.Result : ""); }       // trop long : on n'interrompt pas une installation en cours
    });
    public static async Task<List<MiseAJour>> Chercher() { var r = await Lancer("upgrade", 3); var l = Analyser(r.texte); if (l.Count == 0 && r.code != 0 && r.code != unchecked((int)0x8A15002B) && r.code != unchecked((int)0x8A150014)) throw new InvalidOperationException("winget " + r.code.ToString("x")); return l; }
    public static async Task<bool> Ajouter(string id, string plus = "") { if (!Possible || !Regex.IsMatch(id, @"^[\w.+\-]+$")) return false; var r = (await Lancer($"install --id {id} --exact --silent --accept-package-agreements {plus}", 30)).code; return r == 0 || r == unchecked((int)0x8A150061) || r == unchecked((int)0x8A15002B) || r == 3010; }       // déjà là, ou redémarrage demandé : c'est posé
    public static async Task<bool> Enlever(string id) => Possible && Regex.IsMatch(id, @"^[\w.+\-]+$") && (await Lancer($"uninstall --id {id} --exact --silent", 10)).code == 0;
    /// <summary>L'identifiant winget d'un projet GitHub, seulement si l'auteur et le nom concordent.</summary>
    public static async Task<string> Trouver(string depot) { if (!Possible || !Regex.IsMatch(depot, @"^[\w.\-]+/[\w.\-]+$")) return null; var p = depot.Split('/'); try { return Accorder((await Lancer("search --source winget --count 40 --query \"" + p[1] + "\"", 1)).texte, p[0], p[1]); } catch { return null; } }
    internal static string Accorder(string texte, string auteur, string nom) { string S(string x) => Regex.Replace(x.ToLowerInvariant(), "[^a-z0-9]", ""); var l = Colonne(texte).Where(i => i.Contains(".") && !i.EndsWith("…")).ToList(); return l.FirstOrDefault(i => S(i) == S(auteur + nom)) ?? l.FirstOrDefault(i => S(i.Split('.')[0]) == S(auteur) && S(i.Substring(i.IndexOf('.') + 1)).StartsWith(S(nom)) && !Regex.IsMatch(i, "(?i)beta|nightly|dev$|alpha|preview")) ?? l.FirstOrDefault(i => S(i) == S(nom + nom)); }
    /// <summary>Les identifiants d'un tableau de winget.</summary>
    static IEnumerable<string> Colonne(string t) {
      var lignes = (t ?? "").Split('\n').Select(x => x.TrimEnd('\r', ' ')).Select(x => x.Substring(x.LastIndexOf('\r') + 1)).ToList(); int trait = lignes.FindIndex(x => x.Length > 20 && x.All(c => c == '-')); if (trait < 1) yield break; var col = Regex.Matches(lignes[trait - 1], @"\S+").Cast<Match>().Select(m => m.Index).ToArray(); if (col.Length < 2) yield break;
      foreach (var x in lignes.Skip(trait + 1)) { if (x.Length <= col[1]) continue; var i = x.Substring(col[1]).Split(' ')[0]; if (i != "") yield return i; }
    }
    public static async Task<bool> Installer(MiseAJour m) {
      bool coupe = m.Id.EndsWith("…"); if (!Regex.IsMatch(m.Id, @"^[\w.+\-\\{}]+…?$")) return false;       // l'identifiant finit sur une ligne de commande
      var r = await Lancer($"upgrade --id \"{m.Id.TrimEnd('…')}\" {(coupe ? "" : "--exact ")}--silent --accept-package-agreements", 30); return r.code == 0;
    }

    /// <summary>Lit le tableau de winget. Les titres sont traduits et les colonnes changent de largeur : on se fie à la ligne de titres, juste au-dessus du trait.</summary>
    internal static List<MiseAJour> Analyser(string t) {
      var l = new List<MiseAJour>(); var lignes = (t ?? "").Split('\n').Select(x => x.TrimEnd('\r', ' ')).Select(x => x.Substring(x.LastIndexOf('\r') + 1)).ToList();       // l'animation d'attente précède les titres sur la même ligne
      int trait = lignes.FindIndex(x => x.Length > 20 && x.All(c => c == '-')); if (trait < 1) return l;
      var col = Regex.Matches(lignes[trait - 1], @"\S+").Cast<Match>().Select(m => m.Index).ToArray(); if (col.Length < 4) return l;
      foreach (var x in lignes.Skip(trait + 1)) {
        if (x.Length <= col[3]) break;
        string C(int i) { int fin = i + 1 < col.Length ? Math.Min(col[i + 1], x.Length) : x.Length; return x.Substring(col[i], fin - col[i]).Trim(); }
        if (x[col[1] - 1] != ' ' || C(1) == "" || C(1).Contains(" ") || C(3) == "" || C(3).Contains(" ")) break;       // phrase de fin : « 3 mises à niveau disponibles »
        l.Add(new MiseAJour { Nom = C(0), Id = C(1), Version = C(2), Nouvelle = C(3) });
      }
      return l;
    }
  }
}
