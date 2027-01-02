using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Limpide {
  /// <summary>Les nouvelles versions de Limpide. Le programme se remplace sans rien couper : la nouvelle version s'ouvre la fois d'après.</summary>
  static class Maj {
    [DataContract] sealed class Liste { [DataMember(Name = "version")] public string Version { get; set; } [DataMember(Name = "fichiers")] public Fichier[] Fichiers { get; set; } }
    [DataContract] sealed class Fichier { [DataMember(Name = "nom")] public string Nom { get; set; } [DataMember(Name = "adresse")] public string Adresse { get; set; } [DataMember(Name = "sha256")] public string Somme { get; set; } }
    static string Base { get { var e = Environment.GetEnvironmentVariable("LIMPIDE_MAJ"); return Environment.GetEnvironmentVariable("LIMPIDE_ESSAI") != null && e != null && e.StartsWith("http://127.0.0.1:") ? e : "https://raw.githubusercontent.com/scalariapp-byte/logiciels-windows/main/limpide/"; } }       // l'autre adresse sert aux essais, sur ce PC seulement
    static string Moi => Programme.Seul ?? "Limpide"; static string Marque => Path.Combine(Config.Dossier, "maj-" + Moi + ".txt"); public static Version Ici => Version.Parse(typeof(Maj).Assembly.GetName().Version.ToString(3)); /// <summary>La version comme on la dit : 1.0, puis 1.0.1.</summary>
    public static string Nom => Ici.Build == 0 ? Ici.ToString(2) : Ici.ToString(3);
    public static string Prete; static bool occupe; static DispatcherTimer t;
    public static void Veiller() { try { File.Delete(Installation.Ici + ".ancien"); } catch { } t = new DispatcherTimer { Interval = Environment.GetEnvironmentVariable("LIMPIDE_ESSAI") != null && Environment.GetEnvironmentVariable("LIMPIDE_MAJ") != null ? TimeSpan.FromSeconds(2) : TimeSpan.FromMinutes(1) }; t.Tick += async (s, e) => { t.Interval = TimeSpan.FromHours(3); if (!Config.I.MajAuto || Prete != null) return; try { if (File.Exists(Marque) && DateTime.UtcNow - File.GetLastWriteTimeUtc(Marque) < TimeSpan.FromHours(20)) return; await Chercher(); } catch (Exception x) { Journal.Note("mise à jour", x); } }; t.Start(); }
    /// <summary>Rend la version mise en place, ou null s'il n'y a rien de neuf.</summary>
    public static async Task<string> Chercher() {
      if (occupe) return Prete; occupe = true; try {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; using (var web = new HttpClient { Timeout = TimeSpan.FromMinutes(5), MaxResponseContentBufferSize = 80000000 }) {
          string j; using (var r0 = await web.GetAsync(Base + "version.json")) { if (r0.StatusCode == HttpStatusCode.NotFound) { Noter(); return null; } r0.EnsureSuccessStatusCode(); j = await r0.Content.ReadAsStringAsync(); } Liste l; using (var m = new MemoryStream(Encoding.UTF8.GetBytes(j))) l = (Liste)new DataContractJsonSerializer(typeof(Liste)).ReadObject(m); Noter(); if (!Version.TryParse(l.Version, out var v) || v <= Ici) return null;
          var f = l.Fichiers?.FirstOrDefault(x => x.Nom == Moi); if (f == null || !Regex.IsMatch(f.Adresse ?? "", @"^[\w/-]+\.(exe|zip)$")) return null; var b = await web.GetByteArrayAsync(Base + f.Adresse); var exe = await Task.Run(() => Ouvrir(b, f.Somme, f.Adresse.EndsWith(".zip"))); Poser(exe, Installation.Ici); return Prete = l.Version;
        }
      } finally { occupe = false; }
    }
    static void Noter() { Directory.CreateDirectory(Config.Dossier); File.WriteAllText(Marque, ""); }
    public static byte[] Ouvrir(byte[] b, string somme, bool zip) {
      using (var h = SHA256.Create()) if (!string.Equals(string.Concat(h.ComputeHash(b).Select(x => x.ToString("x2"))), somme, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("téléchargement abîmé"); if (zip) using (var a = new ZipArchive(new MemoryStream(b))) { var e = a.Entries.Single(x => x.Name.EndsWith(".exe")); if (e.Length > 80000000) throw new InvalidDataException("trop gros"); using (var s = e.Open()) using (var m = new MemoryStream()) { s.CopyTo(m); b = m.ToArray(); } }
      if (b.Length < 100000 || b[0] != 'M' || b[1] != 'Z') throw new InvalidDataException("ce n'est pas un programme"); return b;
    }
    /// <summary>Windows laisse renommer un programme ouvert, pas l'écraser : l'ancien s'écarte, et revient si la suite rate.</summary>
    public static void Poser(byte[] exe, string cible) { var neuf = cible + ".nouveau"; var vieux = cible + ".ancien"; File.WriteAllBytes(neuf, exe); File.Delete(vieux); File.Move(cible, vieux); try { File.Move(neuf, cible); } catch { File.Move(vieux, cible); throw; } }
    public static void Relancer() => Programme.Quitter(() => Process.Start(Installation.Ici, "--apres " + Process.GetCurrentProcess().Id + (Programme.Seul == null && Installation.Portable ? " --portable" : "")));
  }

  /// <summary>Se présenter à Windows comme navigateur. Le dernier clic reste à l'utilisateur : Windows interdit aux programmes de se choisir eux-mêmes.</summary>
  static class ParDefaut {
    const string PROG = "Limpide.Web", CLIENT = @"Software\Clients\StartMenuInternet\Limpide", NOM = "Navigateur Limpide";
    static string Ordre => "\"" + Installation.Exe + "\"" + (Programme.Seul == null ? " --web" : "") + " \"%1\"";
    public static bool Oui { get { try { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\https\UserChoice")) return k?.GetValue("ProgId") as string == PROG; } catch { return false; } } }
    public static void Inscrire() {
      void P(string c, string n, string v) { using (var k = Registry.CurrentUser.CreateSubKey(c)) k.SetValue(n, v); } var ic = "\"" + Installation.Exe + "\",0"; var cl = @"Software\Classes\" + PROG;
      P(cl, "", "Page web"); P(cl, "FriendlyTypeName", "Page web"); P(cl, "URL Protocol", ""); P(cl + @"\DefaultIcon", "", ic); P(cl + @"\shell\open\command", "", Ordre); P(cl + @"\Application", "ApplicationName", NOM); P(CLIENT, "", NOM); P(CLIENT + @"\DefaultIcon", "", ic); P(CLIENT + @"\shell\open\command", "", "\"" + Installation.Exe + "\"" + (Programme.Seul == null ? " --web" : ""));
      var ca = CLIENT + @"\Capabilities"; P(ca, "ApplicationName", NOM); P(ca, "ApplicationIcon", ic); P(ca, "ApplicationDescription", "Un navigateur léger qui bloque pubs et pistage"); P(ca + @"\StartMenu", "StartMenuInternet", "Limpide"); foreach (var u in new[] { "http", "https" }) P(ca + @"\URLAssociations", u, PROG); foreach (var x in new[] { ".htm", ".html" }) P(ca + @"\FileAssociations", x, PROG); P(@"Software\RegisteredApplications", NOM, ca); Natif.SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
    }
    public static void Demander() { Inscrire(); Applis.Lancer(Reglage.Windows11 ? "ms-settings:defaultapps?registeredAppUser=" + Uri.EscapeDataString(NOM) : "ms-settings:defaultapps"); }
    /// <summary>Le programme a changé de dossier : les liens doivent le suivre.</summary>
    public static void Suivre() { try { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Classes\" + PROG + @"\shell\open\command")) if (k == null) return; else { var o = k.GetValue("") as string ?? ""; var e = Regex.Match(o, "^\"([^\"]+)\"").Groups[1].Value; if (File.Exists(e)) return; } Inscrire(); } catch (Exception e) { Journal.Note("par défaut", e); } }
    public static void Oublier() { foreach (var k in new[] { @"Software\Classes\" + PROG, CLIENT }) try { Registry.CurrentUser.DeleteSubKeyTree(k, false); } catch { } try { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\RegisteredApplications", true)) k?.DeleteValue(NOM, false); } catch { } }
    /// <summary>Une adresse donnée par un autre programme : le web ou une page de ce PC, rien d'autre.</summary>
    public static string Lien(string a) { if (string.IsNullOrWhiteSpace(a)) return null; try { if (a.Length > 2 && (a[1] == ':' || a.StartsWith(@"\\")) && File.Exists(a)) return new Uri(a).AbsoluteUri; } catch { } return Toiles.Comprendre(a, null); }
  }
}
