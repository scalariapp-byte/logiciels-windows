using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;

namespace Limpide {
  /// <summary>Le traducteur de Firefox, sur ce PC : le texte des pages ne part nulle part. Une langue (35 Mo environ) se télécharge chez Mozilla la première fois. Le moteur prend environ 500 Mo : il se ferme 15 secondes après la dernière traduction.</summary>
  static class Traducteur {
    const string Hote = "traducteur.limpide", Base = "https://storage.googleapis.com/moz-fx-translations-data--303e-prod-translations-data/"; static string Dossier => Path.Combine(Moteur.Dossier, "Langues");
    [DataContract] sealed class Demande { [DataMember(Name = "id")] public int Id { get; set; } [DataMember(Name = "paires")] public string[] Paires { get; set; } [DataMember(Name = "textes")] public string[] Textes { get; set; } }
    [DataContract] sealed class Reponse { [DataMember(Name = "id")] public int Id { get; set; } [DataMember(Name = "textes")] public string[] Textes { get; set; } [DataMember(Name = "erreur")] public string Erreur { get; set; } }
    static CoreWebView2Controller moteur; static Task<CoreWebView2> ouvre; static readonly Dictionary<int, TaskCompletionSource<string[]>> attente = new Dictionary<int, TaskCompletionSource<string[]>>(); static int n; static DispatcherTimer repos; static readonly Dictionary<string, Task> langues = new Dictionary<string, Task>();

    // ---- Quelle langue ? ----
    static readonly Dictionary<string, HashSet<string>> petits = new Dictionary<string, string> {
      ["fr"] = "le la les des une est dans que qui pour pas sur avec sont plus par cette vous nous mais être ont aux", ["en"] = "the and of to is that for with are this was you have not be from they his her which but", ["es"] = "el los las una que por con para está como más pero su del al se lo sus son fue muy", ["de"] = "der die das und ist nicht mit ein eine von den auf für sich dem wird auch sind im zu",
      ["it"] = "il di che non per una sono della con gli nel più anche alla dei delle come questo ha si", ["pt"] = "o os as uma não com para que em dos das mais por foi ao são pelo você também seu", ["nl"] = "de het een van en dat niet zijn op met voor aan ook maar hij ze wordt door naar bij"
    }.ToDictionary(x => x.Key, x => new HashSet<string>(x.Value.Split(' ')));
    /// <summary>La langue d'un texte. Beaucoup de pages annoncent une langue fausse : les mots comptent plus que l'annonce.</summary>
    public static string Deviner(string annonce, string texte) {
      texte = texte ?? ""; var a = (annonce ?? "").Trim().ToLowerInvariant().Replace('_', '-').Split('-')[0]; if (!Regex.IsMatch(a, "^[a-z]{2,3}$")) a = ""; if (a == "nb" || a == "nn") a = "no";
      int C(string p) => Regex.Matches(texte, p).Count; int total = Math.Max(1, texte.Count(char.IsLetter)); if (C(@"[\u3040-\u30ff]") * 12 > total) return "ja"; if (C(@"[\uac00-\ud7af]") * 4 > total) return "ko"; if (C(@"[\u4e00-\u9fff]") * 4 > total) return a == "ja" ? "ja" : "zh";
      if (C(@"[\u0400-\u04ff]") * 3 > total) return new[] { "uk", "bg", "sr", "be" }.Contains(a) ? a : "ru"; if (C(@"[\u0600-\u06ff]") * 3 > total) return new[] { "fa", "ur", "ug" }.Contains(a) ? a : "ar"; if (C(@"[\u0370-\u03ff]") * 3 > total) return "el"; if (C(@"[\u0590-\u05ff]") * 3 > total) return "he";
      var m = Regex.Matches(texte.ToLowerInvariant(), @"\p{L}+").Cast<Match>().Select(x => x.Value).ToList(); if (m.Count >= 12) { var r = petits.Select(p => (p.Key, k: m.Count(p.Value.Contains))).OrderByDescending(x => x.k).ToList(); if (r[0].k * 9 >= m.Count && r[0].k >= r[1].k * 1.3) return r[0].Key; } return a;
    }
    public static string Nom(string l) { if (noms.TryGetValue(l, out var x)) return x; try { return new CultureInfo(l).NativeName; } catch { return l; } }
    static readonly Dictionary<string, string> noms = "en anglais,es espagnol,de allemand,it italien,pt portugais,nl néerlandais,ja japonais,zh chinois,ko coréen,ru russe,ar arabe,pl polonais,tr turc,uk ukrainien,sv suédois,da danois,no norvégien,fi finnois,cs tchèque,ro roumain,hu hongrois,el grec,he hébreu,vi vietnamien,id indonésien,ca catalan,bg bulgare,hr croate,sk slovaque,fa persan,hi hindi,th thaï".Split(',').ToDictionary(x => x.Substring(0, 2), x => x.Substring(3));

