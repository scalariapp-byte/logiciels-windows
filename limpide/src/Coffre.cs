using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace Limpide {
  [DataContract] sealed class Cle { [DataMember] public string Site; [DataMember] public string Nom; [DataMember] public string Mot; [DataMember] public DateTime Vu; }

  /// <summary>Les mots de passe d'un profil, dans un fichier chiffré par Windows avec la session de l'utilisateur (DPAPI). Rien ne sort du PC.</summary>
  sealed class Coffre {
    [DataContract] sealed class Contenu { [DataMember] public List<Cle> Cles = new List<Cle>(); [DataMember] public List<string> Jamais = new List<string>(); }
    static readonly byte[] sel = Encoding.UTF8.GetBytes("Limpide coffre 1"); readonly string fichier; Contenu c; public bool Illisible { get; private set; }
    public Coffre(string dossier) { fichier = Path.Combine(dossier, "coffre.dat"); c = Lire(); }
    public IReadOnlyList<Cle> Cles => c.Cles; public List<string> Jamais => c.Jamais;
    Contenu Lire() {
      var la = new[] { fichier, fichier + ".avant" }.Where(File.Exists).ToList(); foreach (var f in la) try { var b = ProtectedData.Unprotect(File.ReadAllBytes(f), sel, DataProtectionScope.CurrentUser); try { using (var m = new MemoryStream(b)) { var x = (Contenu)new DataContractJsonSerializer(typeof(Contenu)).ReadObject(m); x.Cles = x.Cles ?? new List<Cle>(); x.Jamais = x.Jamais ?? new List<string>(); return x; } } finally { Array.Clear(b, 0, b.Length); } } catch (Exception e) { Journal.Note("coffre", e); }
      Illisible = la.Count > 0; return new Contenu();
    }
    /// <summary>Un coffre qu'on n'a pas su lire (autre session, fichier abîmé) est mis de côté, jamais écrasé.</summary>
    void Ecrire() {
      Directory.CreateDirectory(Path.GetDirectoryName(fichier)); if (Illisible) { foreach (var f in new[] { fichier, fichier + ".avant" }) if (File.Exists(f)) File.Move(f, f + "." + DateTime.Now.ToString("yyyyMMddHHmmss") + ".illisible"); Illisible = false; }
      byte[] b; using (var m = new MemoryStream()) { new DataContractJsonSerializer(typeof(Contenu)).WriteObject(m, c); b = m.ToArray(); } var t = fichier + ".tmp"; try { File.WriteAllBytes(t, ProtectedData.Protect(b, sel, DataProtectionScope.CurrentUser)); } finally { Array.Clear(b, 0, b.Length); } if (File.Exists(fichier)) File.Replace(t, fichier, fichier + ".avant"); else File.Move(t, fichier);
    }
    /// <summary>Le site d'une clé : le nom exact, sans « www. ». Un site voisin n'y a pas droit.</summary>
    public static string Site(string url) { if (!Uri.TryCreate((url ?? "").Trim(), UriKind.Absolute, out var u) && !Uri.TryCreate("https://" + (url ?? "").Trim(), UriKind.Absolute, out u)) return ""; if (u.Scheme != "http" && u.Scheme != "https") return ""; var h = u.Host.ToLowerInvariant(); return h.StartsWith("www.") ? h.Substring(4) : h; }
    /// <summary>Un mot de passe ne passe que par une connexion chiffrée, ou sur ce PC.</summary>
    public static bool Sure(string url) => Uri.TryCreate(url, UriKind.Absolute, out var u) && (u.Scheme == "https" || u.Scheme == "http" && u.IsLoopback);
    public List<Cle> Pour(string url) { if (!Sure(url)) return new List<Cle>(); var s = Site(url); return c.Cles.Where(x => x.Site == s).OrderByDescending(x => x.Vu).ToList(); }
    /// <summary>Vrai si ce couple est nouveau, ou si le mot a changé.</summary>
    public bool Neuve(string url, string nom, string mot) => Sure(url) && !string.IsNullOrEmpty(mot) && !c.Jamais.Contains(Site(url)) && !c.Cles.Any(x => x.Site == Site(url) && x.Nom == (nom ?? "") && x.Mot == mot);
    void Poser(string site, string nom, string mot) { nom = nom ?? ""; var x = c.Cles.FirstOrDefault(y => y.Site == site && y.Nom == nom); if (x == null) c.Cles.Add(x = new Cle { Site = site, Nom = nom }); x.Mot = mot; x.Vu = DateTime.Now; }
    public void Garder(string url, string nom, string mot) { var s = Site(url); if (s == "" || string.IsNullOrEmpty(mot)) return; Poser(s, nom, mot); Ecrire(); }
    public void Changer(Cle k, string site, string nom, string mot) { k.Site = site; k.Nom = nom ?? ""; k.Mot = mot; k.Vu = DateTime.Now; Ecrire(); }
    public void Retirer(Cle k) { c.Cles.Remove(k); Ecrire(); try { File.Delete(fichier + ".avant"); } catch { } }
    public void Taire(string url) { var s = Site(url); if (s != "" && !c.Jamais.Contains(s)) { c.Jamais.Add(s); Ecrire(); } }

    // ---- Apporter ses mots de passe : NordPass, Chrome, Edge et Firefox savent tous écrire un fichier CSV ----
    public static List<string[]> Csv(string t) {
      var l = new List<string[]>(); var r = new List<string>(); var b = new StringBuilder(); bool q = false; t = (t ?? "").TrimStart('\uFEFF'); int fin = t.IndexOfAny(new[] { '\r', '\n' }); var tete = fin < 0 ? t : t.Substring(0, fin); char sep = tete.Contains(',') || !tete.Contains(';') ? ',' : ';';
      for (int i = 0; i < t.Length; i++) { var x = t[i]; if (q) { if (x != '"') b.Append(x); else if (i + 1 < t.Length && t[i + 1] == '"') { b.Append('"'); i++; } else q = false; } else if (x == '"' && b.Length == 0) q = true; else if (x == sep) { r.Add(b.ToString()); b.Clear(); } else if (x == '\n' || x == '\r') { if (r.Count > 0 || b.Length > 0) { r.Add(b.ToString()); b.Clear(); l.Add(r.ToArray()); r.Clear(); } } else b.Append(x); }
      if (r.Count > 0 || b.Length > 0) { r.Add(b.ToString()); l.Add(r.ToArray()); } return l;
    }
    /// <summary>Le nombre de mots de passe ajoutés, et de lignes laissées (cartes bancaires, notes). -1 si ce n'est pas un export de mots de passe.</summary>
    public (int pris, int laisses) Importer(string csv) {
      var l = Csv(csv); if (l.Count == 0) return (-1, 0); var t = l[0].Select(x => x.Trim().ToLowerInvariant()).ToList(); int C(params string[] n) => t.FindIndex(n.Contains); int u = C("url", "login_uri", "website", "origin"), n1 = C("username", "login_username", "login", "user"), m = C("password", "login_password"), e = C("email"); if (u < 0 || m < 0) return (-1, 0); int pris = 0, non = 0;
      string V(string[] x, int i) => i >= 0 && i < x.Length ? x[i] : ""; foreach (var x in l.Skip(1)) { var s = Site(V(x, u)); var mot = V(x, m); if (s == "" || mot == "") { non++; continue; } var nom = V(x, n1); Poser(s, nom != "" ? nom : V(x, e), mot); pris++; } if (pris > 0) Ecrire(); return (pris, non);
    }
    // ---- Sauvegarde, protégée par un code : Windows réinstallé, le coffre d'origine ne s'ouvre plus ----
    static readonly byte[] marque = Encoding.ASCII.GetBytes("LIMPIDE1"); const int Tours = 600000;
    static (byte[] chiffre, byte[] sceau) Clefs(string code, byte[] sel, int tours) { using (var k = new Rfc2898DeriveBytes(Encoding.UTF8.GetBytes(code.Normalize()), sel, tours, HashAlgorithmName.SHA256)) return (k.GetBytes(32), k.GetBytes(32)); }
    /// <summary>marque, sel (16), départ (16), sceau (32), puis les mots de passe chiffrés en AES-256. Le sceau couvre tout le reste.</summary>
    public byte[] Sauver(string code) {
      var s = new byte[16]; var d = new byte[16]; using (var a = RandomNumberGenerator.Create()) { a.GetBytes(s); a.GetBytes(d); } var (k, h) = Clefs(code, s, Tours); byte[] b, x; using (var m = new MemoryStream()) { new DataContractJsonSerializer(typeof(Contenu)).WriteObject(m, c); b = m.ToArray(); }
      using (var e = Aes.Create()) { e.Key = k; e.IV = d; using (var f = e.CreateEncryptor()) x = f.TransformFinalBlock(b, 0, b.Length); } Array.Clear(b, 0, b.Length); using (var g = new HMACSHA256(h)) return marque.Concat(s).Concat(d).Concat(g.ComputeHash(marque.Concat(s).Concat(d).Concat(x).ToArray())).Concat(x).ToArray();
    }
    public static bool EstSauvegarde(byte[] f) => f.Length > 72 && f.Take(8).SequenceEqual(marque);
    /// <summary>Le nombre de mots de passe repris, ou -1 si le code est faux ou le fichier abîmé. Un mot de passe plus récent n'est pas remplacé.</summary>
    public int Reprendre(byte[] f, string code) {
      if (!EstSauvegarde(f)) return -1; var s = f.Skip(8).Take(16).ToArray(); var d = f.Skip(24).Take(16).ToArray(); var v = f.Skip(40).Take(32).ToArray(); var x = f.Skip(72).ToArray(); var (k, h) = Clefs(code, s, Tours); using (var g = new HMACSHA256(h)) { var w = g.ComputeHash(f.Take(40).Concat(x).ToArray()); int ecart = 0; for (int i = 0; i < 32; i++) ecart |= w[i] ^ v[i]; if (ecart != 0) return -1; }
      byte[] b; using (var e = Aes.Create()) { e.Key = k; e.IV = d; using (var u = e.CreateDecryptor()) b = u.TransformFinalBlock(x, 0, x.Length); } Contenu z; using (var m = new MemoryStream(b)) z = (Contenu)new DataContractJsonSerializer(typeof(Contenu)).ReadObject(m); Array.Clear(b, 0, b.Length); int n = 0;
      foreach (var y in z.Cles ?? new List<Cle>()) { var la = c.Cles.FirstOrDefault(q => q.Site == y.Site && q.Nom == y.Nom); if (la == null) c.Cles.Add(y); else if (la.Vu < y.Vu) { la.Mot = y.Mot; la.Vu = y.Vu; } n++; } if (n > 0) Ecrire(); return n;
    }
    /// <summary>Un mot de passe solide, sans caractères qui se confondent.</summary>
    public static string Inventer(int taille = 20) {
      var g = new[] { "abcdefghijkmnpqrstuvwxyz", "ABCDEFGHJKLMNPQRSTUVWXYZ", "23456789", "!#$%*+-=?@_" }; var tout = string.Concat(g); using (var a = RandomNumberGenerator.Create()) { var b = new byte[4]; int N(int max) { uint lim = uint.MaxValue - uint.MaxValue % (uint)max, v; do { a.GetBytes(b); v = BitConverter.ToUInt32(b, 0); } while (v >= lim); return (int)(v % (uint)max); }
        while (true) { var m = new string(Enumerable.Range(0, taille).Select(_ => tout[N(tout.Length)]).ToArray()); if (g.All(x => m.IndexOfAny(x.ToCharArray()) >= 0)) return m; } }
    }

    // ---- Montrer et copier ----
    static DateTime vu;
    /// <summary>Windows Hello, ou le code de la session, avant de montrer un mot de passe. Un PC sans code n'a rien à demander.</summary>
    public static async Task<bool> Autoriser() {
      if ((DateTime.Now - vu).TotalMinutes < 5) return true;
      try { if (await Windows.Security.Credentials.UI.UserConsentVerifier.CheckAvailabilityAsync() == Windows.Security.Credentials.UI.UserConsentVerifierAvailability.Available && await Windows.Security.Credentials.UI.UserConsentVerifier.RequestVerificationAsync("Limpide : voir tes mots de passe") != Windows.Security.Credentials.UI.UserConsentVerificationResult.Verified) return false; } catch (Exception e) { Journal.Note("coffre", e); return false; }
      vu = DateTime.Now; return true;
    }
    /// <summary>Copié pour trente secondes, et absent de l'historique du presse-papiers de Windows.</summary>
    public static void Copier(string mot) {
      var d = new DataObject(); d.SetText(mot); foreach (var f in new[] { "ExcludeClipboardContentFromMonitorProcessing", "CanIncludeInClipboardHistory", "CanUploadToCloudClipboard" }) d.SetData(f, new MemoryStream(new byte[4])); try { Clipboard.SetDataObject(d, true); } catch (Exception e) { Journal.Note("coffre", e); return; }
      var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) }; t.Tick += (s, e) => { t.Stop(); try { if (Clipboard.ContainsText() && Clipboard.GetText() == mot) Clipboard.Clear(); } catch { } }; t.Start();
    }
  }
}
