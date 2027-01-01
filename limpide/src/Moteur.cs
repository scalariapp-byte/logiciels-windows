using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;

namespace Limpide {
  /// <summary>Les fichiers du moteur, rangés dans Limpide.exe. À part de Moteur : lire cette classe-ci ne doit rien charger.</summary>
  static class Pieces {
    /// <summary>À appeler au tout début : les fichiers du moteur sont rangés dans Limpide.exe.</summary>
    public static void Brancher() => AppDomain.CurrentDomain.AssemblyResolve += (s, a) => { var n = new AssemblyName(a.Name).Name; if (!n.StartsWith("Microsoft.Web.WebView2") && n != "PdfSharp") return null; var o = Lire(n + ".dll"); return o == null ? null : Assembly.Load(o); };
    /// <summary>Les composants libres contenus dans ce programme : leurs licences demandent de les citer.</summary>
    public static void Licences(System.Windows.Window w) { var web = Lire("WebView2.txt"); System.Windows.MessageBox.Show(w, Encoding.UTF8.GetString(Lire("LISEZ-MOI.txt") ?? new byte[0]) + (web == null ? "" : "\n\nMicrosoft WebView2\n" + Encoding.UTF8.GetString(web)), "Licences"); }
    public static byte[] Lire(string nom) { using (var s = typeof(Pieces).Assembly.GetManifestResourceStream(nom)) { if (s == null) return null; var b = new byte[s.Length]; int n = 0, k; while (n < b.Length && (k = s.Read(b, n, b.Length - n)) > 0) n += k; return b; } }
  }

  /// <summary>
  /// Le moteur web : celui de Chromium, que Windows possède déjà et que Microsoft met à jour (WebView2). Limpide n'embarque que les petits fichiers qui permettent de lui parler.
  /// Ils ne sont chargés qu'à l'ouverture du navigateur.
  /// </summary>
  static class Moteur {
    static CoreWebView2Environment env;
    /// <summary>Un de nos petits scripts, avec la liste des sites où l'utilisateur a coupé la protection.</summary>
    public static string Script(string nom, Carnet c0) { var t = Encoding.UTF8.GetString(Pieces.Lire(nom) ?? new byte[0]); var h = c0.SansFiltre.Where(x => x.All(c => char.IsLetterOrDigit(c) || c == '.' || c == '-')); return t.Replace("__SAUF__", Tableau(h)).Replace("__CACHES__", Tableau(c0.Caches.Where(x => Cachables.Any(y => y.cle == x)))); }
    static string Tableau(IEnumerable<string> l) => "[" + string.Join(",", l.Select(x => "\"" + x + "\"")) + "]";
    /// <summary>Ce qu'on peut cacher sur Google, DuckDuckGo, Bing et Qwant.</summary>
    public static readonly (string cle, string nom, string detail)[] Cachables = { ("ia", "Réponses et onglet IA", "Mode IA, Copilot, Duck.ai, résumés automatiques"), ("images", "Onglet Images", null), ("videos", "Onglet Vidéos", null), ("actus", "Onglet Actualités", null), ("cartes", "Onglet Cartes", null), ("achats", "Onglet Shopping", null), ("autres", "Autres onglets", "Livres, vols, finance, voyages, forums…"), ("idees", "Questions et recherches proposées", null), ("promos", "Promos et fenêtres du moteur", "Télécharger son navigateur, se connecter, donner son avis…"), ("annonces", "Annonces", "Repliées : un bouton les affiche") };
    public static string Dossier => Path.Combine(Config.Dossier, "Navigateur");

