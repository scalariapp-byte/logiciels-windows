using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.IO;
using System.Linq;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace Limpide {
  /// <summary>Un problème trouvé, et ce qui le règle.</summary>
  class Souci {
    public string Titre, Detail, Bouton, Admin, Page, Cible; public int Gravite;       // 2 : à régler vite, 1 : à régler, 0 : un conseil
    public Action Faire; public bool Auto => Admin != null;
  }

  /// <summary>Cherche ce qui ne va pas dans Windows. Tout se lit sans droits administrateur ; rien n'est changé sans un clic.</summary>
  static class Problemes {
    [DllImport("kernel32.dll")] static extern ulong GetTickCount64();
    static readonly string WIN = Environment.GetFolderPath(Environment.SpecialFolder.Windows);

    static List<Dictionary<string, object>> W(string quoi, string espace = @"root\cimv2") {
      var l = new List<Dictionary<string, object>>(); var o = new System.Management.EnumerationOptions { Timeout = TimeSpan.FromSeconds(12), ReturnImmediately = true };
      using (var s = new ManagementObjectSearcher(new ManagementScope(espace), new ObjectQuery(quoi), o)) foreach (ManagementObject x in s.Get()) using (x) l.Add(x.Properties.Cast<PropertyData>().ToDictionary(p => p.Name, p => p.Value)); return l;
    }
    static int N(object o) { try { return o == null ? 0 : Convert.ToInt32(o); } catch { return 0; } }
    static object Pc(string cle, string nom) { using (var h = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)) using (var k = h.OpenSubKey(cle)) return k?.GetValue(nom); }
    static bool Cle(string cle) { using (var h = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)) using (var k = h.OpenSubKey(cle)) return k != null; }
    /// <summary>Les événements récents d'un journal, au plus 400.</summary>
    static List<(DateTime quand, List<string> champs)> Journaux(string journal, string source, string numeros, int jours) {
      var l = new List<(DateTime, List<string>)>(); var q = new EventLogQuery(journal, PathType.LogName, $"*[System[Provider[@Name='{source}'] and ({string.Join(" or ", numeros.Split(',').Select(n => "EventID=" + n))}) and TimeCreated[timediff(@SystemTime) <= {jours * 86400000L}]]]") { ReverseDirection = true };
      using (var r = new EventLogReader(q)) for (var e = r.ReadEvent(); e != null && l.Count < 400; e = r.ReadEvent()) using (e) l.Add((e.TimeCreated ?? DateTime.MinValue, e.Properties.Select(p => p.Value?.ToString() ?? "").ToList())); return l;
    }
    static string Fois(int n) => n == 1 ? "une fois" : n + " fois"; static string Go(long o) => Nettoyage.Lisible(o);

    /// <summary>Ceux qui doivent toujours tourner. Windows en arrête beaucoup d'autres exprès, pour économiser.</summary>
    static readonly Dictionary<string, string> Vitaux = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["Audiosrv"] = "le son", ["AudioEndpointBuilder"] = "le son", ["Dhcp"] = "la connexion au réseau", ["Dnscache"] = "l'accès aux sites", ["EventLog"] = "le journal de Windows", ["mpssvc"] = "le pare-feu", ["BFE"] = "le pare-feu", ["CryptSvc"] = "les mises à jour et signatures", ["Schedule"] = "les tâches automatiques", ["nsi"] = "le réseau", ["ProfSvc"] = "l'ouverture de session", ["Winmgmt"] = "les informations du PC" };

    static readonly (string nom, Action<Action<Souci>> voir)[] Examens = {
      ("Disques", a => {
        foreach (var d in W("SELECT FriendlyName, HealthStatus FROM MSFT_PhysicalDisk", @"root\Microsoft\Windows\Storage")) { int h = N(d["HealthStatus"]); if (h == 1 || h == 2) a(new Souci { Gravite = 2, Titre = "Le disque « " + d["FriendlyName"] + " » s'abîme", Detail = "Il prévient lui-même qu'il risque de lâcher. Copie tes fichiers importants ailleurs, puis remplace-le. Aucun logiciel ne peut le réparer.", Bouton = "Sauvegarder", Cible = "control /name Microsoft.FileHistory" }); }
        var n = Journaux("System", "disk", "7,51,52,153", 30).Count; if (n >= 3) a(new Souci { Gravite = 2, Titre = "Windows a du mal à lire un disque", Detail = "Erreurs notées " + Fois(n) + " en 30 jours. Sauvegarde d'abord tes fichiers, puis vérifie le disque et ses câbles.", Bouton = "Vérifier", Admin = "disque" });
        var f = Journaux("System", "Microsoft-Windows-Ntfs", "55", 30).Count + Journaux("System", "Ntfs", "55", 30).Count; if (f > 0) a(new Souci { Gravite = 1, Titre = "Le rangement des fichiers est abîmé", Detail = "Windows l'a noté " + Fois(f) + " en 30 jours. La vérification répare sans toucher à tes fichiers.", Bouton = "Réparer", Admin = "disque" });
      }),
      ("Espace libre", a => { foreach (var d in DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed && d.IsReady)) { bool sys = WIN.StartsWith(d.Name, StringComparison.OrdinalIgnoreCase); long l = d.AvailableFreeSpace; double p = (double)l / d.TotalSize; if (sys ? l < 15L << 30 && p < .15 : p < .03 && l < 10L << 30) a(new Souci { Gravite = sys && l < 5L << 30 ? 2 : 1, Titre = "Le disque " + d.Name.TrimEnd('\\') + " est presque plein", Detail = "Il reste " + Go(l) + " sur " + Go(d.TotalSize) + "." + (sys ? " Windows ralentit et n'arrive plus à se mettre à jour." : ""), Bouton = "Nettoyer", Page = "Nettoyage" }); } }),
      ("Mémoire", a => {
        var m = new Natif.MEMOIRE { dwLength = 64 }; if (Natif.GlobalMemoryStatusEx(ref m) && m.Total > 0) { if (m.dwMemoryLoad >= 88) a(new Souci { Gravite = 1, Titre = "La mémoire est presque pleine", Detail = m.dwMemoryLoad + " % utilisés. Le PC ralentit : ferme ce dont tu ne te sers pas.", Bouton = "Voir qui", Page = "Accueil" }); }
        var g = W("SELECT AutomaticManagedPagefile FROM Win32_ComputerSystem").FirstOrDefault(); if (g != null && g["AutomaticManagedPagefile"] is bool b && !b && W("SELECT Name FROM Win32_PageFileUsage").Count == 0) a(new Souci { Gravite = 1, Titre = "Pas de mémoire de secours", Detail = "Le fichier d'échange est coupé. Quand la mémoire est pleine, les programmes se ferment d'un coup.", Bouton = "Remettre", Admin = "echange" });
      }),
      ("Matériel", a => {
        foreach (var d in W("SELECT Name, ConfigManagerErrorCode FROM Win32_PnPEntity WHERE ConfigManagerErrorCode <> 0")) { int c = N(d["ConfigManagerErrorCode"]); if (c == 22 || c == 45 || c == 24 || c == 47) continue; a(new Souci { Gravite = 1, Titre = "« " + (d["Name"] ?? "Un appareil inconnu") + " » ne marche pas", Detail = c == 28 ? "Il manque son pilote. Windows Update l'a souvent, dans « Mises à jour facultatives »." : c == 43 ? "Il a signalé une panne. Débranche-le et rebranche-le, ou redémarre." : c == 14 ? "Il attend un redémarrage." : "Erreur " + c + " du pilote.", Bouton = c == 28 ? "Chercher" : "Ouvrir", Cible = c == 28 ? "ms-settings:windowsupdate-optionalupdates" : "devmgmt.msc" }); }
        try { double neuf = W("SELECT DesignedCapacity FROM BatteryStaticData", @"root\wmi").Sum(x => (double)N(x["DesignedCapacity"])), plein = W("SELECT FullChargedCapacity FROM BatteryFullChargedCapacity", @"root\wmi").Sum(x => (double)N(x["FullChargedCapacity"])); if (neuf > 0 && plein > 0 && plein / neuf < .6) a(new Souci { Titre = "La batterie est usée", Detail = "Elle ne garde plus que " + Math.Round(plein / neuf * 100) + " % de sa charge d'origine. Seul un remplacement y change quelque chose." }); } catch { }       // pas de batterie
      }),
      ("Plantages", a => {
        var b = Journaux("System", "Microsoft-Windows-WER-SystemErrorReporting", "1001", 30); if (b.Count > 0) a(new Souci { Gravite = b.Count > 2 ? 2 : 1, Titre = "Windows a planté (écran bleu)", Detail = Fois(b.Count).Substring(0, 1).ToUpper() + Fois(b.Count).Substring(1) + " en 30 jours, la dernière le " + b[0].quand.ToString("d MMMM") + (b[0].champs.Count > 0 ? ", code " + b[0].champs[0].Split(' ')[0] : "") + ". Souvent un pilote ou un fichier de Windows abîmé.", Bouton = "Réparer", Admin = "fichiers" });
        else { int c = Journaux("System", "Microsoft-Windows-Kernel-Power", "41", 30).Count; if (c > 1) a(new Souci { Gravite = 1, Titre = "Le PC s'est éteint brutalement", Detail = Fois(c).Substring(0, 1).ToUpper() + Fois(c).Substring(1) + " en 30 jours. Ça peut être une coupure, une surchauffe ou l'alimentation." }); }
        foreach (var g in Journaux("Application", "Application Error", "1000", 14).Where(x => x.champs.Count > 0 && x.champs[0] != "").GroupBy(x => x.champs[0], StringComparer.OrdinalIgnoreCase).Where(g => g.Count() >= 3).OrderByDescending(g => g.Count()).Take(4)) a(new Souci { Gravite = 1, Titre = g.Key + " plante souvent", Detail = g.Count() + " fois en 14 jours. Mets-le à jour ; si ça continue, désinstalle-le puis réinstalle-le.", Bouton = "Mettre à jour", Page = "Mises à jour" });
      }),
      ("Services", a => { foreach (var g in W("SELECT Name, State, StartMode FROM Win32_Service").Where(x => Vitaux.ContainsKey(x["Name"] + "") && x["State"] + "" == "Stopped" && x["StartMode"] + "" != "Manual").GroupBy(x => Vitaux[x["Name"] + ""])) a(new Souci { Gravite = 2, Titre = "Un service de Windows est arrêté", Detail = "Il gère " + g.Key + ". Il devrait toujours tourner.", Bouton = "Relancer", Admin = "services" }); }),
      ("Protection", a => {
        List<Dictionary<string, object>> v; try { v = W("SELECT displayName, productState FROM AntiVirusProduct", @"root\SecurityCenter2"); } catch (ManagementException) { v = null; }       // absent de Windows Server
        if (v != null) { var actifs = v.Where(x => (N(x["productState"]) >> 12 & 0xF) == 1).ToList(); if (actifs.Count == 0) a(new Souci { Gravite = 2, Titre = "Aucun antivirus actif", Detail = "Celui de Windows est gratuit et suffit : rallume-le.", Bouton = "Ouvrir", Cible = "windowsdefender:" }); else if (actifs.All(x => (N(x["productState"]) & 0xF0) != 0)) a(new Souci { Gravite = 1, Titre = "L'antivirus n'est pas à jour", Detail = actifs[0]["displayName"] + " ne connaît pas les derniers virus.", Bouton = "Ouvrir", Cible = "windowsdefender:" }); }
        if (new[] { "StandardProfile", "PublicProfile" }.Any(p => Pc(@"SYSTEM\CurrentControlSet\Services\SharedAccess\Parameters\FirewallPolicy\" + p, "EnableFirewall") is int f && f == 0)) a(new Souci { Gravite = 1, Titre = "Le pare-feu est coupé", Detail = "Les autres appareils du réseau peuvent atteindre ton PC. Ignore ceci si ton antivirus a son propre pare-feu.", Bouton = "Rallumer", Admin = "parefeu" });
      }),
      ("Mises à jour", a => {
        if (Cle(@"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired") || Cle(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending")) a(new Souci { Gravite = 1, Titre = "Une mise à jour attend un redémarrage", Detail = "Elle ne te protège pas encore.", Bouton = "Redémarrer", Faire = () => Barre.Confirmer("Redémarrer le PC maintenant ?", "/r /t 0") });
        var e = Journaux("System", "Microsoft-Windows-WindowsUpdateClient", "20", 14); if (e.Count >= 3) a(new Souci { Gravite = 1, Titre = "Windows n'arrive pas à se mettre à jour", Detail = e.Count + " échecs en 14 jours. Limpide peut vider ce qu'il a mal téléchargé : il recommencera à zéro.", Bouton = "Réparer", Admin = "maj" });
      }),
      ("Internet", a => {
        using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Internet Settings")) if (k?.GetValue("ProxyEnable") is int p && p == 1 && k.GetValue("ProxyServer") is string s && s != "") {
          var m = System.Text.RegularExpressions.Regex.Match(s, @"(?:127\.0\.0\.1|localhost):(\d+)"); bool mort = false; if (m.Success) using (var t = new TcpClient()) try { mort = !t.ConnectAsync("127.0.0.1", int.Parse(m.Groups[1].Value)).Wait(1500); } catch { mort = true; }
          if (mort) a(new Souci { Gravite = 2, Titre = "Internet passe par un programme qui ne répond plus", Detail = "Un proxy (" + s + ") est resté réglé, sans doute par un VPN ou un logiciel disparu. Les sites ne s'ouvrent pas à cause de lui.", Bouton = "Retirer", Faire = () => { using (var w = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Internet Settings")) w.SetValue("ProxyEnable", 0, RegistryValueKind.DWord); } }); }
        if (Centre.TypeReseau() == "coupe") a(new Souci { Gravite = 1, Titre = "Pas de réseau", Detail = "Ce PC n'est relié à aucune box. Vérifie le câble ou le Wi-Fi.", Bouton = "Ouvrir", Cible = "ms-settings:network-status" }); else { bool ok = false; try { ok = Dns.GetHostAddressesAsync("www.msftconnecttest.com").Wait(6000); } catch { } if (!ok) a(new Souci { Gravite = 1, Titre = "Le réseau marche, mais pas les sites", Detail = "La box répond, les noms de sites ne sont pas trouvés.", Bouton = "Réparer", Admin = "dns" }); }
      }),
      ("Vitesse", a => {
        int n = Demarrage.Lister().Count(x => x.Actif); if (n > 7) a(new Souci { Titre = n + " programmes se lancent avec Windows", Detail = "C'est ce qui ralentit le plus l'allumage.", Bouton = "Choisir", Page = "Démarrage" });
        var j = GetTickCount64() / 86400000; if (j >= 14) a(new Souci { Titre = "Windows tourne depuis " + j + " jours", Detail = "Un vrai redémarrage vide la mémoire et finit les mises à jour. Éteindre ne suffit pas, à cause du démarrage rapide.", Bouton = "Redémarrer", Faire = () => Barre.Confirmer("Redémarrer le PC maintenant ?", "/r /t 0") });
        if (Pc(@"SYSTEM\CurrentControlSet\Control\FileSystem", "DisableDeleteNotification") is int t && t == 1) a(new Souci { Gravite = 1, Titre = "L'entretien du SSD est coupé", Detail = "Sans TRIM, un SSD ralentit avec le temps.", Bouton = "Remettre", Admin = "trim" });
        if (System.Windows.SystemParameters.PowerLineStatus == System.Windows.PowerLineStatus.Online && Pc(@"SYSTEM\CurrentControlSet\Control\Power\User\PowerSchemes", "ActivePowerScheme") + "" == "a1841308-3541-4fab-bc81-f71556f20b4a") a(new Souci { Titre = "Le PC est bridé en mode économie", Detail = "Il est branché, mais Windows limite sa vitesse.", Bouton = "Mode normal", Faire = () => { using (var p = Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "powercfg.exe"), "/setactive 381b4222-f694-41f0-9685-ff5bb260df2e") { UseShellExecute = false, CreateNoWindow = true })) p.WaitForExit(5000); } });
      }),
    };
    public static int Combien => Examens.Length;
    /// <summary>Tous les examens en même temps. Un examen impossible sur ce PC est nommé, pas passé sous silence.</summary>
    public static async Task<(List<Souci> trouves, List<string> rates)> Chercher() {
      var l = new List<Souci>(); var r = new List<string>(); await Task.WhenAll(Examens.Select(x => Task.Run(() => { try { x.voir(s => { lock (l) l.Add(s); }); } catch (Exception e) { lock (r) r.Add(x.nom); pourquoi += x.nom + " : " + e.Message + " "; } }))); return (l.OrderByDescending(s => s.Gravite).ThenBy(s => s.Titre).ToList(), r);
    }
    public static string pourquoi = "";

    // ---- Côté administrateur : une liste fermée ----
    static readonly Dictionary<string, Func<bool>> Gestes = new Dictionary<string, Func<bool>> {
      ["parefeu"] = () => L("netsh.exe", "advfirewall set allprofiles state on", 30), ["dns"] = () => { bool ok = L("ipconfig.exe", "/flushdns", 30); L("ipconfig.exe", "/renew", 60); return ok; }, ["trim"] = () => L("fsutil.exe", "behavior set DisableDeleteNotify 0", 30),
      ["echange"] = () => { foreach (ManagementObject o in new ManagementObjectSearcher("SELECT * FROM Win32_ComputerSystem").Get()) using (o) { o.Scope.Options.EnablePrivileges = true; o["AutomaticManagedPagefile"] = true; o.Put(); } return true; },
      ["services"] = () => { bool ok = true; foreach (var x in W("SELECT Name, State, StartMode FROM Win32_Service").Where(x => Vitaux.ContainsKey(x["Name"] + "") && x["State"] + "" == "Stopped" && x["StartMode"] + "" != "Manual")) { if (x["StartMode"] + "" == "Disabled") L("sc.exe", "config " + x["Name"] + " start= auto", 20); ok &= L("sc.exe", "start " + x["Name"], 30); } return ok; },
    };
    static bool L(string exe, string a, int s) { using (var p = Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, exe), a) { UseShellExecute = false, CreateNoWindow = true })) return p.WaitForExit(s * 1000) && p.ExitCode == 0; }
    public static bool Executer(string liste) { bool ok = true; foreach (var x in liste.Split('+')) ok &= Gestes.TryGetValue(x, out var g) && g(); return ok; }
    /// <summary>Les réparations longues se font dans leur fenêtre, pour qu'on les voie avancer.</summary>
    public static Outil Long(string id) => Pannes.FirstOrDefault(o => o.Id == id);
    public static bool Rapide(string id) => Gestes.ContainsKey(id);

    const string S32 = @"%SystemRoot%\System32\";
    /// <summary>Par ce qu'on constate, pas par le nom de l'outil.</summary>
    public static readonly List<Outil> Pannes = new List<Outil> {
      new Outil { Id = "fichiers", Titre = "Windows bugue ou plante", Detail = "Compare Windows à l'original et remplace ce qui est abîmé. 10 à 30 minutes, avec internet.", Bouton = "Réparer", Ordre = "DISM /Online /Cleanup-Image /RestoreHealth & sfc /scannow" },
      new Outil { Id = "maj", Titre = "Windows Update échoue", Detail = "Vide ce qu'il a mal téléchargé. L'historique affiché repart de zéro, rien n'est désinstallé.", Bouton = "Réparer", Ordre = @"net stop wuauserv & net stop bits & net stop cryptsvc & rd /s /q %SystemRoot%\SoftwareDistribution.limpide 2>nul & ren %SystemRoot%\SoftwareDistribution SoftwareDistribution.limpide & net start cryptsvc & net start bits & net start wuauserv & rd /s /q %SystemRoot%\SoftwareDistribution.limpide 2>nul & echo. & echo Relance maintenant la recherche dans Windows Update." },
      new Outil { Id = "internet", Titre = "Pas d'internet", Detail = "Remet à neuf la couche réseau. Redémarre ensuite ; certains VPN devront être réinstallés.", Bouton = "Réparer", Ordre = "ipconfig /flushdns & netsh winsock reset & netsh int ip reset" },
      new Outil { Id = "son", Titre = "Plus de son", Detail = "Relance le son de Windows. Les vidéos en cours se coupent un instant.", Bouton = "Relancer", Ordre = "net stop Audiosrv /y & net stop AudioEndpointBuilder /y & net start AudioEndpointBuilder & net start Audiosrv" },
      new Outil { Id = "imprimante", Titre = "L'imprimante est bloquée", Detail = "Annule les impressions en attente et relance l'impression.", Bouton = "Débloquer", Ordre = @"net stop spooler & del /q /f %SystemRoot%\System32\spool\PRINTERS\*.* & net start spooler" },
      new Outil { Id = "disque", Titre = "Des fichiers sont illisibles", Detail = "Vérifie le disque de Windows et répare ce qu'il peut sans redémarrer.", Bouton = "Vérifier", Ordre = "chkdsk %SystemDrive% /scan" },
      new Outil { Id = "store", Titre = "Le Microsoft Store ne marche plus", Detail = "Vide sa mémoire. Tes applis restent.", Bouton = "Réparer", Programme = "wsreset.exe", Simple = true },
      new Outil { Id = "icones", Titre = "Des icônes sont blanches ou fausses", Detail = "Windows les redessine. Le bureau disparaît une seconde.", Bouton = "Refaire", Programme = "ie4uinit.exe", Options = "-show", Simple = true },
    }.Where(o => o.Programme == null || File.Exists(Path.Combine(Environment.SystemDirectory, o.Programme))).ToList();
  }
}