    // ---- Les langues, chez Mozilla ----
    /// <summary>Vers le français. Sans modèle direct, on passe par l'anglais, comme Firefox.</summary>
    public static string[] Paires(string de) => de == "en" ? new[] { "en-fr" } : new[] { de + "-en", "en-fr" };
    static readonly HttpClient web = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
    public static string Liste(string json, string paire) { var i = json.IndexOf("\"" + paire + "\"", StringComparison.Ordinal); if (i < 0) return null; int a = json.IndexOf('[', i), p = 0; if (a < 0) return null; bool q = false; for (int k = a; k < json.Length; k++) { var c = json[k]; if (c == '"' && json[k - 1] != '\\') q = !q; if (q) continue; if (c == '[') p++; else if (c == ']' && --p == 0) return json.Substring(a, k - a + 1); } return null; }
    [DataContract] sealed class Modele { [DataMember(Name = "architecture")] public string Genre { get; set; } [DataMember(Name = "releaseStatus")] public string Etat { get; set; } [DataMember(Name = "files")] public Fichiers2 Fichiers { get; set; } }
    [DataContract] sealed class Fichiers2 { [DataMember(Name = "model")] public Piece Modele { get; set; } [DataMember(Name = "lexicalShortlist")] public Piece Lex { get; set; } [DataMember(Name = "vocab")] public Piece Vocab { get; set; } [DataMember(Name = "srcVocab")] public Piece Source { get; set; } [DataMember(Name = "trgVocab")] public Piece Cible { get; set; } }
    [DataContract] sealed class Piece { [DataMember(Name = "path")] public string Chemin { get; set; } [DataMember(Name = "uncompressedHash")] public string Somme { get; set; } }
    public static bool La(string paire) => File.Exists(Path.Combine(Dossier, paire, "index.json"));
    static Task Chercher(string paire) { if (La(paire)) return Task.CompletedTask; if (!langues.TryGetValue(paire, out var t) || t.IsFaulted) langues[paire] = t = Telecharger(paire); return t; }
    static async Task Telecharger(string paire) {
      if (!Regex.IsMatch(paire, "^[a-z]{2,3}-[a-z]{2,3}$")) throw new ArgumentException("langue inconnue"); ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; Directory.CreateDirectory(Dossier); var json = await web.GetStringAsync(Base + "db/models.json"); var l = Liste(json, paire); if (l == null) throw new NotSupportedException("cette langue n'est pas encore traduite"); Modele[] ms; using (var m = new MemoryStream(Encoding.UTF8.GetBytes(l))) ms = (Modele[])new DataContractJsonSerializer(typeof(Modele[])).ReadObject(m);
      var x = ms.Where(y => y.Fichiers?.Modele != null && y.Fichiers.Lex != null && (y.Etat ?? "").StartsWith("Release")).OrderByDescending(y => y.Etat == "Release Desktop").ThenByDescending(y => y.Genre == "base-memory").FirstOrDefault(); if (x == null) throw new NotSupportedException("cette langue n'est pas encore traduite");
      var d = Path.Combine(Dossier, paire); Directory.CreateDirectory(d); var f = x.Fichiers; var v = f.Vocab != null ? new[] { ("vocab", f.Vocab) } : new[] { ("srcVocab", f.Source), ("trgVocab", f.Cible) }; await Task.WhenAll(new[] { ("model", f.Modele), ("lex", f.Lex) }.Concat(v).Select(y => Prendre(y.Item2, Path.Combine(d, y.Item1)))); File.WriteAllText(Path.Combine(d, "index.json"), "{\"vocabs\":[" + string.Join(",", v.Select(y => "\"" + y.Item1 + "\"")) + "]}");       // en dernier : il dit que tout est là
    }
    static async Task Prendre(Piece p, string vers) {
      if (p?.Chemin == null || !Regex.IsMatch(p.Chemin, @"^models/[\w./-]+$") || p.Chemin.Contains("..")) throw new InvalidDataException("adresse de modèle inattendue"); var t = vers + ".tmp"; using (var r = await web.GetAsync(Base + p.Chemin, HttpCompletionOption.ResponseHeadersRead)) { r.EnsureSuccessStatusCode(); using (var s = await r.Content.ReadAsStreamAsync()) using (var g = new GZipStream(s, CompressionMode.Decompress)) using (var o = File.Create(t)) await g.CopyToAsync(o); }
      if (p.Somme != null) using (var h = SHA256.Create()) using (var s = File.OpenRead(t)) { var k = await Task.Run(() => string.Concat(h.ComputeHash(s).Select(b => b.ToString("x2")))); if (k != p.Somme) throw new InvalidDataException("fichier de langue abîmé"); } File.Delete(vers); File.Move(t, vers);
    }
    public static long Poids() { try { return Directory.Exists(Dossier) ? Directory.GetFiles(Dossier, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length) : 0; } catch { return 0; } }
    public static void Oublier() { Fermer(); langues.Clear(); if (Directory.Exists(Dossier)) Directory.Delete(Dossier, true); }