    static bool pret;
    static void Preparer() {
      if (pret) return; var a = RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? "arm64" : Environment.Is64BitProcess ? "x64" : "x86"; var b = Pieces.Lire("WebView2Loader." + a + ".dll");
      if (b != null) { var d = Path.Combine(Dossier, "chargeur", a); var f = Path.Combine(d, "WebView2Loader.dll"); Directory.CreateDirectory(d); if (!File.Exists(f) || !File.ReadAllBytes(f).SequenceEqual(b)) File.WriteAllBytes(f, b); CoreWebView2Environment.SetLoaderDllFolderPath(d); }
      pret = true;
    }
    /// <summary>Faux si Windows n'a pas le moteur (certains Windows 10 anciens).</summary>
    [MethodImpl(MethodImplOptions.NoInlining)] public static bool Present() { try { Preparer(); return !string.IsNullOrEmpty(CoreWebView2Environment.GetAvailableBrowserVersionString()); } catch (WebView2RuntimeNotFoundException) { return false; } catch (Exception e) { Journal.Note("moteur", e); return false; } }
    public static async Task<CoreWebView2Environment> Ouvrir(Carnet c0) {
      if (env != null) return env; Preparer(); Profils.I.Balayer(); var e = await CoreWebView2Environment.CreateAsync(null, Path.Combine(Dossier, "Donnees"), new CoreWebView2EnvironmentOptions("--no-pings --force-webrtc-ip-handling-policy=default_public_interface_only" + (c0.SansLecture ? " --autoplay-policy=user-gesture-required" : "")) { AreBrowserExtensionsEnabled = true }); e.BrowserProcessExited += (s, x) => { if (env == s) env = null; }; return env = env ?? e;
    }
  }

  /// <summary>Ce qu'on tape dans la barre, et les sites de pub et de pistage.</summary>
  static class Toiles {
    public static readonly (string nom, string url)[] Chercheurs = { ("DuckDuckGo", "https://duckduckgo.com/?q="), ("Google", "https://www.google.com/search?q="), ("Qwant", "https://www.qwant.com/?q="), ("Bing", "https://www.bing.com/search?q=") };
    public static string Comprendre(string t, string chercheur, bool epure = false) {
      t = (t ?? "").Trim(); if (t == "") return null;
      if (t.IndexOf(' ') < 0) {
        if (Uri.TryCreate(t, UriKind.Absolute, out var u) && (u.Scheme == "http" || u.Scheme == "https" || u.Scheme == "file")) return u.AbsoluteUri;
        int f = t.IndexOfAny(new[] { '/', '?', '#' }); var h = f < 0 ? t : t.Substring(0, f); int p = h.LastIndexOf(':'); if (p > 0 && p < h.Length - 1 && h.Skip(p + 1).All(char.IsDigit)) h = h.Substring(0, p); var m = h.Split('.');
        bool ip = m.Length == 4 && m.All(x => byte.TryParse(x, out _)), ici = h.Equals("localhost", StringComparison.OrdinalIgnoreCase);
        if (ip || ici || m.Length > 1 && m.All(x => x.Length > 0 && x.All(c => char.IsLetterOrDigit(c) || c == '-')) && m.Last().Length > 1 && m.Last().All(char.IsLetter)) { var x = (ip || ici ? "http://" : "https://") + t; if (Uri.TryCreate(x, UriKind.Absolute, out var v)) return v.AbsoluteUri; }
      }
      var ou = Chercheurs.Any(c => c.url == chercheur) ? chercheur : Chercheurs[0].url; return ou + Uri.EscapeDataString(t) + (epure && ou.StartsWith("https://www.google.") ? "&udm=14" : "");       // le filtre « Web » de Google : des liens, sans résumé ni carrousel
    }
    /// <summary>Les mots cherchés, si cette page est celle des résultats d'un moteur de recherche ou de YouTube.</summary>
    public static string Cherche(string url) {
      if (!Uri.TryCreate(url, UriKind.Absolute, out var u)) return null; var h = u.Host.StartsWith("www.") ? u.Host.Substring(4) : u.Host; var p = u.AbsolutePath; string cle = null;
      if (h == "youtube.com" && p == "/results") cle = "search_query"; else if (h.StartsWith("google.") && p == "/search" || h == "bing.com" && p == "/search" || h == "duckduckgo.com" && (p == "/" || p == "/html/") || h == "qwant.com" && p == "/" || h == "ecosia.org" && p == "/search" || h == "search.brave.com" && p == "/search") cle = "q"; if (cle == null) return null;
      foreach (var x in u.Query.TrimStart('?').Split('&')) if (x.StartsWith(cle + "=")) { var m = Uri.UnescapeDataString(x.Substring(cle.Length + 1).Replace('+', ' ')).Trim(); return m == "" ? null : m; } return null;
    }
    static readonly HashSet<string> marques = new HashSet<string>("gclid gclsrc dclid gbraid wbraid fbclid msclkid twclid ttclid yclid igshid igsh mc_eid mc_cid _hsenc _hsmi __hstc __hssc hsctatracking vero_id oly_anon_id oly_enc_id wickedid s_cid mkt_tok srsltid li_fat_id epik rdt_cid scid _openstat ml_subscriber ml_subscriber_hash".Split(' '));
    /// <summary>La même adresse, sans les marques qui suivent quelqu'un de site en site (utm_…, gclid, fbclid…). Null s'il n'y a rien à ôter.</summary>
    public static string Propre(string url) {
      int q = (url ?? "").IndexOf('?'); if (q < 0 || !url.StartsWith("http")) return null; int d = url.IndexOf('#'); if (d >= 0 && d < q) return null; var reste = d < 0 ? "" : url.Substring(d); var l = (d < 0 ? url.Substring(q + 1) : url.Substring(q + 1, d - q - 1)).Split('&');
      var g = l.Where(x => { var n = x.Split('=')[0].ToLowerInvariant(); return !n.StartsWith("utm_") && !marques.Contains(n); }).ToArray(); return g.Length == l.Length ? null : url.Substring(0, q) + (g.Length > 0 ? "?" + string.Join("&", g) : "") + reste;
    }
    public static string Hote(string u) => Uri.TryCreate(u, UriKind.Absolute, out var x) ? x.Host.ToLowerInvariant() : "";
    /// <summary>L'adresse sans ce qui n'apprend rien.</summary>
    public static string Court(string u) { if (string.IsNullOrEmpty(u) || u == "about:blank") return ""; if (!Uri.TryCreate(u, UriKind.Absolute, out var x) || x.Scheme != "http" && x.Scheme != "https") return u; var h = x.Authority.StartsWith("www.") ? x.Authority.Substring(4) : x.Authority; var r = x.PathAndQuery + x.Fragment; return h + (r == "/" ? "" : r); }

