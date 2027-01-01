using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace Limpide {
  /// <summary>Un type de fichiers qu'on peut supprimer sans rien perdre.</summary>
  class Poste {
    public string Titre, Detail, Bloque; public bool Coche = true, Corbeille; public long Taille; public TimeSpan Age = TimeSpan.Zero;
    public List<string> Dossiers = new List<string>();
  }

  static class Nettoyage {
    static string Local => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

    public static List<Poste> Postes() {
      var l = new List<Poste> {
        new Poste { Titre = "Fichiers temporaires", Detail = "Restes d'installations et de programmes, vieux de plus d'un jour.", Age = TimeSpan.FromDays(1), Dossiers = { Path.GetTempPath() } },
        new Poste { Titre = "Rapports de plantage", Detail = "Copies de mémoire laissées par les programmes qui ont planté.", Dossiers = { Path.Combine(Local, "CrashDumps"), Path.Combine(Local, @"Microsoft\Windows\WER\ReportArchive"), Path.Combine(Local, @"Microsoft\Windows\WER\ReportQueue") } },
      };
      foreach (var n in new[] { ("Chrome", @"Google\Chrome\User Data", "chrome"), ("Edge", @"Microsoft\Edge\User Data", "msedge"), ("Brave", @"BraveSoftware\Brave-Browser\User Data", "brave"), ("Firefox", @"Mozilla\Firefox\Profiles", "firefox") }) {
        var racine = Path.Combine(Local, n.Item2);
        if (!Directory.Exists(racine)) continue;
        var d = new List<string>();
        foreach (var profil in Sous(racine))
          foreach (var c in new[] { @"Cache\Cache_Data", @"Code Cache", "GPUCache", "cache2" }) { var p = Path.Combine(profil, c); if (Directory.Exists(p)) d.Add(p); }
        if (d.Count == 0) continue;
        bool ouvert = Process.GetProcessesByName(n.Item3).Length > 0;
        l.Add(new Poste { Titre = "Cache de " + n.Item1, Detail = "Copies de pages web. Tes mots de passe, favoris et onglets ne bougent pas.", Dossiers = d, Bloque = ouvert ? $"Ferme {n.Item1} pour pouvoir le vider." : null, Coche = !ouvert });
      }
      var roam = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData); void Cache(string titre, string detail, string programme, params string[] d) { var la = d.Where(Directory.Exists).ToList(); if (la.Count == 0) return; bool ouvert = programme != null && Process.GetProcessesByName(programme).Length > 0; l.Add(new Poste { Titre = titre, Detail = detail, Dossiers = la, Bloque = ouvert ? "Ferme " + titre.Substring(9) + " pour pouvoir le vider." : null, Coche = !ouvert }); }
      Cache("Caches des jeux et de la 3D", "La carte graphique les refait. Le premier lancement d'un jeu peut être un peu plus long.", null, Path.Combine(Local, "D3DSCache"), Path.Combine(Local, @"NVIDIA\DXCache"), Path.Combine(Local, @"NVIDIA\GLCache"), Path.Combine(Local, @"AMD\DxCache"), Path.Combine(Local, @"AMD\DxcCache"));
      Cache("Cache de Discord", "Images déjà vues. Tes messages ne bougent pas.", "Discord", Path.Combine(roam, @"discord\Cache\Cache_Data"), Path.Combine(roam, @"discord\Code Cache"), Path.Combine(roam, @"discord\GPUCache"));
      Cache("Cache de Teams", "Images déjà vues. Tes messages ne bougent pas.", "Teams", Path.Combine(roam, @"Microsoft\Teams\Cache"), Path.Combine(roam, @"Microsoft\Teams\Code Cache"), Path.Combine(roam, @"Microsoft\Teams\GPUCache"));
      Cache("Cache web de Windows", "Copies de pages gardées par Windows et les vieux programmes.", null, Path.Combine(Local, @"Microsoft\Windows\INetCache\IE"));
      l.Add(new Poste { Titre = "Corbeille", Detail = "Ce que tu as déjà supprimé. Après ça, plus de retour possible.", Corbeille = true, Coche = false });
      return l;
    }

    static IEnumerable<string> Sous(string d) { try { return Directory.GetDirectories(d); } catch { return new string[0]; } }

    public static void Mesurer(Poste p) {
      if (p.Corbeille) {
        var c = new Natif.CORBEILLE { cbSize = Marshal.SizeOf(typeof(Natif.CORBEILLE)) };
        p.Taille = Natif.SHQueryRecycleBin(null, ref c) == 0 ? c.Taille : 0;
      } else p.Taille = p.Dossiers.Sum(d => Parcourir(d, p.Age, false));
    }

    /// <summary>Supprime et renvoie le nombre d'octets vraiment libérés (les fichiers utilisés sont laissés).</summary>
    public static long Nettoyer(Poste p) {
      if (p.Bloque != null) return 0;
      if (p.Corbeille) { var t = p.Taille; return Natif.SHEmptyRecycleBin(IntPtr.Zero, null, 7) == 0 ? t : 0; }
      return p.Dossiers.Sum(d => Parcourir(d, p.Age, true));
    }

    /// <summary>Additionne (ou supprime) les fichiers assez vieux. Ne suit jamais un lien vers un autre dossier.</summary>
    public static long Parcourir(string dossier, TimeSpan age, bool supprimer) {
      long total = 0; FileSystemInfo[] contenu;
      try {
        var d = new DirectoryInfo(dossier);
        if (!d.Exists || (d.Attributes & FileAttributes.ReparsePoint) != 0) return 0;
        contenu = d.GetFileSystemInfos();
      } catch { return 0; }
      foreach (var x in contenu) {
        try {
          if ((x.Attributes & FileAttributes.ReparsePoint) != 0) continue;
          var recent = x.LastWriteTimeUtc > x.CreationTimeUtc ? x.LastWriteTimeUtc : x.CreationTimeUtc;
          bool vieux = DateTime.UtcNow - recent >= age;       // lu avant de descendre : vider un dossier change sa date
          if (x is FileInfo f) {
            if (!vieux) continue;
            long t = f.Length;
            if (supprimer) { if (f.IsReadOnly) f.IsReadOnly = false; f.Delete(); }
            total += t;
          } else {
            total += Parcourir(x.FullName, age, supprimer);
            if (supprimer && vieux && Directory.GetFileSystemEntries(x.FullName).Length == 0) Directory.Delete(x.FullName);
          }
        } catch { }   // fichier ouvert par un programme, ou protégé : on passe au suivant
      }
      return total;
    }

    public static string Lisible(long o) {
      if (o < 1024) return o + " o";
      string[] u = { "Ko", "Mo", "Go", "To" }; double v = o; int i = -1;
      do { v /= 1024; i++; } while (v >= 1000 && i < 3);
      return v.ToString(v < 10 ? "0.#" : "0") + " " + u[i];
    }
  }
}