    // ---- Le moteur, sans fenêtre ----
    static async Task<CoreWebView2> Lancer(Carnet carnet) {
      Directory.CreateDirectory(Dossier); foreach (var f in new[] { "traducteur.html", "translator-worker.js", "bergamot-translator-worker.js" }) File.WriteAllBytes(Path.Combine(Dossier, f), Pieces.Lire(f)); var w = Path.Combine(Dossier, "bergamot-translator-worker.wasm"); using (var g = new GZipStream(new MemoryStream(Pieces.Lire("bergamot.wasm.gz")), CompressionMode.Decompress)) using (var o = File.Create(w)) g.CopyTo(o);
      var env = await Moteur.Ouvrir(carnet); moteur = await env.CreateCoreWebView2ControllerAsync(new IntPtr(-3)); var c = moteur.CoreWebView2; c.SetVirtualHostNameToFolderMapping(Hote, Dossier, CoreWebView2HostResourceAccessKind.DenyCors);       // -3 : une fenêtre qui n'existe que pour les messages
      c.NavigationStarting += (s, e) => { if (!e.Uri.StartsWith("https://" + Hote + "/")) e.Cancel = true; }; c.ProcessFailed += (s, e) => Fermer(); c.WebMessageReceived += (s, e) => { Reponse r; using (var m = new MemoryStream(Encoding.UTF8.GetBytes(e.TryGetWebMessageAsString()))) r = (Reponse)new DataContractJsonSerializer(typeof(Reponse)).ReadObject(m); if (!attente.TryGetValue(r.Id, out var t)) return; attente.Remove(r.Id); if (r.Erreur != null) t.TrySetException(new InvalidOperationException(r.Erreur)); else t.TrySetResult(r.Textes); };
      var pret = new TaskCompletionSource<bool>(); c.NavigationCompleted += (s, e) => pret.TrySetResult(e.IsSuccess); c.Navigate("https://" + Hote + "/traducteur.html"); if (!await pret.Task) throw new InvalidOperationException("le traducteur ne démarre pas"); return c;
    }
    public static void Fermer() { repos?.Stop(); ouvre = null; var m = moteur; moteur = null; foreach (var t in attente.Values.ToList()) t.TrySetCanceled(); attente.Clear(); try { m?.Close(); } catch { } }
    public static async Task Preparer(string de, Carnet carnet) { foreach (var p in Paires(de)) await Chercher(p); if (ouvre == null || ouvre.IsFaulted) ouvre = Lancer(carnet); await ouvre; Veiller(); }
    static void Veiller() { if (repos == null) { repos = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) }; repos.Tick += (s, e) => { if (attente.Count == 0) Fermer(); }; } repos.Stop(); repos.Start(); }
    public static async Task<string[]> Traduire(string de, string[] textes, Carnet carnet) {
      await Preparer(de, carnet); var c = await ouvre; var t = new TaskCompletionSource<string[]>(); var d = new Demande { Id = ++n, Paires = Paires(de), Textes = textes }; attente[d.Id] = t; using (var m = new MemoryStream()) { new DataContractJsonSerializer(typeof(Demande)).WriteObject(m, d); c.PostWebMessageAsString(Encoding.UTF8.GetString(m.ToArray())); } var r = await t.Task; Veiller(); return r;
    }
  }
}