    // Régies et mesureurs les plus répandus. Liste courte exprès : chaque entrée n'est surveillée que si une page l'appelle.
    public static readonly string[] Pubs = ("doubleclick.net googlesyndication.com googleadservices.com googletagservices.com google-analytics.com googletagmanager.com adservice.google.com 2mdn.net amazon-adsystem.com adnxs.com criteo.com criteo.net taboola.com outbrain.com pubmatic.com rubiconproject.com openx.net casalemedia.com " +
      "smartadserver.com adsrvr.org bidswitch.net 3lift.com sharethrough.com teads.tv yieldlab.net indexww.com contextweb.com lijit.com sovrn.com gumgum.com media.net advertising.com adform.net adition.com improvedigital.com id5-sync.com liadm.com rlcdn.com bluekai.com demdex.net everesttech.net krxd.net " +
      "scorecardresearch.com quantserve.com quantcount.com chartbeat.com chartbeat.net hotjar.com mouseflow.com fullstory.com clarity.ms bat.bing.com mookie1.com exelator.com agkn.com tapad.com crwdcntrl.net eyeota.net zemanta.com ligatus.com adroll.com mgid.com revcontent.com propellerads.com popads.net popcash.net exoclick.com " +
      "adcolony.com applovin.com inmobi.com moatads.com adsafeprotected.com doubleverify.com serving-sys.com flashtalking.com innovid.com springserve.com spotxchange.com freewheel.tv fwmrm.net yieldmo.com triplelift.com onetag-sys.com seedtag.com ogury.io batch.com weborama.fr weborama.com atinternet.com xiti.com acpm.fr " +
      "mixpanel.com amplitude.com segment.io branch.io appsflyer.com adjust.com kochava.com ads-twitter.com analytics.tiktok.com ads.linkedin.com analytics.yahoo.com ads.yahoo.com an.yandex.ru mc.yandex.ru ad.gt a-mo.net adkernel.com smaato.net undertone.com viglink.com skimresources.com " +
      "omtrdc.net 2o7.net heapanalytics.com newrelic.com nr-data.net crazyegg.com luckyorange.com inspectlet.com smartlook.com contentsquare.net abtasty.com kameleoon.com dynamicyield.com optimizely.com statcounter.com histats.com matomo.cloud piwik.pro woopra.com kissmetrics.com parsely.com permutive.com lotame.com zeotap.com tiqcdn.com tealiumiq.com braze.com onesignal.com pushwoosh.com bluecava.com fingerprint.com fpjs.io addthis.com sharethis.com addtoany.com ml314.com bombora.com leadfeeder.com hs-analytics.net pardot.com marketo.net bounceexchange.com 33across.com yieldmanager.com sascdn.com ezoic.net primis.tech unrulymedia.com outbrainimg.com ct.pinterest.com tr.snapchat.com sc-static.net px.ads.linkedin.com snap.licdn.com events.redditmedia.com analytics.twitter.com static.ads-twitter.com").Split(' ');
    static readonly HashSet<string> Table = new HashSet<string>(Pubs);
    static string Regie(string hote) { for (var h = hote ?? ""; h.IndexOf('.') > 0; h = h.Substring(h.IndexOf('.') + 1)) if (Table.Contains(h)) return h; return null; }
    /// <summary>On ne coupe que ce qu'un autre site appelle : aller soi-même sur criteo.com reste possible.</summary>
    public static bool Bloque(string demande, string site) { if (Hote(demande) == "www.facebook.com" && Uri.TryCreate(demande, UriKind.Absolute, out var p) && (p.AbsolutePath == "/tr" || p.AbsolutePath.StartsWith("/tr/"))) return !Hote(site).EndsWith("facebook.com"); var r = Regie(Hote(demande)); return r != null && Regie(Hote(site)) != r; }
  }

