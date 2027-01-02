using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace Limpide {
  /// <summary>Un composant branché et son pilote.</summary>
  class Composant { public string Nom, Genre, Version, Editeur, Id, Cible; public DateTime Date; public bool Generique => Editeur == "Microsoft"; }
  /// <summary>Un pilote proposé par Windows Update. Ancien : celui du PC est plus récent. Interne : un programme gravé dans la machine, à part.</summary>
  class Pilote { public string Id, Nom, Genre, Version, Avant, Materiel; public DateTime Date; public long Taille; public bool Ancien, Interne; }

  /// <summary>
  /// Les pilotes, seulement par Windows Update : ils sont signés, testés par Microsoft et choisis pour ce matériel. Les sites de « pilotes gratuits » n'ont pas leur place ici.
  /// La recherche ne demande rien ; l'installation passe par Limpide en administrateur, qui ne reçoit que des numéros.
  /// </summary>
  static class Pilotes {
    const int MAX = 20;       // un bit par pilote dans la réponse de l'installation
    static readonly (string classe, string genre)[] Genres = { ("{4d36e968-e325-11ce-bfc1-08002be10318}", "Carte graphique"), ("{4d36e96c-e325-11ce-bfc1-08002be10318}", "Son"), ("{4d36e972-e325-11ce-bfc1-08002be10318}", "Réseau"), ("{e0cbf06c-cd8b-4647-bb8a-263b43f0f974}", "Bluetooth"), ("{ca3e7ab9-b4c3-4ae6-8251-579ef933890f}", "Caméra"), ("{4d36e97d-e325-11ce-bfc1-08002be10318}", "Carte mère") };
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_ID_List_SizeW(out int n, string filtre, int quoi);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_ID_ListW(string filtre, char[] t, int n, int quoi);

    // ---- Ce qui est dans le PC : lu dans le registre, sans attendre ----
    public static List<Composant> Presents() {
      var l = new List<Composant>(); using (var pc = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)) foreach (var (classe, genre) in Genres) {
        const int PRESENT = 0x100, CLASSE = 0x200; if (CM_Get_Device_ID_List_SizeW(out int n, classe, PRESENT | CLASSE) != 0 || n < 2) continue; var t = new char[n]; if (CM_Get_Device_ID_ListW(classe, t, n, PRESENT | CLASSE) != 0) continue;
        foreach (var id in new string(t).Split(new[] { '\0' }, StringSplitOptions.RemoveEmptyEntries)) try {
          using (var e = pc.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\" + id)) using (var k = e?.GetValue("Driver") is string d ? pc.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\" + d) : null) {
            if (k == null) continue; DateTime.TryParseExact(k.GetValue("DriverDate") as string ?? "", "M-d-yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var q);
            l.Add(new Composant { Nom = Propre(e.GetValue("FriendlyName") as string ?? k.GetValue("DriverDesc") as string ?? "Composant"), Genre = genre, Version = k.GetValue("DriverVersion") as string ?? "", Editeur = k.GetValue("ProviderName") as string ?? "", Date = q, Id = id, Cible = k.GetValue("MatchingDeviceId") as string ?? "" });
          }
        } catch { }       // un appareil qu'on vient de débrancher
      }
      return l;
    }
    /// <summary>Ce qui mérite une ligne : ni les pièces virtuelles de Windows, ni deux fois la même.</summary>
    public static List<Composant> Montres(List<Composant> l) => l.Where(c => c.Genre != "Carte mère" && Physique(c.Id)).GroupBy(c => c.Genre + c.Nom).Select(g => g.First()).ToList();
    static bool Physique(string id) => Regex.IsMatch(id ?? "", @"^(PCI|USB|HDAUDIO|INTELAUDIO|SDIO|VMBUS|ACPI|PCIE)\\", RegexOptions.IgnoreCase);
    static string Propre(string t) { int i = t.LastIndexOf(';'); return (i >= 0 ? t.Substring(i + 1) : t).Trim(); }

    // ---- Chercher ----
    static string Texte(object o, string nom) { try { return o.Lire(nom) as string ?? ""; } catch { return ""; } }
    static IEnumerable<object> Suite(object c) { int n = Convert.ToInt32(c.Lire("Count")); for (int i = 0; i < n; i++) yield return c.GetType().InvokeMember("Item", BindingFlags.GetProperty, null, c, new object[] { i }); }
    static object Session() { var s = Com.Creer("Microsoft.Update.Session"); s.Poser("ClientApplicationID", "Limpide"); return s; }
    /// <summary>Les pilotes « facultatifs » sont rangés à part, et c'est là que Windows cache presque tout.</summary>
    static readonly string[] Ou = { "IsInstalled=0 and Type='Driver'", "IsInstalled=0 and Type='Driver' and DeploymentAction='OptionalInstallation'" };
    /// <summary>Et les mises à jour de Windows lui-même, par le même chemin.</summary>
    static readonly string[] OuWindows = { "IsInstalled=0 and Type='Software' and IsHidden=0" };
    static List<object> Proposes(object session, bool windows = false) {
      var l = new List<object>(); var vus = new HashSet<string>(); Exception rate = null; int ok = 0;
      foreach (var q in windows ? OuWindows : Ou) try { foreach (var u in Suite(session.Appel("CreateUpdateSearcher").Appel("Search", q).Lire("Updates"))) if (vus.Add(Numero(u))) l.Add(u); ok++; } catch (Exception e) { rate = e.InnerException ?? e; }
      if (ok == 0) throw rate; return l;
    }
    static string Numero(object u) => (string)u.Lire("Identity").Lire("UpdateID");
    public static Task<List<Pilote>> Chercher() => Task.Run(() => {
      var ici = Presents(); return Proposes(Session()).Select(u => { object d = null, t = null; try { d = u.Lire("DriverVerDate"); } catch { } try { t = u.Lire("MaxDownloadSize"); } catch { }
        return Comparer(new Pilote { Id = Numero(u), Nom = Texte(u, "DriverModel"), Genre = Texte(u, "DriverClass"), Version = Version(Texte(u, "Title")), Materiel = Texte(u, "DriverHardwareID"), Date = d is DateTime q ? q : DateTime.MinValue, Taille = t == null ? 0 : (long)Convert.ToDecimal(t) }, Texte(u, "Title"), ici); }).OrderBy(p => p.Ancien).ThenBy(p => p.Interne).ThenBy(p => p.Nom).ToList();
    });
    public static Task<List<Pilote>> ChercherWindows() => Task.Run(() => Proposes(Session(), true).Select(u => { object t = null; try { t = u.Lire("MaxDownloadSize"); } catch { } var (nom, genre) = Simple(Texte(u, "Title")); return new Pilote { Id = Numero(u), Nom = nom, Genre = genre, Version = "", Taille = t == null ? 0 : (long)Convert.ToDecimal(t) }; }).ToList());
    /// <summary>« 2027-01 Mise à jour cumulative pour Windows 11… (KB5050000) » : ce que c'est, en clair.</summary>
    internal static (string nom, string genre) Simple(string titre) {
      titre = titre ?? ""; bool A(string m) => Regex.IsMatch(titre, m, RegexOptions.IgnoreCase); var net = Regex.Replace(titre, @"\s*\((KB\d+|\d+(\.\d+)+)\)|^\d{4}-\d{2}\s+", "").Trim();
      return (net == "" ? "Mise à jour" : net, A("Defender|Security Intelligence|veille de sécurité") ? "Antivirus" : A("suppression de logiciels malveillants|Malicious Software Removal") ? "Nettoyage des virus" : A(@"\.NET") ? "Pour les logiciels" : A("cumulative") ? "Sécurité et corrections" : "");
    }
    /// <summary>« Intel - net - 22.1.2.3 » ou « Realtek Audio Driver (6.0.1.2) » : le numéro est toujours le dernier.</summary>
    internal static string Version(string titre) { var m = Regex.Matches(titre ?? "", @"\d+(\.\d+){1,3}"); return m.Count == 0 ? "" : m[m.Count - 1].Value; }
    internal static Pilote Comparer(Pilote p, string titre, List<Composant> ici) {
      if (p.Nom == "") p.Nom = titre; p.Interne = p.Genre.Equals("Firmware", StringComparison.OrdinalIgnoreCase) || Regex.IsMatch(titre ?? "", @"\b(firmware|BIOS|UEFI)\b", RegexOptions.IgnoreCase);
      var c = p.Materiel == "" ? null : ici.FirstOrDefault(x => Meme(x.Cible, p.Materiel)) ?? ici.FirstOrDefault(x => Meme(x.Id, p.Materiel)); if (c != null) { p.Avant = c.Version; p.Genre = c.Genre; } else p.Genre = p.Interne ? "Gravé dans la machine" : Clair(p.Genre);
      // Windows propose parfois le pilote d'origine du PC alors qu'un plus récent vient du fabricant
      if (c != null && !c.Generique) p.Ancien = System.Version.TryParse(p.Version, out var a) && System.Version.TryParse(c.Version, out var b) && a.Major == b.Major ? a <= b : p.Date > DateTime.MinValue && c.Date > DateTime.MinValue && p.Date <= c.Date;
      return p;
    }
    /// <summary>Le nom que Windows Update donne au genre, en clair ; inconnu, on n'en dit rien.</summary>
    static string Clair(string g) { switch ((g ?? "").ToLowerInvariant()) { case "display": case "video": return "Carte graphique"; case "media": case "sound": case "audioendpoint": return "Son"; case "net": case "networking": return "Réseau"; case "bluetooth": return "Bluetooth"; case "camera": case "image": return "Caméra ou scanner"; case "printer": return "Imprimante"; case "monitor": return "Écran"; case "system": return "Carte mère"; case "hidclass": case "mouse": case "keyboard": return "Clavier, souris ou manette"; default: return ""; } }
    /// <summary>Le même matériel, même si l'un des deux numéros est plus précis que l'autre.</summary>
    static bool Meme(string a, string b) { a = (a ?? "").ToLowerInvariant(); b = (b ?? "").ToLowerInvariant(); if (a == "" || b == "") return false; bool D(string x, string y) => x.StartsWith(y) && (x.Length == y.Length || x[y.Length] == '&' || x[y.Length] == '\\'); return D(a, b) || D(b, a); }
    public static string Expliquer(Exception e) {
      e = e.InnerException ?? e; switch ((uint)e.HResult) { case 0x80070422: return "Windows Update est coupé sur ce PC."; case 0x8024002E: case 0x80240438: return "Ce PC est géré par une entreprise, qui choisit ses mises à jour."; default: return "Windows Update n'a pas répondu. Vérifie ta connexion."; }
    }

    // ---- Installer, côté utilisateur ----
    public class Bilan { public HashSet<string> Faits = new HashSet<string>(); public bool Refuse, Redemarrer, Photo; }
    const int REDEMARRER = 1 << MAX, PHOTO = 1 << MAX + 1, FINI = 1 << MAX + 2;
    /// <summary>Un seul accord de Windows pour tous.</summary>
    public static async Task<Bilan> Installer(List<Pilote> l, bool windows = false) {
      var b = new Bilan(); l = l.Take(MAX).ToList(); if (l.Count == 0) return b;
      try { using (var p = Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, "--admin " + (windows ? "majwindows:" : "pilotes:") + string.Join(",", l.Select(x => x.Id))) { Verb = "runas", UseShellExecute = true })) { await Task.Run(() => p.WaitForExit()); Lire(p.ExitCode, l, b); } } catch (System.ComponentModel.Win32Exception) { b.Refuse = true; } return b;
    }
    internal static void Lire(int code, List<Pilote> l, Bilan b) { if (code < 0 || (code & FINI) == 0) return; b.Redemarrer = (code & REDEMARRER) != 0; b.Photo = (code & PHOTO) != 0; for (int i = 0; i < l.Count; i++) if ((code & 1 << i) != 0) b.Faits.Add(l[i].Id); }

    // ---- Installer, côté administrateur ----
    /// <summary>Seulement des numéros de Windows Update ; tout le reste est refusé.</summary>
    internal static List<string> Numeros(string quoi) { var l = quoi.Split(','); return l.Length <= MAX && l.All(x => Regex.IsMatch(x, @"\A[0-9a-fA-F]{8}(-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12}\z")) ? l.ToList() : null; }
    public static int Poser(string quoi, bool windows = false) {
      var l = Numeros(quoi); if (l == null) return 0; int r = Photo() ? PHOTO : 0;
      try {
        var s = Session(); var offerts = Proposes(s, windows); for (int i = 0; i < l.Count; i++) try {
          var u = offerts.FirstOrDefault(x => Numero(x).Equals(l[i], StringComparison.OrdinalIgnoreCase)); if (u == null) continue; if (!(bool)u.Lire("EulaAccepted")) u.Appel("AcceptEula");
          var c = Com.Creer("Microsoft.Update.UpdateColl"); c.Appel("Add", u); var t = s.Appel("CreateUpdateDownloader"); t.Poser("Updates", c); if (Convert.ToInt32(t.Appel("Download").Lire("ResultCode")) > 3) continue;
          var p = s.Appel("CreateUpdateInstaller"); p.Poser("Updates", c); p.Poser("AllowSourcePrompts", false); var b = p.Appel("Install"); int code = Convert.ToInt32(b.Lire("ResultCode")); if (code == 2 || code == 3) r |= 1 << i; if ((bool)b.Lire("RebootRequired")) r |= REDEMARRER;
        } catch (Exception e) { Journal.Note("pilote " + l[i], e.InnerException ?? e); }       // un pilote refusé n'empêche pas les autres
      } catch (Exception e) { Journal.Note("pilotes", e.InnerException ?? e); return 0; }
      return r | FINI;
    }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode, Pack = 1)] struct POINT { public int evenement, genre; public long suite; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string nom; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] struct ETAT { public int code; public long suite; }
    [DllImport("srclient.dll", CharSet = CharSet.Unicode)] static extern bool SRSetRestorePointW(ref POINT p, out ETAT e);
    /// <summary>Un point de restauration, si la protection du système est allumée.</summary>
    static bool Photo() { try { var p = new POINT { evenement = 100, genre = 10, nom = "Limpide, avant une mise à jour" }; if (!SRSetRestorePointW(ref p, out var e) || e.code != 0) return false; p.evenement = 101; p.suite = e.suite; SRSetRestorePointW(ref p, out e); return true; } catch { return false; } }

    // ---- Les fabricants ----
    /// <summary>Pour les jeux, le fabricant de la carte graphique a souvent plusieurs mois d'avance sur Windows Update.</summary>
    public static (string nom, string page)? Fabricant(string id) {
      var v = Regex.Match(id ?? "", @"VEN_(\w{4})", RegexOptions.IgnoreCase).Groups[1].Value.ToUpperInvariant(); return v == "10DE" ? ("NVIDIA", "https://www.nvidia.com/Download/index.aspx") : v == "1002" ? ("AMD", "https://www.amd.com/en/support/download/drivers.html") : v == "8086" ? ("Intel", "https://www.intel.com/content/www/us/en/support/detect.html") : ((string, string)?)null;
    }
    static readonly (string marque, string nom, string page)[] Marques = { ("dell", "Dell", "https://www.dell.com/support/drivers"), ("alienware", "Alienware", "https://www.dell.com/support/drivers"), ("hp", "HP", "https://support.hp.com/fr-fr/drivers"), ("hewlett", "HP", "https://support.hp.com/fr-fr/drivers"), ("lenovo", "Lenovo", "https://pcsupport.lenovo.com"), ("asus", "ASUS", "https://www.asus.com/fr/support/download-center/"), ("acer", "Acer", "https://www.acer.com/support"), ("micro-star", "MSI", "https://www.msi.com/support/download"), ("msi", "MSI", "https://www.msi.com/support/download") };
    internal static (string nom, string page)? Marque(string fabricant) { foreach (var m in Marques) if ((fabricant ?? "").Trim().StartsWith(m.marque, StringComparison.OrdinalIgnoreCase)) return (m.nom, m.page); return null; }
    public static (string nom, string page)? CePc() { using (var k = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\BIOS")) return Marque(k?.GetValue("SystemManufacturer") as string); }
  }
}
