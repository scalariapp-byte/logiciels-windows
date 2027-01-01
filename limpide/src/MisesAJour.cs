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
    public static async Task<bool> Ajouter(string id) => Possible && (await Lancer($"install --id {id} --exact --silent --accept-package-agreements", 20)).code == 0;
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
