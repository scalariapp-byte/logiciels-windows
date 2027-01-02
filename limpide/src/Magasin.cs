using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace Limpide {
  enum Rayonnage { Choix, Store, GitHub, Maison }
  class Produit {
    public Rayonnage D; public string Ic, Id, Nom, Qui = "", Detail = "", Image, Lien, Prix = "", Licence = "", Version, Mots = ""; public double Note, Avis; public int Etoiles; public DateTime Maj, Sortie; public Piece2 Fichier; public List<string> Vues = new List<string>();
    public string Cle => Regex.Replace(Applis.Simplifier(Nom), "[^a-z0-9]", "");
  }
#pragma warning disable 0649       // remplis par la lecture du JSON
  /// <summary>Le fichier à télécharger d'une version publiée sur GitHub.</summary>
  [DataContract] class Piece2 { [DataMember(Name = "name")] public string Nom; [DataMember(Name = "size")] public long Taille; [DataMember(Name = "digest")] public string Empreinte; [DataMember(Name = "browser_download_url")] public string Lien; }
  [DataContract] class Sortie { [DataMember(Name = "tag_name")] public string Version; [DataMember(Name = "published_at")] public string Le; [DataMember(Name = "assets")] public List<Piece2> Fichiers; }
  [DataContract] class Depot {
    [DataContract] public class Compte { [DataMember(Name = "login")] public string Nom; [DataMember(Name = "avatar_url")] public string Image; }
    [DataContract] public class Droits { [DataMember(Name = "spdx_id")] public string Nom; }
    [DataMember(Name = "name")] public string Nom; [DataMember(Name = "full_name")] public string Entier; [DataMember(Name = "description")] public string Detail; [DataMember(Name = "stargazers_count")] public int Etoiles; [DataMember(Name = "language")] public string Langage; [DataMember(Name = "pushed_at")] public string Touche;
    [DataMember(Name = "archived")] public bool Archive; [DataMember(Name = "fork")] public bool Copie; [DataMember(Name = "topics")] public List<string> Sujets; [DataMember(Name = "license")] public Droits Licence; [DataMember(Name = "owner")] public Compte Qui; [DataMember(Name = "html_url")] public string Lien;
  }
  [DataContract] class Depots { [DataMember(Name = "items")] public List<Depot> Liste; }
  [DataContract] class Vitrine {
    [DataContract] public class Vue { [DataMember(Name = "url")] public string Lien; }
    [DataContract] public class Article { [DataMember(Name = "productId")] public string Id; [DataMember(Name = "title")] public string Nom; [DataMember(Name = "description")] public string Detail; [DataMember(Name = "publisherName")] public string Qui; [DataMember(Name = "averageRating")] public double? Avis; [DataMember(Name = "price")] public double? Prix; [DataMember(Name = "displayPrice")] public string PrixDit; [DataMember(Name = "iconUrl")] public string Image; [DataMember(Name = "ratingCountFormatted")] public string Combien; [DataMember(Name = "previews")] public List<Vue> Vues; }
    [DataMember(Name = "productsList")] public List<Article> Liste;
  }
  [DataContract] class Reserve { [DataContract] public class Ligne { [DataMember] public DateTime Le; [DataMember] public string Version, Sortie; [DataMember] public Piece2 Fichier; } [DataMember] public Dictionary<string, Ligne> Depots = new Dictionary<string, Ligne>(); }

#pragma warning restore 0649

  /// <summary>Cherche des applis dans le Microsoft Store et sur GitHub, et ne garde que ce qui est propre, entretenu, et fait pour Windows.</summary>
  static class Rayons {
    // ---- Comprendre la demande ----
    static readonly HashSet<string> Vides = new HashSet<string>("un une des de du le la les l d pour par avec sans et ou mon ma mes qui que sur dans en au aux a moi je veux voudrais cherche logiciel logiciels application applications appli applis app apps programme programmes gratuit gratuite gratuits free telecharger installer comment faire truc windows pc ordinateur bon bonne meilleur meilleure simple".Split(' '));
    /// <summary>Le français de tous les jours, et les mots que les développeurs emploient. Du plus précis au plus vague.</summary>
    static readonly (string fr, string en)[] Dico = @"mot passe|password manager
mots passe|password manager
bureau distance|remote desktop
presse papier|clipboard manager
traitement texte|word processor
enregistr ecran|screen recorder
film ecran|screen recorder
video ecran|screen recorder
captur ecran|screenshot
montag video|video editor
mont video|video editor
coup video|video editor
convert video|video converter
telecharg video|video downloader
lect video|media player
lire video|media player
regard film|media player
lect musique|music player
ecout musique|music player
montag son|audio editor
montag audio|audio editor
enregistr voix|audio recorder
enregistr son|audio recorder
retouch photo|image editor
retouch image|image editor
tri photo|photo manager
rang photo|photo manager
fond ecran|wallpaper
livre|ebook reader
ebook|ebook reader
bande dessin|comic reader
manga|manga reader
sous titre|subtitle editor
base donnee|database client
cle usb|bootable usb
fichier perdu|file recovery
recuper fichier|file recovery
renomm fichier|file renamer
cherch fichier|file search
partag fichier|file transfer
envoy fichier|file transfer
synchron|file sync
chiffr|encryption
convert|converter
compress|archiver
zip|archiver
rar|archiver
torrent|torrent client
sauvegard|backup
nettoy|cleaner
desinstall|uninstaller
courrier|email client
mail|email client
messag|messenger
visio|video conferencing
navigateur|web browser
lanceur jeu|game launcher
emulat|emulator
manette|controller
note|notes
tache|todo
agenda|calendar
calendrier|calendar
minuteur|timer
dessin|drawing
peindr|painting
3d|3d modeling
impression 3d|3d slicer
tableur|spreadsheet
tableau|spreadsheet
diagramm|diagram
traduct|translator
tradui|translator
dicte|speech to text
fenetre|window manager
barre tache|taskbar
souris|mouse
clavier|keyboard
raccourci|hotkey
volume|volume mixer
egaliseur|equalizer
luminosite|monitor brightness
temperature|hardware monitor
ventilateur|fan control
programm|code editor
code|code editor
budget|budget
compte|accounting
genealog|genealogy
recette|recipe manager
musique|music
photo|photo
image|image
video|video
ecran|screen
fichier|file
jeu|game
radio|radio
podcast|podcast
lecteur|player".Split('\n').Select(x => x.Trim('\r').Split('|')).Select(x => (x[0], x[1])).ToArray();
    public static List<string> Mots(string q) => Regex.Split(Applis.Simplifier(q), "[^a-z0-9+#]+").Where(x => x != "" && !Vides.Contains(x)).Take(8).ToList();
    static bool Racine(string mot, string r) => r.Length < 4 ? mot == r || mot == r + "s" : mot.StartsWith(r);
    /// <summary>« enregistrer mon écran » devient « screen recorder ». Un nom propre reste tel quel.</summary>
    public static string Anglais(string q) {
      var m = Mots(q); var r = new List<string>(); foreach (var (fr, en) in Dico) { var p = fr.Split(' '); var i = p.Select(x => m.FindIndex(y => Racine(y, x))).ToArray(); if (i.Any(x => x < 0)) continue; foreach (var x in i.Distinct().OrderByDescending(x => x)) m.RemoveAt(x); foreach (var x in en.Split(' ')) if (!r.Contains(x)) r.Add(x); } r.AddRange(m.Where(x => !r.Contains(x))); return string.Join(" ", r.Take(5));
    }

    // ---- Nos choix : connus, libres ou gratuits, entretenus. L'identifiant est celui de winget, qui vérifie chaque fichier. ----
    static Produit C(string nom, string id, string qui, string detail, string rayon, string mots) => new Produit { D = Rayonnage.Choix, Nom = nom, Id = id, Qui = qui, Detail = detail, Prix = "Gratuit", Licence = rayon, Mots = mots };
    public static readonly string[] Themes = { "Vidéo et musique", "Photo et dessin", "Bureau", "Internet", "Jeux", "Sécurité", "Outils" };
    public static readonly Produit[] Choix = {
      C("VLC", "VideoLAN.VLC", "VideoLAN", "Lit toutes les vidéos et musiques, sans pub.", "Vidéo et musique", "lecteur lire regarder video film musique dvd media player"), C("OBS Studio", "OBSProject.OBSStudio", "OBS Project", "Filme l'écran et diffuse en direct.", "Vidéo et musique", "enregistrer filmer video ecran stream direct twitch youtube screen recorder capture"), C("HandBrake", "HandBrake.HandBrake", "HandBrake", "Convertit et allège les vidéos.", "Vidéo et musique", "convertir compresser video converter mp4"), C("Audacity", "Audacity.Audacity", "Audacity", "Enregistre et monte le son.", "Vidéo et musique", "montage son audio enregistrer voix micro musique editor"), C("Shotcut", "Meltytech.Shotcut", "Meltytech", "Montage vidéo simple et complet.", "Vidéo et musique", "montage monter couper video editor"), C("Kdenlive", "KDE.Kdenlive", "KDE", "Montage vidéo avancé.", "Vidéo et musique", "montage monter couper video editor"),
      C("Krita", "KDE.Krita", "KDE", "Dessin et peinture, parfait avec un stylet.", "Photo et dessin", "dessin dessiner peindre peinture drawing tablette"), C("GIMP", "GIMP.GIMP.3", "GIMP", "Retouche photo complète.", "Photo et dessin", "retouche photo image editor photoshop"), C("Inkscape", "Inkscape.Inkscape", "Inkscape", "Logos et dessins qui s'agrandissent sans flou.", "Photo et dessin", "dessin logo vectoriel illustrator svg drawing"), C("darktable", "darktable.darktable", "darktable", "Développe et classe tes photos.", "Photo et dessin", "photo raw trier lightroom retouche manager"), C("Blender", "BlenderFoundation.Blender", "Blender", "3D, animation et effets.", "Photo et dessin", "3d modelisation animation modeling impression"), C("ShareX", "ShareX.ShareX", "ShareX", "Captures d'écran très complètes.", "Photo et dessin", "capture ecran screenshot gif"), C("ScreenToGif", "NickeManarin.ScreenToGif", "Nicke Manarin", "Filme un coin d'écran en GIF.", "Photo et dessin", "gif enregistrer filmer ecran screen recorder"),
      C("LibreOffice", "TheDocumentFoundation.LibreOffice", "The Document Foundation", "Textes, tableaux et présentations, compatible Office.", "Bureau", "traitement texte word excel powerpoint tableur tableau office presentation"), C("ONLYOFFICE", "ONLYOFFICE.DesktopEditors", "Ascensio", "Très proche de Word et Excel.", "Bureau", "traitement texte word excel powerpoint tableur tableau office presentation"), C("Thunderbird", "Mozilla.Thunderbird", "Mozilla", "Courrier et calendrier.", "Bureau", "mail mails courrier email calendrier outlook"), C("Joplin", "Joplin.Joplin", "Joplin", "Notes chiffrées et synchronisées.", "Bureau", "note notes evernote"), C("Obsidian", "Obsidian.Obsidian", "Obsidian", "Notes reliées entre elles, gardées chez toi.", "Bureau", "note notes markdown"), C("SumatraPDF", "SumatraPDF.SumatraPDF", "Krzysztof Kowalczyk", "Lit PDF et livres, minuscule.", "Bureau", "pdf lecteur lire livre ebook epub bd comic"), C("calibre", "calibre.calibre", "Kovid Goyal", "Range et convertit tes livres.", "Bureau", "livre livres ebook epub kindle liseuse convertir"), C("GnuCash", "GnuCash.GnuCash", "GnuCash", "Comptes et budget.", "Bureau", "compte comptes budget argent finance"),
      C("Firefox", "Mozilla.Firefox", "Mozilla", "Le navigateur libre.", "Internet", "navigateur internet web browser"), C("Signal", "OpenWhisperSystems.Signal", "Signal", "Messages et appels privés.", "Internet", "message messages messagerie appel whatsapp chat"), C("Discord", "Discord.Discord", "Discord", "Parler à plusieurs, en jeu ou pas.", "Internet", "message messages vocal chat jeu appel"), C("LocalSend", "LocalSend.LocalSend", "LocalSend", "Envoie des fichiers entre appareils du même Wi-Fi.", "Internet", "envoyer partager fichier transfert airdrop telephone transfer"), C("qBittorrent", "qBittorrent.qBittorrent", "qBittorrent", "Torrents sans pub.", "Internet", "torrent telecharger telechargement client"), C("RustDesk", "RustDesk.RustDesk", "RustDesk", "Prendre la main sur un PC à distance.", "Internet", "bureau distance aider teamviewer anydesk remote desktop"), C("FileZilla", "TimKosse.FileZilla.Client", "Tim Kosse", "Transferts vers un serveur.", "Internet", "ftp sftp serveur site transfert"),
      C("Steam", "Valve.Steam", "Valve", "La plus grande boutique de jeux.", "Jeux", "jeu jeux lanceur game launcher boutique"), C("Playnite", "Playnite.Playnite", "Josef Nemec", "Tous tes jeux, de toutes les boutiques, au même endroit.", "Jeux", "jeu jeux lanceur bibliotheque game launcher epic gog"), C("Heroic", "HeroicGamesLauncher.HeroicGamesLauncher", "Heroic", "Epic, GOG et Amazon dans un lanceur léger.", "Jeux", "jeu jeux lanceur epic gog game launcher"), C("RetroArch", "Libretro.RetroArch", "Libretro", "Joue aux consoles d'avant, avec tes propres jeux.", "Jeux", "emulateur retro console emulator nintendo sega"),
      C("KeePassXC", "KeePassXCTeam.KeePassXC", "KeePassXC", "Mots de passe gardés chez toi.", "Sécurité", "mot passe mots coffre password manager"), C("Bitwarden", "Bitwarden.Bitwarden", "Bitwarden", "Mots de passe synchronisés partout.", "Sécurité", "mot passe mots coffre password manager"), C("VeraCrypt", "IDRIX.VeraCrypt", "IDRIX", "Chiffre une clé ou un disque.", "Sécurité", "chiffrer coffre disque cle secret encryption"), C("Malwarebytes", "Malwarebytes.Malwarebytes", "Malwarebytes", "Cherche les logiciels malveillants.", "Sécurité", "antivirus virus malware nettoyer"),
      C("7-Zip", "7zip.7zip", "Igor Pavlov", "Ouvre et crée les archives.", "Outils", "zip rar 7z compresser decompresser archive archiver"), C("PowerToys", "Microsoft.PowerToys", "Microsoft", "Une boîte à outils pour Windows.", "Outils", "fenetre fenetres raccourci outils couleur renommer window manager clavier"), C("Everything", "voidtools.Everything", "voidtools", "Trouve un fichier dès que tu tapes.", "Outils", "chercher recherche trouver fichier file search"), C("WizTree", "AntibodySoftware.WizTree", "Antibody Software", "Montre ce qui remplit le disque.", "Outils", "disque place plein espace gros fichiers"), C("Rufus", "Rufus.Rufus", "Pete Batard", "Crée une clé USB de démarrage.", "Outils", "cle usb iso demarrage bootable installer"), C("Notepad++", "Notepad++.Notepad++", "Don Ho", "Éditeur de texte rapide.", "Outils", "editeur texte code programmer bloc notes code editor"), C("Visual Studio Code", "Microsoft.VisualStudioCode", "Microsoft", "Pour programmer.", "Outils", "code programmer developper editeur code editor"), C("Syncthing", "Syncthing.Syncthing", "Syncthing", "Garde un dossier identique sur plusieurs PC.", "Outils", "synchroniser dossier file sync sauvegarde"), C("FanControl", "Rem0o.FanControl", "Rémi Mercier", "Règle les ventilateurs.", "Outils", "ventilateur bruit temperature fan control"), C("EarTrumpet", "File-New-Project.EarTrumpet", "File-New-Project", "Un volume par appli.", "Outils", "volume son application mixer"),
    };
    // ---- Les applis de MyBlackWhite. « Ic » : elle est déjà dans Limpide, il n'y a qu'à l'ouvrir. « Lien » : sa page, pour les autres. ----
    static Produit M(string nom, string detail, string lien, string ou, string mots) => new Produit { D = Rayonnage.Maison, Nom = nom, Id = "maison:" + nom, Qui = "MyBlackWhite · " + ou, Detail = detail, Prix = "Gratuit", Licence = ou, Lien = lien, Mots = mots };
    const string AND = "https://github.com/scalariapp-byte/mes-applis/tree/main/android/";
    public static readonly Produit[] Maison = Fonctions.Toutes.Where(f => f.Groupe == "Applis" && f.Id != "Magasin").Select(f => new Produit { D = Rayonnage.Maison, Ic = f.Ic, Nom = f.Nom, Id = f.Id, Qui = "MyBlackWhite · dans Limpide", Detail = f.Detail, Prix = "Gratuit", Licence = "Windows", Mots = f.Mots, Lien = "https://github.com/scalariapp-byte/logiciels-windows/releases/latest" }).Concat(new[] {
      M("Assistant IA", "Le tableau de bord de tes projets avec Claude Code et des IA locales.", "https://github.com/scalariapp-byte/logiciels-windows/tree/main/assistant-ia", "Windows", "ia intelligence artificielle claude projet assistant code"),
      M("Galerie", "Une galerie photo rapide et complète, avec un vrai éditeur.", AND + "medias-et-outils/galerie", "Android", "photo photos galerie image retouche"), M("Fanfic Hub", "Un lecteur de fanfictions sombre et soigné, même hors ligne.", AND + "lecture/fanfic-hub", "Android", "livre lire lecture fanfiction"), M("Mes Fanfics", "Colle un lien : l'appli range, traduit et suit tes fanfics.", AND + "lecture/mes-fanfics", "Android", "livre lire lecture fanfiction"),
      M("Manga-scan", "Un lecteur de manga simple, branché sur le catalogue MangaDex.", AND + "lecture/manga-scan", "Android", "manga lire lecture scan bd"), M("Pagivore", "Ta collection de BD, mangas, comics et livres.", AND + "lecture/pagivore", "Web", "bd manga livre collection lecture"), M("Folder Fences", "Tes applis rangées dans un widget, sur l'écran d'accueil.", AND + "medias-et-outils/folder-fences", "Android", "widget dossier ranger"),
      M("Deck", "Un vieux téléphone devient un Stream Deck pour ton PC.", "https://github.com/scalariapp-byte/mes-applis/tree/main/pc-et-materiel/stream-deck", "Android et Windows", "stream deck raccourci telephone touche"),
    }).ToArray();
    /// <summary>Tous les mots demandés doivent se retrouver, sauf un sur trois.</summary>
    public static List<Produit> Connus(string q) {
      var m = Mots(q); if (m.Count == 0) return new List<Produit>(); var nom = Regex.Replace(Applis.Simplifier(q), "[^a-z0-9]", "");
      return Maison.Concat(Choix).Select(p => { var w = (p.Mots + " " + Applis.Simplifier(p.Nom)).Split(' '); int n = m.Count(x => w.Any(y => y == x || x.Length > 3 && y.StartsWith(x.Substring(0, Math.Min(5, x.Length))))); double s = p.Cle == nom ? 100 : nom.Length > 2 && p.Cle.StartsWith(nom) ? 90 : n >= Math.Ceiling(m.Count * 2 / 3.0) ? 50.0 * n / m.Count : 0; return (p, s); }).Where(x => x.s > 0).OrderByDescending(x => x.s).Select(x => { x.p.Note = x.s; return x.p; }).Take(6).ToList();
    }

    // ---- Trier GitHub ----
    static readonly Regex Louche = new Regex(@"\b(crack(ed|s)?|keygen|activator|activation tool|kms|cheat(s)?|aimbot|wallhack|hack(s)?|injector|free (premium|nitro|robux)|unlocker|stealer|spoofer|executor|license key|serial key|mod menu|warez)\b", RegexOptions.IgnoreCase), Code = new Regex(@"\b(librar(y|ies)|sdk|framework|bindings?|wrapper|boilerplate|tutorial|awesome|curated|cheatsheet|npm|package for|component|api (for|client)|plugin for|extension for|course|sample|demo|example)\b", RegexOptions.IgnoreCase), Ailleurs = new Regex(@"\b(android|ios|iphone|ipad|macos|mac os|osx|linux|raspberry|docker|self-?hosted|browser extension|chrome extension|web app|in (your|the) browser|telegram bot|discord bot)\b", RegexOptions.IgnoreCase), Ici = new Regex(@"\b(windows|win32|win11|win10|wpf|winui|cross-?platform|electron|tauri|qt|avalonia)\b", RegexOptions.IgnoreCase);
    static readonly HashSet<string> Pas = new HashSet<string> { "Swift", "Objective-C", "Kotlin", "Jupyter Notebook", "PHP", "Shell", "Dockerfile" };
    public static double Juger(Depot d, string q, DateTime t) {
      if (d.Archive || d.Copie || string.IsNullOrEmpty(d.Nom) || string.IsNullOrEmpty(d.Entier)) return 0; var tout = d.Nom + " " + d.Detail + " " + string.Join(" ", d.Sujets ?? new List<string>()); var cle = Regex.Replace(Applis.Simplifier(d.Nom), "[^a-z0-9]", ""); var m = Applis.Simplifier(q).Split(' ').Where(x => x != "").ToList(); bool exact = cle == string.Concat(m); if (Louche.IsMatch(tout.Replace('-', ' '))) return 0;
      if (d.Etoiles < (exact ? 20 : 60)) return 0; DateTime.TryParse(d.Touche, null, System.Globalization.DateTimeStyles.AdjustToUniversal, out var vu); double an = (t - vu).TotalDays / 365; if (an > (exact ? 4 : 2.5)) return 0; bool ici = Ici.IsMatch(tout); if (!ici && (Pas.Contains(d.Langage ?? "") || Ailleurs.IsMatch(tout))) return 0; if (Code.IsMatch(tout) && !exact) return 0;
      var plat = Applis.Simplifier(tout); int n = m.Count(x => plat.Contains(x.Length > 4 ? x.Substring(0, x.Length - 1) : x)); if (n == 0 || m.Count > 1 && n * 2 < m.Count) return 0;
      return (exact ? 60 : 30.0 * n / m.Count) + Math.Min(50, Math.Log10(d.Etoiles) * 11) + Math.Max(0, 12 - an * 6) + (ici ? 10 : 0) + (new[] { "C#", "C++", "Rust", "C", "Go", "Dart", "Pascal" }.Contains(d.Langage) ? 5 : 0) + (string.IsNullOrEmpty(d.Licence?.Nom) || d.Licence.Nom == "NOASSERTION" ? 0 : 4);
    }
    /// <summary>Le bon fichier parmi tous ceux d'une version : pour Windows, 64 bits, et l'installateur avant le reste.</summary>
    public static Piece2 Choisir(IEnumerable<Piece2> l, bool arm = false) {
      double N(Piece2 f) {
        var n = (f.Nom ?? "").ToLowerInvariant(); if (f.Taille < 20000 || f.Lien == null || !f.Lien.StartsWith("https://github.com/")) return 0; if (Regex.IsMatch(n, @"linux|ubuntu|debian|darwin|mac(os)?|osx|android|apple|freebsd|symbols?|debug|\bsrc\b|source|pdb|sbom|checksum|webos|wasm")) return 0; bool pourArm = Regex.IsMatch(n, "arm64|aarch64|armv"); if (pourArm != arm && pourArm) return 0;
        double s = n.EndsWith(".exe") ? (Regex.IsMatch(n, "setup|install") ? 50 : 38) : n.EndsWith(".msi") ? 46 : n.EndsWith(".msixbundle") || n.EndsWith(".msix") ? 34 : n.EndsWith(".zip") && Regex.IsMatch(n, "win|x64|portable|amd64") ? 20 : 0; if (s == 0) return 0; if (Regex.IsMatch(n, "x64|x86_64|amd64|win64|64bit|64-bit")) s += 8; else if (Regex.IsMatch(n, "x86|ia32|win32|32bit|i686|386")) s -= 6; if (n.Contains("portable")) s -= 3; if (Regex.IsMatch(n, "full|offline")) s += 1; if (Regex.IsMatch(n, "cli|server|headless|lite")) s -= 4; return s;
      }
      return (l ?? new Piece2[0]).Select(f => (f, n: N(f))).Where(x => x.n > 0).OrderByDescending(x => x.n).ThenByDescending(x => x.f.Taille).Select(x => x.f).FirstOrDefault();
    }

    // ---- Sur internet ----
    static HttpClient web; static HttpClient Web { get { if (web == null) { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; web = new HttpClient(new HttpClientHandler { AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate }) { Timeout = TimeSpan.FromSeconds(20) }; web.DefaultRequestHeaders.UserAgent.ParseAdd("Limpide"); } return web; } }
    public static T Json<T>(string t) { using (var s = new MemoryStream(Encoding.UTF8.GetBytes(t))) return (T)new DataContractJsonSerializer(typeof(T), new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true }).ReadObject(s); }
    public static DateTime Limite;       // GitHub accepte peu de demandes sans compte : on attend l'heure qu'il donne
    static async Task<string> GitHub(string u, CancellationToken stop) {
      if (DateTime.UtcNow < Limite) return null; using (var q = new HttpRequestMessage(HttpMethod.Get, "https://api.github.com/" + u)) { q.Headers.Accept.ParseAdd("application/vnd.github+json"); using (var r = await Web.SendAsync(q, stop)) {
        if ((int)r.StatusCode == 403 || (int)r.StatusCode == 429) { Limite = DateTime.UtcNow.AddMinutes(2); if (r.Headers.TryGetValues("X-RateLimit-Reset", out var v) && long.TryParse(v.First(), out var s)) { var f = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(s); if (f > DateTime.UtcNow && f < DateTime.UtcNow.AddHours(2)) Limite = f; } return null; }
        return r.IsSuccessStatusCode ? await r.Content.ReadAsStringAsync() : ""; } }
    }
    public static List<Produit> LireStore(string json, string q) {
      var m = Mots(q); return (Json<Vitrine>(json).Liste ?? new List<Vitrine.Article>()).Where(a => !string.IsNullOrWhiteSpace(a.Nom) && a.Id != null && Regex.IsMatch(a.Id, "^[A-Za-z0-9]{6,20}$") && !Louche.IsMatch(a.Nom) && !Regex.IsMatch(a.Nom, @"(?i)\b(guide|tutorial|tips|wallpapers?)\b")).Select((a, i) => { double av = a.Avis ?? 0;
        bool ms = (a.Qui ?? "").StartsWith("Microsoft"); var nom = Applis.Simplifier(a.Nom); int n = m.Count(x => nom.Contains(x.Length > 5 ? x.Substring(0, 5) : x)); return new Produit { D = Rayonnage.Store, Id = a.Id.ToUpperInvariant(), Nom = a.Nom.Trim(), Qui = a.Qui ?? "", Detail = (a.Detail ?? "").Trim(), Image = a.Image, Avis = av, Prix = a.Prix > 0 ? a.PrixDit : "Gratuit", Licence = a.Combien ?? "", Lien = "https://apps.microsoft.com/detail/" + a.Id, Vues = (a.Vues ?? new List<Vitrine.Vue>()).Select(v => v.Lien).Where(x => x != null).Take(4).ToList(), Note = 40 - i * 1.5 + (av - 3.5) * 8 + (ms ? 12 : 0) + n * 8 };
      }).Where(p => p.Avis == 0 ? p.Cle == string.Concat(m) : p.Avis >= 3).OrderByDescending(p => p.Note).ToList();       // sans aucun avis : seulement si c'est exactement ce nom
    }
    public static async Task<List<Produit>> Store(string q, CancellationToken stop) {
      var c = System.Globalization.CultureInfo.CurrentUICulture.Name.ToLowerInvariant(); if (!Regex.IsMatch(c, "^[a-z]{2}-[a-z]{2}$")) c = "fr-fr"; var mots = string.Join(" ", Mots(q)); using (var r = await Web.GetAsync("https://apps.microsoft.com/api/products/search?gl=" + c.Substring(3).ToUpperInvariant() + "&hl=" + c + "&query=" + Uri.EscapeDataString(mots == "" ? q : mots) + "&mediaType=apps&age=all&price=all&category=all&subscription=all", stop)) { r.EnsureSuccessStatusCode(); return LireStore(await r.Content.ReadAsStringAsync(), q); }
    }
    static readonly Dictionary<string, List<Produit>> Deja = new Dictionary<string, List<Produit>>();       // tant que le Magasin est ouvert
    static Reserve reserve; static readonly object verrou = new object();
    public static async Task<List<Produit>> SurGitHub(string q, CancellationToken stop) {
      var en = Anglais(q); if (en == "") return new List<Produit>(); if (Deja.TryGetValue(en, out var deja)) return deja; var t = DateTime.UtcNow; var l = new List<Depot>(); foreach (var x in new[] { en, en + " windows" }) { var j = await GitHub("search/repositories?per_page=40&q=" + Uri.EscapeDataString(x + " archived:false stars:>=20"), stop); if (!string.IsNullOrEmpty(j)) l.AddRange(Json<Depots>(j).Liste ?? new List<Depot>()); }
      var bons = l.GroupBy(d => d.Entier).Select(g => g.First()).Select(d => (d, n: Juger(d, en, t))).Where(x => x.n > 0).OrderByDescending(x => x.n).Take(10).ToList(); if (reserve == null) reserve = Registre2.Lire<Reserve>("magasin"); if (reserve.Depots == null) reserve.Depots = new Dictionary<string, Reserve.Ligne>();
      var faits = await Task.WhenAll(bons.Select(async x => {
        Reserve.Ligne v; lock (verrou) reserve.Depots.TryGetValue(x.d.Entier, out v); if (v == null || (t - v.Le).TotalDays > 3) { string j = null; try { j = await GitHub("repos/" + x.d.Entier + "/releases/latest", stop); } catch (Exception e) when (!stop.IsCancellationRequested) { Journal.Note("magasin " + x.d.Entier, e); } if (j != null) { var s = j == "" ? new Sortie() : Json<Sortie>(j); v = new Reserve.Ligne { Le = t, Version = s.Version, Sortie = s.Le, Fichier = Choisir(s.Fichiers) }; lock (verrou) reserve.Depots[x.d.Entier] = v; } }
        if (v?.Fichier == null) return null; DateTime.TryParse(v.Sortie, null, System.Globalization.DateTimeStyles.AdjustToUniversal, out var so); DateTime.TryParse(x.d.Touche, null, System.Globalization.DateTimeStyles.AdjustToUniversal, out var ma);
        return new Produit { D = Rayonnage.GitHub, Id = x.d.Entier, Nom = Joli(x.d.Nom), Qui = x.d.Qui?.Nom ?? "", Detail = Propre(x.d.Detail), Image = x.d.Qui?.Image, Lien = "https://github.com/" + x.d.Entier, Etoiles = x.d.Etoiles, Maj = ma, Sortie = so, Version = v.Version, Fichier = v.Fichier, Prix = "Gratuit", Licence = x.d.Licence?.Nom ?? "", Note = x.n };
      })); lock (verrou) { foreach (var k in reserve.Depots.Where(k => (t - k.Value.Le).TotalDays > 30).Select(k => k.Key).ToList()) reserve.Depots.Remove(k); Registre2.Ecrire("magasin", reserve); } var fin = faits.Where(x => x != null).ToList(); if (fin.Count > 0 && DateTime.UtcNow >= Limite) { if (Deja.Count > 40) Deja.Clear(); Deja[en] = fin; } return fin;
    }
    static string Joli(string n) => n.Contains(" ") || n.Any(char.IsUpper) ? n.Replace('_', ' ') : string.Join(" ", n.Split('-', '_').Where(x => x != "").Select(x => char.ToUpper(x[0]) + x.Substring(1)));
    static string Propre(string t) => Regex.Replace(Regex.Replace(t ?? "", @":[a-z0-9_+\-]+:|[\p{Cs}\u2600-\u27BF\uFE0F\u200D\u2E80-\u9FFF\uAC00-\uD7AF\uFF00-\uFFEF]", ""), @"\s+", " ").Trim();
    public static string Milliers(int n) => n < 1000 ? n.ToString() : n < 100000 ? (n / 1000.0).ToString("0.#") + " k" : n / 1000 + " k";

    // ---- Installer ----
    static readonly SemaphoreSlim Un = new SemaphoreSlim(1, 1);
    public enum Suite { Fait, Refuse, Rate, Ouvert }
    public static async Task<Suite> Installer(Produit p, Action<string> dire, Func<string, bool> demander) {
      await Un.WaitAsync(); try {
        if (p.D == Rayonnage.Choix) { dire("Installation…"); return await MisesAJour.Ajouter(p.Id) ? Suite.Fait : Suite.Rate; }
        if (p.D == Rayonnage.Store) { if (p.Prix == "Gratuit" && MisesAJour.Possible) { dire("Installation…"); if (await MisesAJour.Ajouter(p.Id, "--source msstore")) return Suite.Fait; } Applis.Lancer("ms-windows-store://pdp/?ProductId=" + p.Id); return Suite.Ouvert; }
        dire("Vérification…"); var w = await MisesAJour.Trouver(p.Id); if (w != null) { dire("Installation…"); if (await MisesAJour.Ajouter(w)) return Suite.Fait; }       // connu de winget : Microsoft a déjà contrôlé le fichier
        return await Direct(p, dire, demander);
      } finally { Un.Release(); }
    }
    internal static async Task<Suite> Direct(Produit p, Action<string> dire, Func<string, bool> demander) {
      var f = p.Fichier; var nom = Regex.Replace(Path.GetFileName(f.Nom), @"[^\w.\- ()+]", "_"); var d = Path.Combine(Path.GetTempPath(), "Limpide-magasin-" + Guid.NewGuid().ToString("N").Substring(0, 8)); Directory.CreateDirectory(d); var c = Path.Combine(d, nom);
      using (var r = await Web.GetAsync(f.Lien, HttpCompletionOption.ResponseHeadersRead)) { r.EnsureSuccessStatusCode(); long tout = r.Content.Headers.ContentLength ?? f.Taille, lu = 0; int avant = -1; using (var s = await r.Content.ReadAsStreamAsync()) using (var o = File.Create(c)) { var b = new byte[1 << 17]; int n; while ((n = await s.ReadAsync(b, 0, b.Length)) > 0) { await o.WriteAsync(b, 0, n); lu += n; int pc = tout > 0 ? (int)(lu * 100 / tout) : 0; if (pc != avant) { avant = pc; dire(pc + " %"); } } } if (f.Taille > 0 && lu != f.Taille) return Suite.Rate; }
      dire("Contrôle…"); bool sure = false; if (f.Empreinte != null && f.Empreinte.StartsWith("sha256:")) { var h = await Task.Run(() => { using (var s = File.OpenRead(c)) using (var a = SHA256.Create()) return BitConverter.ToString(a.ComputeHash(s)).Replace("-", "").ToLowerInvariant(); }); if (h != f.Empreinte.Substring(7).ToLowerInvariant()) { File.Delete(c); throw new InvalidDataException("Le fichier reçu n'est pas celui que GitHub annonce. Il a été effacé."); } sure = true; }
      Relais.Marquer(c); var ext = Path.GetExtension(c).ToLowerInvariant(); var qui = ext == ".zip" ? null : await Task.Run(() => Signe(c));
      if (!demander(p.Nom + " vient directement de GitHub, de " + p.Id + ".\n\n" + (ext == ".zip" ? "C'est une appli sans installateur : Limpide la range dans ton dossier de programmes." : qui != null ? "Signé par " + qui + "." : "Le fichier n'est pas signé : Windows affichera peut-être un avertissement. C'est courant pour un logiciel libre, mais installe-le seulement si tu fais confiance à son auteur.") + (sure ? "\nFichier identique à celui publié." : "") + "\n\nL'installer ?")) { Jeter(d); return Suite.Refuse; }
      dire("Installation…"); if (ext == ".zip") { var e = await Task.Run(() => Deballer(c, p)); Jeter(d); return e ? Suite.Fait : Suite.Rate; }
      try { using (var q = Process.Start(new ProcessStartInfo(c) { UseShellExecute = true })) { if (q == null) return Suite.Ouvert; await Task.Run(() => q.WaitForExit(20 * 60000)); int code; try { code = q.ExitCode; } catch { return Suite.Ouvert; } Jeter(d); return code == 0 || code == 3010 ? Suite.Fait : Suite.Rate; } } catch (System.ComponentModel.Win32Exception) { Jeter(d); return Suite.Refuse; }
    }
    static void Jeter(string d) { try { Directory.Delete(d, true); } catch { } }
    /// <summary>Range une appli sans installateur, avec son raccourci et une entrée pour la désinstaller comme les autres.</summary>
    internal static bool Deballer(string zip, Produit p, string racine = null) {
      var nom = Regex.Replace(p.Id.Substring(p.Id.IndexOf('/') + 1), @"[^\w.\-]", "").Trim('.'); if (nom == "") return false; var r = racine ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs"); var d = Path.Combine(r, nom); const string M = ".magasin-limpide"; if (Directory.Exists(d) && !File.Exists(Path.Combine(d, M))) d = Path.Combine(r, nom + " (Magasin)"); var neuf = d + ".neuf"; if (Directory.Exists(neuf)) Directory.Delete(neuf, true); Directory.CreateDirectory(neuf); var fond = Path.GetFullPath(neuf) + "\\"; long total = 0;
      using (var z = ZipFile.OpenRead(zip)) foreach (var x in z.Entries) { var c = Path.GetFullPath(Path.Combine(neuf, x.FullName)); if (!c.StartsWith(fond, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Archive piégée : " + x.FullName); if (x.FullName.EndsWith("/") || x.FullName.EndsWith("\\")) { Directory.CreateDirectory(c); continue; } if ((total += x.Length) > 6L << 30) throw new InvalidDataException("Archive trop grosse"); Directory.CreateDirectory(Path.GetDirectoryName(c)); x.ExtractToFile(c, true); }
      string E(string dans) { var k = Regex.Replace(nom.ToLowerInvariant(), "[^a-z0-9]", ""); return Directory.EnumerateFiles(dans, "*.exe", SearchOption.AllDirectories).Where(x => !Regex.IsMatch(Path.GetFileName(x), "unins|crash|update|helper|service|elevate|vcredist", RegexOptions.IgnoreCase)).OrderByDescending(x => { var n = Regex.Replace(Path.GetFileNameWithoutExtension(x).ToLowerInvariant(), "[^a-z0-9]", ""); return n == k ? 2 : n.StartsWith(k) || k.StartsWith(n) ? 1 : 0; }).ThenBy(x => x.Count(c => c == '\\')).ThenByDescending(x => new FileInfo(x).Length).FirstOrDefault(); }
      if (E(neuf) == null) { Directory.Delete(neuf, true); return false; } File.WriteAllText(Path.Combine(neuf, M), p.Lien ?? ""); if (Directory.Exists(d)) Directory.Delete(d, true); Directory.Move(neuf, d); var exe = E(d); if (racine != null) return true;
      var lnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Regex.Replace(p.Nom, @"[\\/:*?""<>|%&^]", "") + ".lnk"); Exception mal = null; var fil = new Thread(() => { try { var s = Com.Creer("WScript.Shell").Appel("CreateShortcut", lnk); s.Poser("TargetPath", exe); s.Poser("WorkingDirectory", Path.GetDirectoryName(exe)); s.Appel("Save"); } catch (Exception e) { mal = e; } }); fil.SetApartmentState(ApartmentState.STA); fil.Start(); fil.Join(); if (mal != null) Journal.Note("raccourci", mal);
      var cle = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Magasin." + nom; using (var k = Registry.CurrentUser.CreateSubKey(cle)) { k.SetValue("DisplayName", p.Nom); k.SetValue("Publisher", p.Qui); k.SetValue("DisplayVersion", p.Version ?? ""); k.SetValue("DisplayIcon", exe); k.SetValue("InstallLocation", d); k.SetValue("EstimatedSize", (int)(total / 1024), RegistryValueKind.DWord); k.SetValue("NoModify", 1, RegistryValueKind.DWord); k.SetValue("UninstallString", "\"" + Path.Combine(Environment.SystemDirectory, "cmd.exe") + "\" /c rd /s /q \"" + d + "\" & del \"" + lnk + "\" & reg delete \"HKCU\\" + cle + "\" /f"); } return true;
    }

    // ---- Signature ----
    internal static string Signe(string c) => Suspects.Signe(c);

    // ---- Images : seulement depuis les deux serveurs attendus ----
    public static async void Image(string u, int taille, Action<ImageSource> recu) {
      try { if (u == null) return; if (u.StartsWith("//")) u = "https:" + u; if (!Uri.TryCreate(u, UriKind.Absolute, out var x) || x.Scheme != "https") return; if (x.Host == "avatars.githubusercontent.com") u += (x.Query == "" ? "?" : "&") + "s=" + taille; else if (x.Host == "store-images.s-microsoft.com") u += (x.Query == "" ? "?" : "&") + "h=" + taille; else return;
        var o = await Web.GetByteArrayAsync(u); var i = await Task.Run(() => { using (var s = new MemoryStream(o)) { var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelHeight = taille; b.StreamSource = s; b.EndInit(); b.Freeze(); return b; } }); recu(i); } catch { }
    }
  }

  sealed class Magasin : Atelier {
    readonly TextBox champ; readonly StackPanel page = new StackPanel { Margin = new Thickness(26, 4, 26, 30), MaxWidth = 900 }; readonly ScrollViewer vue; readonly DispatcherTimer2 attente; CancellationTokenSource tour = new CancellationTokenSource(); string filtre = "Tout", fait = ""; bool libres = true; List<Produit> store, git; List<Produit> connus = new List<Produit>(); static HashSet<string> poses; static readonly Dictionary<string, string> Etats = new Dictionary<string, string>(); double hauteur;
    readonly StackPanel rayons = new StackPanel(); string rayon = "Découvrir"; static readonly (string nom, string dit, string ic)[] Coins = { ("Découvrir", "Découvrir", "etoile"), ("Maison", "MyBlackWhite", "goutte"), ("Vidéo et musique", "Vidéo et musique", "film"), ("Photo et dessin", "Photo et dessin", "pinceau"), ("Bureau", "Travailler", "agenda"), ("Internet", "Internet", "monde"), ("Jeux", "Jouer", "manette"), ("Sécurité", "Sécurité", "bouclier"), ("Outils", "Outils", "reglages") };
    public Magasin(string quoi) : base("Magasin", 1080, 760) {
      SetValue(Touche.VerreProperty, !Config.I.Relief); var tout = new DockPanel(); var cote = new DockPanel { Width = 214, Margin = new Thickness(14, 4, 4, 14), LastChildFill = false }; champ = Champ("Rechercher", out var cadre, 36); cadre.ToolTip = "Un nom, ou un besoin : « filmer mon écran », « mots de passe »"; cadre.Margin = new Thickness(0, 0, 0, 14); DockPanel.SetDock(cadre, Dock.Top); cote.Children.Add(cadre); DockPanel.SetDock(rayons, Dock.Top); cote.Children.Add(rayons);
      if (Programme.Seul == null) { var m = Onglet("Mises à jour", "maj", false, () => Programme.OuvrirPrincipal("Mises à jour")); DockPanel.SetDock(m, Dock.Bottom); cote.Children.Add(m); } DockPanel.SetDock(cote, Dock.Left); tout.Children.Add(cote); vue = new ScrollViewer { Content = page, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }; tout.Children.Add(vue); Corps(tout);
      attente = new DispatcherTimer2(650, () => Chercher(champ.Text)); champ.TextChanged += (s, e) => { attente.Relancer(); if (champ.Text.Trim() == "") { attente.Arreter(); Chercher(""); } }; champ.KeyDown += (s, e) => { if (e.Key == Key.Enter) { attente.Arreter(); Chercher(champ.Text, true); } }; PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape && champ.Text != "") { champ.Text = ""; champ.Focus(); e.Handled = true; } }; Closed += (s, e) => { tour.Cancel(); attente.Arreter(); };
      Accueil(); Recenser(); Recevoir(quoi); Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input, new Action(() => champ.Focus()));
    }
    public override void Recevoir(string q) { if (string.IsNullOrWhiteSpace(q)) return; champ.Text = q.Trim(); champ.CaretIndex = champ.Text.Length; attente.Arreter(); Chercher(champ.Text, true); }
    async void Recenser() { try { poses = new HashSet<string>(await Task.Run(() => Installe.Lister().Select(x => x.Nom).Concat(Applis.Toutes.Select(a => a.Nom)).Select(n => Regex.Replace(Applis.Simplifier(n), "[^a-z0-9]", "")).ToList())); if (IsLoaded) Redessiner(); } catch (Exception e) { Journal.Note("magasin", e); } }
    internal static bool La(Produit p) => Etats.TryGetValue(p.Id, out var e) && e == "Installé" || poses != null && (poses.Contains(p.Cle) || p.D == Rayonnage.Choix && p.Cle.Length > 3 && poses.Any(x => x.StartsWith(p.Cle)));
    void Redessiner() { if (fait == "") Accueil(); else Resultats(); }

    void Note(string t) { var x = UI.Texte(t, 12.5, "Gris"); x.Margin = new Thickness(2, 14, 0, 0); page.Children.Add(x); }
    Button Onglet(string dit, string ic, bool ici, Action a) { var d = new StackPanel { Orientation = Orientation.Horizontal }; d.Children.Add(UI.Icone(ic, 17, "Herite")); var t = UI.Texte(dit, 13.5, "Herite", ici); t.Margin = new Thickness(11, 0, 0, 0); d.Children.Add(t); var b = UI.Bouton(d, a, ici ? "ToucheClaire" : "Nav"); b.Height = 38; b.Padding = new Thickness(9, 0, 8, 0); b.Margin = new Thickness(0, 0, 0, 2); b.HorizontalContentAlignment = HorizontalAlignment.Left; System.Windows.Automation.AutomationProperties.SetName(b, dit); return b; }
    void Cote() { rayons.Children.Clear(); foreach (var (nom, dit, ic) in Coins) rayons.Children.Add(Onglet(dit, ic, fait == "" && rayon == nom, () => { rayon = nom; if (vue.Content != page) vue.Content = page; if (champ.Text != "") champ.Text = ""; else Accueil(); vue.ScrollToTop(); })); }

    /// <summary>Deux teintes tirées du nom : chaque appli garde la sienne, sans emprunter de logo à personne.</summary>
    static Brush Fond(Produit p, double clair = 1) { int h = 7; foreach (var c in p.Nom) h = (h * 31 + c) & 0xFFFF; double t = h % 360; var b = new LinearGradientBrush(Teinte.De(t, .62, Math.Min(1, .80 * clair)), Teinte.De((t + 38) % 360, .74, .52 * clair), 50); b.Freeze(); return b; }
    static TextBlock Blanc(string t, double taille, bool gras = false, double voile = 1) { var x = UI.Texte(t, taille, "Herite", gras); x.Foreground = Brushes.White; x.Opacity = voile; return x; }
    /// <summary>La grande affiche du haut.</summary>
    FrameworkElement Affiche(Produit p, string mot) {
      var g = new Grid { Height = 212, Cursor = Cursors.Hand }; double coin = 20 * Math.Max(.4, Theme.Actuel.Arrondi); g.Children.Add(new Border { CornerRadius = new CornerRadius(coin), Background = Fond(p, .82) }); var rond = new Grid { Clip = new RectangleGeometry(new Rect(0, 0, 2000, 212), coin, coin), IsHitTestVisible = false }; foreach (var (d, x, y) in new[] { (300.0, 40.0, -120.0), (210.0, 210.0, 96.0) }) rond.Children.Add(new System.Windows.Shapes.Ellipse { Width = d, Height = d, Fill = Brushes.White, Opacity = .09, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, y, x, 0) }); g.Children.Add(rond);
      var d1 = new DockPanel { Margin = new Thickness(30, 22, 44, 22), LastChildFill = true }; var v = Vignette(p, 112); v.VerticalAlignment = VerticalAlignment.Center; v.Margin = new Thickness(24, 0, 0, 0); DockPanel.SetDock(v, Dock.Right); d1.Children.Add(v); var s = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; s.Children.Add(Blanc(mot.ToUpper(), 11, true, .8)); var n = Blanc(p.Nom, 32, true); n.FontFamily = UI.Titres; n.Margin = new Thickness(0, 5, 0, 4); s.Children.Add(n); var e = Blanc(p.Detail, 14.5, false, .92); e.MaxWidth = 430; e.HorizontalAlignment = HorizontalAlignment.Left; e.MaxHeight = 42; s.Children.Add(e); var b = Action(p); b.HorizontalAlignment = HorizontalAlignment.Left; b.Margin = new Thickness(0, 15, 0, 0); if (b is TextBlock tb) tb.Foreground = Brushes.White; if (b is Button bb) bb.SetResourceReference(StyleProperty, "ToucheClaire"); s.Children.Add(b); d1.Children.Add(s); g.Children.Add(d1);
      g.MouseLeftButtonUp += (o, x) => { if (!x.Handled) Detailler(p); }; return g;
    }
    /// <summary>Les applis sur deux colonnes, séparées par un trait fin.</summary>
    UIElement Grille(IEnumerable<Produit> l) {
      var g = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2, Margin = new Thickness(-8, 0, -8, 0) }; foreach (var p in l) { var b = new Border { Child = Ligne(p), BorderThickness = new Thickness(0, 0, 0, 1), Margin = new Thickness(8, 0, 8, 0), Padding = new Thickness(0, 5, 0, 5), MinHeight = 82 }; b.SetResourceReference(Border.BorderBrushProperty, "Bord"); g.Children.Add(b); } return g;
    }
    TextBlock Gros(string t, double haut) { var x = UI.Texte(t, 20, "Texte", true); x.FontFamily = UI.Titres; x.Margin = new Thickness(0, haut, 0, 8); return x; }
    static Produit DuJour(IEnumerable<Produit> l) { var t = l.ToList(); var n = t.Where(p => !La(p)).ToList(); if (n.Count == 0) n = t; return n[DateTime.Now.DayOfYear % n.Count]; }
    void Accueil() {
      page.Children.Clear(); Cote(); var coin = Coins.First(x => x.nom == rayon); var ti = UI.Texte(coin.dit, 28, "Texte", true); ti.FontFamily = UI.Titres; ti.Margin = new Thickness(0, 0, 0, 14); page.Children.Add(ti);
      if (rayon == "Découvrir") {
        page.Children.Add(Affiche(DuJour(Rayons.Choix), "À la une aujourd'hui")); var pour = new StackPanel(); page.Children.Add(pour); Proposer(pour); page.Children.Add(Gros("Les applis de MyBlackWhite", 26)); page.Children.Add(Grille(Rayons.Maison.Where(p => p.Ic == null).Take(4).Concat(Rayons.Maison.Where(p => p.Ic != null).Take(2)))); page.Children.Add(Gros("L'essentiel", 26)); page.Children.Add(Grille(Rayons.Themes.SelectMany(t => Rayons.Choix.Where(p => p.Licence == t).Take(1)).Take(6)));
        page.Children.Add(Gros("Pour créer", 26)); page.Children.Add(Grille(Rayons.Choix.Where(p => p.Licence == "Photo et dessin").Take(4))); Note("Cette sélection est faite à la main : des logiciels connus, gratuits et entretenus. Personne ne paie pour y être."); return;
      }
      if (rayon == "Maison") { page.Children.Add(Affiche(DuJour(Rayons.Maison.Where(p => p.Ic == null)), "De MyBlackWhite")); page.Children.Add(Gros("Sur ce PC", 26)); page.Children.Add(Grille(Rayons.Maison.Where(p => p.Licence == "Windows"))); page.Children.Add(Gros("Sur ton téléphone", 26)); page.Children.Add(Grille(Rayons.Maison.Where(p => p.Licence != "Windows"))); Note("Pour le téléphone : ouvre la fiche, et scanne le code avec l'appareil photo."); return; }
      var l = Rayons.Choix.Where(p => p.Licence == rayon).ToList(); page.Children.Add(Affiche(DuJour(l), "Notre choix")); page.Children.Add(Gros("Tout le rayon", 26)); page.Children.Add(Grille(l)); var mm = Rayons.Maison.Where(p => p.Ic != null && p.Mots != "" && l.Any(x => x.Mots.Split(' ').Intersect(p.Mots.Split(' ')).Count() > 1)).Take(4).ToList(); if (mm.Count > 0) { page.Children.Add(Gros("Déjà dans Limpide", 26)); page.Children.Add(Grille(mm)); }
    }
    /// <summary>En haut : ce qui manque vraiment à ce PC, et pourquoi.</summary>
    async void Proposer(StackPanel s) {
      try { var l = await Conseils.Lire(); l = l.Where(c => !La(c.P)).ToList(); s.Children.Clear(); if (l.Count == 0) return; s.Children.Add(Gros("Proposé pour ce PC", 26));
        s.Children.Add(UI.Groupe(l.Select(c => { var d = new DockPanel(); var non = UI.Bouton(UI.Icone("croix", 12, "Herite"), () => { Conseils.Refuser(c); Proposer(s); }, "Plat"); non.Width = 30; non.Padding = new Thickness(0); non.Margin = new Thickness(8, 0, 0, 0); non.ToolTip = "Ne plus proposer"; System.Windows.Automation.AutomationProperties.SetName(non, "Ne plus proposer " + c.P.Nom); DockPanel.SetDock(non, Dock.Right); d.Children.Add(non); d.Children.Add(Ligne(c.P, c.Pourquoi)); return (UIElement)d; })));
      } catch (Exception e) { Journal.Note("conseils", e); }
    }
    async void Chercher(string q, bool force = false) {
      q = q.Trim(); if (q == fait && !force) return; fait = q; tour.Cancel(); tour = new CancellationTokenSource(); var moi = tour; store = git = null; if (q.Length < 2) { fait = ""; Accueil(); return; } connus = Rayons.Connus(q); if (vue.Content != page) vue.Content = page; Cote(); Resultats(); vue.ScrollToTop();
      async Task Un(Func<Task<List<Produit>>> f, Action<List<Produit>> mettre) { List<Produit> l; try { l = await f(); } catch (Exception e) { if (moi.IsCancellationRequested) return; Journal.Note("magasin", e); l = new List<Produit> { null }; } if (moi.IsCancellationRequested || moi != tour) return; mettre(l); Resultats(); }
      await Task.WhenAll(Un(() => Rayons.Store(q, moi.Token), l => store = l), Un(() => Rayons.SurGitHub(q, moi.Token), l => git = l));
    }
    void Resultats() {
      page.Children.Clear(); var h = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) }; foreach (var f in new[] { "Tout", "Microsoft Store", "GitHub" }) { var b = UI.Bouton(f, () => { filtre = f; Resultats(); }, filtre == f ? "Principal" : "Second"); b.Height = 32; b.Margin = new Thickness(0, 0, 6, 0); h.Children.Add(b); } var g = UI.Bouton("Gratuit", () => { libres = !libres; Resultats(); }, libres ? "Principal" : "Second"); g.Height = 32; g.Margin = new Thickness(14, 0, 0, 0); g.ToolTip = libres ? "Montrer aussi les applis payantes" : "Seulement les applis gratuites"; h.Children.Add(g); page.Children.Add(h);
      bool tout = filtre == "Tout"; var vus = new HashSet<string>(); int n = 0; void Rayon(string titre, List<Produit> l, int combien, string vide) {
        page.Children.Add(Rubrique(titre)); if (l == null) { page.Children.Add(UI.Carte(UI.Texte("Recherche…", 13, "Gris"))); return; } if (l.Count == 1 && l[0] == null) { page.Children.Add(UI.Carte(UI.Texte("Pas de réponse. Vérifie ta connexion, puis appuie sur Entrée.", 13, "Gris"))); return; } var v = l.Where(p => !(libres && p.Prix != "Gratuit") && !vus.Contains(p.Cle)).Take(combien).ToList(); foreach (var p in v) vus.Add(p.Cle); n += v.Count; page.Children.Add(v.Count == 0 ? (UIElement)UI.Carte(UI.Texte(vide, 13, "Gris")) : UI.Groupe(v.Select(Ligne))); }
      if (tout && connus.Count > 0) Rayon("Conseillé", connus, 4, ""); if (filtre != "GitHub") Rayon("Microsoft Store", store, tout ? 5 : 20, "Rien de bien noté pour cette recherche."); if (filtre != "Microsoft Store") Rayon("GitHub, logiciels libres", git, tout ? 6 : 10, DateTime.UtcNow < Rayons.Limite ? "GitHub limite le nombre de recherches. Réessaie après " + Rayons.Limite.ToLocalTime().ToString("HH:mm") + "." : "Rien d'assez sérieux, avec une version prête pour Windows.");
      Note("Écartés : projets abandonnés ou copiés, bibliothèques de code, applis pour d'autres systèmes, triches et cracks, et tout ce qui n'a pas de fichier pour Windows. Ta recherche est envoyée à Microsoft et à GitHub, sans rien d'autre.");
    }

    internal static FrameworkElement Vignette(Produit p, double t) {
      var g = new Grid { Width = t, Height = t }; var coin = new CornerRadius(t * .23 * Math.Max(.4, Theme.Actuel.Arrondi)); g.Children.Add(new Border { CornerRadius = coin, Background = Fond(p), BorderThickness = new Thickness(1), BorderBrush = Theme.Uni("#38FFFFFF") });
      FrameworkElement l = p.Ic != null ? UI.Icone(p.Ic, t * .5, "Blanc", 1.6) : Blanc(p.Nom.Substring(0, 1).ToUpper(), (int)(t * .46), true); l.HorizontalAlignment = HorizontalAlignment.Center; l.VerticalAlignment = VerticalAlignment.Center; g.Children.Add(l);
      if (p.Image != null) { var r = new Border { CornerRadius = coin, Margin = new Thickness(1) }; g.Children.Add(r); Rayons.Image(p.Image, (int)(t * 2), i => { r.Background = new ImageBrush(i) { Stretch = Stretch.Uniform }; l.Visibility = Visibility.Hidden; }); }
      else if (p.Ic == null && La(p) && Posee(p) is Appli a) { var m = new Image(); RenderOptions.SetBitmapScalingMode(m, BitmapScalingMode.HighQuality); g.Children.Add(m); Applis.Icone(a.Id, i => { if (i == null) return; m.Source = i; l.Visibility = Visibility.Hidden; g.Children[0].Visibility = Visibility.Hidden; }); }       // installée : sa vraie icône, celle que Windows montre
      return g;
    }
    static Appli Posee(Produit p) => Applis.Toutes.FirstOrDefault(a => Conseils.Plat(a.Nom) == p.Cle) ?? Applis.Toutes.FirstOrDefault(a => p.Cle.Length > 3 && Conseils.Plat(a.Nom).StartsWith(p.Cle));
    static string Confiance(Produit p) => p.D == Rayonnage.Choix || p.D == Rayonnage.Maison ? p.Qui : p.D == Rayonnage.Store ? p.Qui + (p.Avis > 0 ? " · " + p.Avis.ToString("0.#") + " sur 5" : "") + (p.Prix != "Gratuit" ? " · " + p.Prix : "") : p.Qui + " · " + Rayons.Milliers(p.Etoiles) + " étoiles · " + (p.Sortie.Year > 2000 ? "version de " + Inutile.Quand(p.Sortie) : p.Version);
    UIElement Ligne(Produit p) => Ligne(p, null);
    UIElement Ligne(Produit p, string pourquoi) {
      var d = new DockPanel(); var v = Vignette(p, 42); v.Margin = new Thickness(0, 0, 14, 0); d.Children.Add(v); var b = Action(p); b.Margin = new Thickness(14, 0, 0, 0); DockPanel.SetDock(b, Dock.Right); d.Children.Add(b); var s = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; var t = UI.Texte(p.Nom, 14, "Texte", true); t.TextWrapping = TextWrapping.NoWrap; t.TextTrimming = TextTrimming.CharacterEllipsis; s.Children.Add(t); var q = UI.Texte(Confiance(p), 12, "Gris"); q.TextWrapping = TextWrapping.NoWrap; q.TextTrimming = TextTrimming.CharacterEllipsis; var e = UI.Texte(pourquoi ?? Court(p.Detail, 150), 12.5, "Gris"); e.Margin = new Thickness(0, 2, 0, 0); s.Children.Add(q); s.Children.Add(e);
      var k = UI.Bouton(s, () => Detailler(p), "Plat"); k.Height = double.NaN; k.Padding = new Thickness(6, 6, 6, 6); k.HorizontalContentAlignment = HorizontalAlignment.Stretch; System.Windows.Automation.AutomationProperties.SetName(k, "Voir " + p.Nom); d.Children.Add(k); return d;
    }
    static string Court(string t, int n) { t = Regex.Replace(t ?? "", @"\s+", " ").Trim(); if (t.Length <= n) return t; int i = t.LastIndexOf(' ', n); return t.Substring(0, i > n / 2 ? i : n) + "…"; }
    FrameworkElement Action(Produit p) {
      Button Pilule(string t, string nom, Action a) { var x = UI.Bouton(t, a, "Second"); x.Height = 30; x.MinWidth = 84; x.FontWeight = FontWeights.SemiBold; System.Windows.Automation.AutomationProperties.SetName(x, nom); return x; }
      if (p.D == Rayonnage.Maison) return p.Ic != null && Programme.Seul == null ? Pilule("Ouvrir", "Ouvrir " + p.Nom, () => { if (!Fonctions.Active(p.Id)) Fonctions.Mettre(Fonctions.ParId(p.Id), true); Fonctions.Ouvrir(p.Id); }) : p.Licence == "Android" ? Pilule("Voir", "Montrer " + p.Nom, () => Detailler(p)) : Pilule("Obtenir", "Obtenir " + p.Nom, () => Applis.Lancer(p.Lien));
      if (La(p)) { var a = Posee(p); return a == null ? UI.Texte("Installé", 13, "Gris") : (FrameworkElement)Pilule("Ouvrir", "Ouvrir " + p.Nom, () => Applis.Lancer(a.Id)); } if (Etats.TryGetValue(p.Id, out var etat)) return UI.Texte(etat, 13, "Gris"); Button b = null; b = UI.Bouton(p.Prix != "Gratuit" ? p.Prix : "Obtenir", async () => {
        var t = UI.Texte("…", 13, "Herite"); b.Content = t; b.IsEnabled = false; void Dire(string x) => Dispatcher.BeginInvoke(new Action(() => { if (Etats.ContainsKey(p.Id)) Etats[p.Id] = x; t.Text = x; })); Etats[p.Id] = "…"; Rayons.Suite r; string mal = null;
        try { r = await Rayons.Installer(p, Dire, q => Dispatcher.Invoke(() => MessageBox.Show(this, q, "Magasin", MessageBoxButton.OKCancel, MessageBoxImage.Question, MessageBoxResult.Cancel) == MessageBoxResult.OK)); } catch (Exception e) { Journal.Note("magasin " + p.Id, e); r = Rayons.Suite.Rate; mal = e is HttpRequestException || e is TaskCanceledException ? "La connexion s'est coupée." : e.Message; }
        await System.Windows.Threading.Dispatcher.Yield(); if (r == Rayons.Suite.Fait) { Etats[p.Id] = "Installé"; Applis.Recharger(); } else Etats.Remove(p.Id); if (IsLoaded) { if (vue.Content == page) { var y = vue.VerticalOffset; Redessiner(); vue.UpdateLayout(); vue.ScrollToVerticalOffset(y); } else Detailler(p); } if (r == Rayons.Suite.Rate) MessageBox.Show(IsLoaded ? this : Application.Current.MainWindow, p.Nom + " ne s'est pas installé. " + (mal ?? (MisesAJour.Possible ? "Le programme a peut-être été refusé ou est déjà là." : "Il manque winget : ouvre « Mises à jour » dans Limpide.")), "Magasin");
      }, "Second"); b.Height = 30; b.MinWidth = 84; b.FontWeight = FontWeights.SemiBold; System.Windows.Automation.AutomationProperties.SetName(b, "Installer " + p.Nom); return b;
    }
    void Detailler(Produit p) {
      if (vue.Content == page) hauteur = vue.VerticalOffset; var s = new StackPanel { Margin = new Thickness(26, 4, 26, 30), MaxWidth = 820 }; var r = UI.Bouton("Retour", () => { vue.Content = page; Redessiner(); vue.UpdateLayout(); vue.ScrollToVerticalOffset(hauteur); }, "Second"); r.HorizontalAlignment = HorizontalAlignment.Left; r.Height = 32; s.Children.Add(r);
      var h = new DockPanel { Margin = new Thickness(0, 18, 0, 0) }; var v = Vignette(p, 76); v.Margin = new Thickness(0, 0, 18, 0); h.Children.Add(v); var b = Action(p); b.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(b, Dock.Right); h.Children.Add(b); var la = La(p) ? Applis.Toutes.FirstOrDefault(a => Regex.Replace(a.Cle, "[^a-z0-9]", "") == p.Cle) : null; if (la != null && Desinstaller.Possible(la)) { Button e = null; e = UI.Bouton("Désinstaller", async () => { e.IsEnabled = false; if (await Desinstaller.Lancer(la, this)) { Etats.Remove(p.Id); poses?.RemoveWhere(x => x.StartsWith(p.Cle)); if (IsLoaded) Detailler(p); } else e.IsEnabled = true; }, "Second"); e.Margin = new Thickness(0, 0, 14, 0); e.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(e, Dock.Right); h.Children.Add(e); } var t = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; var n = UI.Texte(p.Nom, 23, "Texte", true); n.FontFamily = UI.Titres; t.Children.Add(n); t.Children.Add(UI.Texte(Confiance(p), 13, "Gris")); h.Children.Add(t); s.Children.Add(h);
      if (p.Vues.Count > 0) { var w = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var x in p.Vues) { var i = new Image { Height = 200, Margin = new Thickness(0, 0, 10, 0) }; w.Children.Add(i); Rayons.Image(x, 400, y => i.Source = y); } s.Children.Add(new ScrollViewer { Content = w, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false, Margin = new Thickness(0, 20, 0, 0) }); }
      var de = UI.Texte(p.Detail == "" ? "L'auteur n'a pas écrit de description." : p.Detail.Length > 2500 ? p.Detail.Substring(0, 2500) + "…" : p.Detail, 13.5, "Texte"); de.LineHeight = 20; de.Margin = new Thickness(2, 20, 0, 0); s.Children.Add(de); s.Children.Add(Rubrique("À savoir")); var l = new List<UIElement>(); void L(string a, string c) { if (!string.IsNullOrEmpty(c)) { var x = UI.Texte(c, 13, "Gris"); x.MaxWidth = 420; x.TextAlignment = TextAlignment.Right; l.Add(UI.Ligne(null, a, null, x)); } }
      if (p.D == Rayonnage.Maison && p.Licence != "Windows") { var qr = Envoi.EnImage(Qr.Faire(p.Lien)); qr.Width = qr.Height = 132; System.Windows.Automation.AutomationProperties.SetName(qr, "QR code"); l.Add(UI.Ligne(null, "Sur ton téléphone", "Scanne ce code avec l'appareil photo : il ouvre la page de téléchargement.", new Border { Background = Brushes.White, Padding = new Thickness(8), CornerRadius = new CornerRadius(8), Child = qr, Margin = new Thickness(0, 6, 0, 6) })); }
      L("Vient de", p.D == Rayonnage.Maison ? "MyBlackWhite, sur GitHub" : p.D == Rayonnage.Choix ? "Son éditeur, par winget (Microsoft)" : p.D == Rayonnage.Store ? "Microsoft Store" : "GitHub, " + p.Id); L("Version", p.Version); if (p.Sortie.Year > 2000) L("Publiée en", Inutile.Quand(p.Sortie)); if (p.D == Rayonnage.GitHub) { L("Licence libre", p.Licence == "NOASSERTION" ? "À lire sur sa page" : p.Licence); L("Fichier", p.Fichier.Nom + ", " + Nettoyage.Lisible(p.Fichier.Taille)); L("Contrôle", p.Fichier.Empreinte != null ? "Empreinte comparée avant l'installation" : "Signature vérifiée avant l'installation"); } if (p.D == Rayonnage.Store) L("Avis", p.Avis > 0 ? p.Avis.ToString("0.#") + " sur 5" + (p.Licence != "" ? ", " + p.Licence : "") : "Aucun pour l'instant"); L("Prix", p.Prix); if (p.Lien != null) { var o = UI.Bouton("Ouvrir", () => Applis.Lancer(p.Lien), "Second"); l.Add(UI.Ligne(null, "Sa page sur internet", null, o)); } s.Children.Add(UI.Groupe(l)); vue.Content = s; vue.ScrollToTop();
    }
  }
  /// <summary>Attend que les doigts s'arrêtent avant de chercher.</summary>
  sealed class DispatcherTimer2 { readonly System.Windows.Threading.DispatcherTimer t; public DispatcherTimer2(int ms, Action a) { t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) }; t.Tick += (s, e) => { t.Stop(); a(); }; } public void Relancer() { t.Stop(); t.Start(); } public void Arreter() => t.Stop(); }
}
