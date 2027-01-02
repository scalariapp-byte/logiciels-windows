using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace Limpide {
  /// <summary>L'appli qui manque à ce PC, avec la raison. Tout se décide ici : rien n'est envoyé, et on ne regarde que la fin du nom des fichiers.</summary>
  static class Conseils {
    public class Conseil { public Produit P; public string Pourquoi; }
    class Regle { public string Nom, Besoin; public string[] Deja, Fins; public bool Toujours; }
    /// <summary>« Deja » : une appli qui rend déjà ce service. « Toujours » : utile à tout le monde, même sans fichier concerné.</summary>
    static readonly Regle[] Regles = {
      R("7-Zip", "Pour ouvrir toutes les archives", "7zip winrar nanazip peazip bandizip", "rar 7z", true),
      R("VLC", "Pour lire n'importe quelle vidéo", "vlc vlcmediaplayer mpchc mpcbe potplayer kodi smplayer mpv", "mkv avi flv vob ts m2ts ogv", true),
      R("LibreOffice", "Pour écrire et faire des tableaux", "libreoffice onlyoffice microsoft365 microsoftoffice office openoffice wpsoffice word excel", "docx doc xlsx xls pptx ppt odt ods", true),
      R("calibre", "Pour lire tes livres", "calibre kindle kobo adobedigital", "epub mobi azw3 fb2"),
      R("qBittorrent", "Pour ouvrir tes .torrent", "qbittorrent utorrent bittorrent deluge transmission", "torrent"),
      R("GIMP", "Pour ouvrir tes images Photoshop", "gimp photoshop affinity photopea krita", "psd xcf"),
      R("Krita", "Pour ouvrir tes dessins", "krita", "kra"),
      R("Blender", "Pour ouvrir tes objets en 3D", "blender", "blend fbx obj"),
      R("Shotcut", "Pour ouvrir tes montages", "shotcut kdenlive", "mlt"),
    };
    static Regle R(string nom, string besoin, string deja, string fins, bool toujours = false) => new Regle { Nom = nom, Besoin = besoin, Deja = deja.Split(' '), Fins = fins.Split(' ').Select(x => "." + x).ToArray(), Toujours = toujours };
    static Produit Choix(string nom) => Rayons.Choix.First(p => p.Nom == nom);
    public static string Plat(string n) => Regex.Replace(Applis.Simplifier(n ?? ""), "[^a-z0-9]", "");

    /// <summary>poses : ce qui est installé. fins : combien de fichiers de chaque sorte. ouvrable : Windows a-t-il déjà de quoi l'ouvrir ?</summary>
    public static List<Conseil> Trouver(ICollection<string> poses, IDictionary<string, int> fins, Func<string, bool> ouvrable, ICollection<string> refus) {
      var l = new List<(Conseil c, int n)>(); bool A(string x) => x.Length < 5 ? poses.Contains(x) : poses.Any(p => p.StartsWith(x));
      foreach (var r in Regles) {
        var p = Choix(r.Nom); if (refus.Contains(p.Id) || A(p.Cle) || r.Deja.Any(A)) continue;
        var f = r.Fins.Where(x => fins.ContainsKey(x) && !ouvrable(x)).OrderByDescending(x => fins[x]).ToList(); int n = f.Sum(x => fins[x]); if (n == 0 && !r.Toujours) continue;
        l.Add((new Conseil { P = p, Pourquoi = n == 0 ? r.Besoin + "." : "Tu as " + (n == 1 ? "un fichier " + f[0] + " que rien n'ouvre" : n + " fichiers " + string.Join(" et ", f.Take(2)) + " que rien n'ouvre") + "." }, n == 0 ? 0 : 1000 + n));
      }
      var b = new[] { "steam", "epicgameslauncher", "goggalaxy", "ubisoftconnect", "eaapp", "battlenet", "amazongames" }.Count(A); var j = Choix("Playnite"); if (b > 1 && !A(j.Cle) && !refus.Contains(j.Id)) l.Add((new Conseil { P = j, Pourquoi = "Tes jeux viennent de " + b + " boutiques : il les range au même endroit." }, 500));
      return l.OrderByDescending(x => x.n).Select(x => x.c).Take(4).ToList();
    }

    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)] static extern int AssocQueryString(int f, int quoi, string fin, string extra, StringBuilder o, ref uint n);
    /// <summary>Un programme est-il choisi pour cette sorte de fichier ? La fenêtre « Comment ouvrir ce fichier » ne compte pas.</summary>
    public static bool Ouvrable(string fin) { uint n = 600; var o = new StringBuilder(600); return AssocQueryString(0, 2, fin, null, o, ref n) == 0 && !o.ToString().EndsWith("OpenWith.exe", StringComparison.OrdinalIgnoreCase) && o.Length > 0; }
    /// <summary>L'appli à proposer pour ce fichier, si rien ne l'ouvre.</summary>
    public static Produit Pour(string chemin) { var f = Path.GetExtension(chemin).ToLowerInvariant(); var r = f == "" ? null : Regles.FirstOrDefault(x => x.Fins.Contains(f)); return r == null || Ouvrable(f) ? null : Choix(r.Nom); }

    static List<Conseil> liste; static DateTime lu;
    /// <summary>Un coup d'œil au bureau, aux téléchargements et aux documents, sans descendre dans les sous-dossiers. Gardé une heure.</summary>
    public static Task<List<Conseil>> Lire(bool neuf = false) => Task.Run(() => {
      if (!neuf && liste != null && (DateTime.Now - lu).TotalHours < 1) return liste; var fins = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
      foreach (var d in new[] { Inutile.Telechargements, Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) }.Distinct()) try { foreach (var f in Directory.EnumerateFiles(d).Take(4000)) { var x = Path.GetExtension(f).ToLowerInvariant(); fins.TryGetValue(x, out int k); fins[x] = k + 1; } } catch { }
      var poses = new HashSet<string>(Installe.Lister().Select(x => x.Nom).Concat(Applis.Toutes.Select(a => a.Nom)).Select(Plat)); lu = DateTime.Now; return liste = Trouver(poses, fins, Ouvrable, Config.I.ConseilsNon);
    });
    public static void Refuser(Conseil c) { if (!Config.I.ConseilsNon.Contains(c.P.Id)) Config.I.ConseilsNon.Add(c.P.Id); Config.I.Ecrire(); liste?.Remove(c); }

    /// <summary>La carte de l'accueil. Vide, donc invisible, quand il ne manque rien.</summary>
    public static FrameworkElement Carte() {
      var place = new ContentControl { Focusable = false }; if (!Fonctions.Active("Magasin")) return place; async void Remplir() { try {
        var l = await Lire(); if (l.Count == 0) { place.Content = null; return; } var s = new StackPanel(); var t = UI.Texte("Proposé pour ce PC", 14, "Texte", true); t.Margin = new Thickness(2, 22, 0, 9); s.Children.Add(t);
        s.Children.Add(UI.Groupe(l.Take(3).Select(c => { var d = new StackPanel { Orientation = Orientation.Horizontal }; var non = UI.Bouton("Non merci", () => { Refuser(c); Remplir(); }, "Plat"); non.Margin = new Thickness(0, 0, 6, 0); System.Windows.Automation.AutomationProperties.SetName(non, "Ne plus proposer " + c.P.Nom); d.Children.Add(non); d.Children.Add(UI.Bouton("Voir", () => Fonctions.Ouvrir("Magasin", c.P.Nom), "Second")); System.Windows.Automation.AutomationProperties.SetName((Button)d.Children[1], "Voir " + c.P.Nom); return (UIElement)UI.Ligne(UI.Icone("magasin", 20), c.P.Nom, c.Pourquoi, d); }))); place.Content = s; } catch (Exception e) { Journal.Note("conseils", e); } }
      Remplir(); return place;
    }
  }
}
