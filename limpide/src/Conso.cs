using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace Limpide {
  /// <summary>Un programme et tous ses processus réunis.</summary>
  class Gourmand { public string Image, Exe = "", Nom, Detail; public long Octets; public double Cpu; public int Nombre; public bool Windows; public List<long> Pids; }

  /// <summary>Ce qui consomme le plus, Windows compris. Les chiffres sont ceux du Gestionnaire des tâches, sans droits administrateur.</summary>
  class Conso {
    [DllImport("ntdll.dll")] static extern int NtQuerySystemInformation(int quoi, IntPtr t, int taille, out int besoin);

    /// <summary>Les processus de Windows que tout le monde voit sans savoir ce que c'est.</summary>
    static readonly Dictionary<string, (string nom, string detail)> Connus = new Dictionary<string, (string, string)>(StringComparer.OrdinalIgnoreCase) {
      ["MsMpEng.exe"] = ("Antivirus Windows Defender", "Il analyse tes fichiers. À laisser tourner."), ["MpDefenderCoreService.exe"] = ("Antivirus Windows Defender, service", "À laisser tourner."), ["NisSrv.exe"] = ("Antivirus Windows Defender, réseau", "À laisser tourner."),
      ["svchost.exe"] = ("Services de Windows", "Réseau, son, mises à jour… tous réunis."), ["dwm.exe"] = ("Affichage de Windows", "Dessine les fenêtres et leurs effets."),
      ["explorer.exe"] = ("Explorateur Windows", "Bureau, dossiers et barre des tâches."), ["System"] = ("Noyau de Windows", "Pilotes et matériel."), ["Registry"] = ("Registre de Windows", "Les réglages gardés en mémoire."),
      ["Memory Compression"] = ("Mémoire compressée", "Ce que Windows a tassé pour gagner de la place. C'est normal."), ["SearchIndexer.exe"] = ("Index de recherche", "Range la liste de tes fichiers pour les trouver vite."),
      ["SearchHost.exe"] = ("Recherche de Windows", "Le menu Démarrer et sa recherche."), ["StartMenuExperienceHost.exe"] = ("Menu Démarrer", null), ["ShellExperienceHost.exe"] = ("Notifications et horloge de Windows", null), ["TextInputHost.exe"] = ("Clavier tactile et émojis", null),
      ["TiWorker.exe"] = ("Installation d'une mise à jour", "S'arrête tout seul quand c'est fini."), ["TrustedInstaller.exe"] = ("Installation d'une mise à jour", "S'arrête tout seul quand c'est fini."), ["MoUsoCoreWorker.exe"] = ("Windows Update", "Cherche les mises à jour."),
      ["CompatTelRunner.exe"] = ("Télémétrie de Microsoft", "Se réduit dans la page Avancé."), ["Widgets.exe"] = ("Widgets", "Se coupe dans la page Avancé."), ["msedgewebview2.exe"] = ("Pages web dans tes applis (WebView2)", "Utilisé par Widgets, Teams, Outlook et d'autres."),
      ["msedge.exe"] = ("Microsoft Edge", "S'il n'est pas ouvert, coupe-le dans la page Avancé."), ["audiodg.exe"] = ("Son de Windows", null), ["csrss.exe"] = ("Cœur de Windows", null), ["lsass.exe"] = ("Connexion et mots de passe", null), ["WmiPrvSE.exe"] = ("Informations sur le matériel", null), ["spoolsv.exe"] = ("Impression", null),
    };

    internal class Releve { public string Image; public long Octets, Temps, Naissance, Parent, Presente; }       // Presente : ce qui est vraiment dans la mémoire vive
    Dictionary<long, Releve> avant; DateTime quand;

    internal static Dictionary<long, Releve> Relever() {
      var l = new Dictionary<long, Releve>();
      if (IntPtr.Size != 8) {                     // Windows 32 bits : la structure est différente, on se contente de la mémoire
        foreach (var p in Process.GetProcesses()) using (p) try { if (p.Id != 0) l[p.Id] = new Releve { Image = p.ProcessName + ".exe", Octets = p.PrivateMemorySize64 }; } catch { }
        return l;
      }
      int n = 1 << 19;
      for (int essai = 0; essai < 6; essai++) {
        var t = Marshal.AllocHGlobal(n);
        try {
          int r = NtQuerySystemInformation(5, t, n, out var besoin);
          if (r == unchecked((int)0xC0000004)) { n = Math.Max(n * 2, besoin + 65536); continue; }
          if (r != 0) return l;
          for (var p = t; ; p += Marshal.ReadInt32(p)) {
            long pid = Marshal.ReadInt64(p, 80); var nom = Marshal.ReadIntPtr(p, 64);
            if (pid != 0) l[pid] = new Releve { Image = nom == IntPtr.Zero ? "System" : Marshal.PtrToStringUni(nom, (ushort)Marshal.ReadInt16(p, 56) / 2), Octets = Marshal.ReadInt64(p, 8), Parent = Marshal.ReadInt64(p, 88), Presente = Marshal.ReadInt64(p, 144), Naissance = Marshal.ReadInt64(p, 32), Temps = Marshal.ReadInt64(p, 40) + Marshal.ReadInt64(p, 48) };
            if (Marshal.ReadInt32(p) == 0) return l;
          }
        } finally { Marshal.FreeHGlobal(t); }
      }
      return l;
    }

    /// <summary>Arrête un programme. Chaque processus est revérifié : Windows redonne vite un numéro libéré à un autre.</summary>
    public static bool Arreter(Gourmand g) {
      bool ok = true;
      foreach (var n in g.Pids) try { if (!string.Equals(Path.GetFileName(Natif.CheminProcessus((uint)n)), g.Image, StringComparison.OrdinalIgnoreCase)) continue; using (var p = Process.GetProcessById((int)n)) p.Kill(); } catch (ArgumentException) { } catch (InvalidOperationException) { } catch { ok = false; }
      return ok;
    }

    /// <summary>Les plus gourmands. Le processeur est mesuré depuis l'appel précédent ; au premier, sur une demi-seconde.</summary>
    public List<Gourmand> Lire(bool parCpu, int combien) {
      if (avant == null) { avant = Relever(); quand = DateTime.UtcNow; System.Threading.Thread.Sleep(500); }
      var ici = Relever(); var t = DateTime.UtcNow; double dispo = Math.Max(1, (t - quand).TotalMilliseconds * 10000 * Environment.ProcessorCount);
      double Part(long pid, Releve r) => avant.TryGetValue(pid, out var a) && a.Naissance == r.Naissance ? Math.Max(0, r.Temps - a.Temps) * 100 / dispo : 0;
      var g = ici.GroupBy(x => x.Value.Image, StringComparer.OrdinalIgnoreCase).Select(x => (pids: x.Select(y => y.Key).ToList(), g: new Gourmand { Image = x.Key, Nombre = x.Count(), Octets = x.Sum(y => y.Value.Octets), Cpu = x.Sum(y => Part(y.Key, y.Value)) }));
      var l = (parCpu ? g.OrderByDescending(x => x.g.Cpu).ThenByDescending(x => x.g.Octets) : g.OrderByDescending(x => x.g.Octets)).Take(combien).ToList();
      avant = ici; quand = t;
      foreach (var x in l) {
        x.g.Pids = x.pids; x.g.Exe = x.pids.Take(8).Select(p => Natif.CheminProcessus((uint)p)).FirstOrDefault(c => c != "") ?? "";
        x.g.Windows = x.g.Exe == "" || x.g.Exe.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows), StringComparison.OrdinalIgnoreCase) || x.g.Exe.IndexOf(@"\Windows Defender", StringComparison.OrdinalIgnoreCase) >= 0 || Connus.ContainsKey(x.g.Image) && x.g.Image != "msedge.exe";
        if (Connus.TryGetValue(x.g.Image, out var c2)) { x.g.Nom = c2.nom; x.g.Detail = c2.detail; }
        else x.g.Nom = x.g.Exe != "" ? Applis.Trouver("", x.g.Exe)?.Nom ?? Applis.NomExe(x.g.Exe) : Path.GetFileNameWithoutExtension(x.g.Image);
      }
      return l.Select(x => x.g).ToList();
    }
  }
}