  [DataContract] sealed class Lieu { [DataMember] public string Url; [DataMember] public string Titre; [DataMember] public int Fois; [DataMember] public DateTime Vu; [DataMember] public bool Mots;       /* une recherche : Titre = ce qui a été tapé */ [DataMember(EmitDefaultValue = false)] public string Groupe; [DataMember(EmitDefaultValue = false)] public int Teinte; }
  /// <summary>Favoris, historique et onglets de la dernière fois, sur ce PC seulement.</summary>
  [DataContract] sealed class Carnet {
    [DataMember] public List<Lieu> Favoris = new List<Lieu>(); [DataMember] public List<Lieu> Visites = new List<Lieu>(); [DataMember] public List<Lieu> Recherches = new List<Lieu>(); [DataMember] public List<Lieu> Dernier = new List<Lieu>(); [DataMember] public List<string> SansFiltre = new List<string>(); [DataMember] public string Chercheur; [DataMember] public bool PasDeFiltre;
    [DataMember] public bool Refuser = true, SansAvis = true, SansLecture = true, MotsDePasse = true, Strict = true, Propre = true, Reprendre; [DataMember] public List<string> Caches = new List<string>(depart); static readonly string[] depart = { "ia", "achats", "autres", "promos", "annonces" }; [DataMember] public int Lettres = 19; [DataMember] public string Papier = "sombre";
    /// <summary>0 coupée, 1 normale, 2 forte : un seul choix pour tout ce qui protège.</summary>
    public int Protection { get => PasDeFiltre ? 0 : Strict ? 2 : 1; set { PasDeFiltre = value == 0; Refuser = SansAvis = Propre = value > 0; Strict = value == 2; } }
    public bool Econome { get => Dodo > 0; set { Dodo = value ? 1 : 0; Range = value ? 30 : 0; } }
    [DataMember] public int Dodo = 1, Range = 30;       // minutes, 0 = jamais
    [OnDeserializing] void Defauts(StreamingContext c) { Refuser = SansAvis = SansLecture = MotsDePasse = Strict = Propre = true; Dodo = 1; Range = 30; Lettres = 19; Papier = "sombre"; }       // le désérialiseur n'appelle pas le constructeur
    string dossier = Moteur.Dossier; string Fichier => Path.Combine(dossier, "carnet.json");
    public static Carnet Lire(string dossier) {
      var la = Path.Combine(dossier, "carnet.json"); foreach (var f in new[] { la, la + ".avant" }) try { using (var s = File.OpenRead(f)) { var c = (Carnet)new DataContractJsonSerializer(typeof(Carnet)).ReadObject(s); c.Favoris = c.Favoris ?? new List<Lieu>(); c.Visites = c.Visites ?? new List<Lieu>(); c.Dernier = c.Dernier ?? new List<Lieu>(); c.Recherches = c.Recherches ?? new List<Lieu>(); c.SansFiltre = c.SansFiltre ?? new List<string>(); c.Caches = c.Caches ?? new List<string>(depart); c.dossier = dossier; return c; } } catch { }
      return new Carnet { dossier = dossier };
    }
    public void Ecrire() { try { Directory.CreateDirectory(dossier); var t = Fichier + ".tmp"; using (var s = File.Create(t)) new DataContractJsonSerializer(typeof(Carnet)).WriteObject(s, this); if (File.Exists(Fichier)) File.Replace(t, Fichier, Fichier + ".avant"); else File.Move(t, Fichier); } catch (Exception e) { Journal.Note("carnet", e); } }
    public void Visiter(string url, string titre) {
      if (!url.StartsWith("http")) return; var mots = Toiles.Cherche(url); if (mots != null) { Recherches.RemoveAll(x => string.Equals(x.Titre, mots, StringComparison.OrdinalIgnoreCase)); Recherches.Insert(0, new Lieu { Url = url, Titre = mots, Vu = DateTime.Now, Mots = true }); if (Recherches.Count > 300) Recherches.RemoveRange(300, Recherches.Count - 300); return; }
      int d = url.IndexOf('#'); if (d > 0 && !url.Substring(d).StartsWith("#/") && !url.Substring(d).StartsWith("#!")) url = url.Substring(0, d);       // même page, autre paragraphe
      var l = Visites.FirstOrDefault(x => x.Url == url); if (l == null) Visites.Add(l = new Lieu { Url = url }); l.Titre = titre; l.Fois++; l.Vu = DateTime.Now;
      if (Visites.Count > 2000) Visites = Visites.OrderByDescending(x => x.Vu).Take(1500).ToList();
    }
    public bool EstFavori(string url) => Favoris.Any(x => x.Url == url);
    public void Nommer(string url, string titre) { if (string.IsNullOrEmpty(titre)) return; var l = Visites.LastOrDefault(x => x.Url == url); if (l != null) l.Titre = titre; }
    public void Retirer(Lieu l) { Recherches.Remove(l); Visites.RemoveAll(x => x.Url == l.Url); Ecrire(); }
    /// <summary>Sans rien taper : le plus récent. Sinon : recherches, favoris, puis les pages les plus vues.</summary>
    public List<Lieu> Proposer(string q, int max = 8) {
      q = Applis.Simplifier(q ?? ""); if (q == "") return Recherches.Take(5).Concat(Visites.OrderByDescending(l => l.Vu).Take(max)).Take(max).ToList();
      var m = q.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); bool O(Lieu l) { var t = Applis.Simplifier(l.Titre ?? "") + " " + (l.Mots ? "" : Toiles.Court(l.Url).ToLowerInvariant()); return m.All(t.Contains); }
      var sites = Favoris.Where(O).Concat(Visites.Where(O).OrderByDescending(l => Toiles.Court(l.Url).StartsWith(q)).ThenByDescending(l => l.Fois).ThenByDescending(l => l.Vu)).GroupBy(l => l.Url).Select(g => g.First()).ToList(); var mots = Recherches.Where(O).Take(sites.Count == 0 ? max : 3).ToList(); return sites.Take(max - mots.Count).Concat(mots).ToList();
    }
  }
}
