using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.Serialization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Shell;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Limpide {
  [DataContract] class Extension { [DataMember] public string Id, Nom, Version, Page, Ou; [DataMember] public string[] Droits; [DataMember] public bool Eteinte, Nouvelle; }

  /// <summary>Les extensions de la boutique Chrome. Le fichier vient de Google, et sa signature est vérifiée avant d'ouvrir quoi que ce soit.</summary>
  static class Extensions {
    public const string Boutique = "https://chromewebstore.google.com/"; static string Dossier => Path.Combine(Moteur.Dossier, "Extensions");
    const string Service = "https://clients2.google.com/service/update2/crx?acceptformat=crx2,crx3&prodversion=";
    static readonly HttpClient web = new HttpClient { Timeout = TimeSpan.FromMinutes(3), MaxResponseContentBufferSize = 200000000 };
    public static string IdBoutique(string url) { var m = Regex.Match(url ?? "", @"^https://chromewebstore\.google\.com/detail/(?:[^/?#]+/)?([a-p]{32})(?:[/?#]|$)"); return m.Success ? m.Groups[1].Value : null; }

    // ---- La boutique ----
    static string Moi(string v) => Regex.Match(v ?? "", @"^[\d.]+").Value is var x && x != "" ? x : "140.0.0.0";
    public static async Task<byte[]> Telecharger(string id, string moteur) {
      ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; using (var r = await web.GetAsync(Service + Moi(moteur) + "&response=redirect&x=" + Uri.EscapeDataString("id=" + id + "&uc"))) { if (r.StatusCode == HttpStatusCode.NoContent || r.StatusCode == HttpStatusCode.NotFound) throw new InvalidDataException("cette extension n'existe pas dans la boutique Chrome, ou elle est trop ancienne pour le moteur"); r.EnsureSuccessStatusCode(); return await r.Content.ReadAsByteArrayAsync(); }
    }
    /// <summary>La version proposée si elle est différente, sinon null.</summary>
    public static async Task<string> Chercher(Extension e, string moteur) { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; var t = await web.GetStringAsync(Service + Moi(moteur) + "&response=updatecheck&x=" + Uri.EscapeDataString("id=" + e.Id + "&v=" + e.Version + "&uc")); var m = Regex.Match(t, "<updatecheck[^>]*>"); var v = Regex.Match(m.Value, "\\bversion=\"([\\d.]+)\""); return m.Value.Contains("status=\"ok\"") && v.Success && v.Groups[1].Value != e.Version ? v.Groups[1].Value : null; }

    // ---- Le fichier CRX : un en-tête signé, puis un zip ----
    static IEnumerable<(int champ, byte[] octets)> Champs(byte[] b) {
      int i = 0; ulong N() { ulong v = 0; for (int s = 0; s < 64; s += 7) { var x = b[i++]; v |= (ulong)(x & 127) << s; if (x < 128) return v; } throw new InvalidDataException("extension illisible"); }
      while (i < b.Length) { var k = N(); if ((k & 7) != 2) throw new InvalidDataException("extension illisible"); var l = N(); if (l > (ulong)(b.Length - i)) throw new InvalidDataException("extension illisible"); var o = new byte[l]; Buffer.BlockCopy(b, i, o, 0, (int)l); i += (int)l; yield return ((int)(k >> 3), o); }
    }
    static RSAParameters Cle(byte[] der) {       // SubjectPublicKeyInfo : deux nombres au fond de trois boîtes
      int i = 0; int T(byte type) { if (der[i++] != type) throw new InvalidDataException("clé illisible"); int l = der[i++]; if (l < 128) return l; int n = l & 127; if (n > 3) throw new InvalidDataException("clé illisible"); l = 0; while (n-- > 0) l = l << 8 | der[i++]; return l; }
      T(0x30); int a = T(0x30); i += a; T(3); i++; T(0x30); byte[] Nombre() { int l = T(2); while (l > 1 && der[i] == 0) { i++; l--; } var r = new byte[l]; Buffer.BlockCopy(der, i, r, 0, l); i += l; return r; } return new RSAParameters { Modulus = Nombre(), Exponent = Nombre() };
    }
    public static string Nommer(byte[] empreinte) => string.Concat(empreinte.Take(16).SelectMany(x => new[] { (char)('a' + (x >> 4)), (char)('a' + (x & 15)) }));
    /// <summary>Rend le zip et la clé de l'auteur, seulement si la signature est bonne et que c'est bien l'extension demandée.</summary>
    public static (byte[] zip, string cle) Verifier(byte[] crx, string id) {
      if (crx.Length < 16 || Encoding.ASCII.GetString(crx, 0, 4) != "Cr24" || BitConverter.ToInt32(crx, 4) != 3) throw new InvalidDataException("ce n'est pas une extension Chrome"); int n = BitConverter.ToInt32(crx, 8); if (n <= 0 || n > crx.Length - 12) throw new InvalidDataException("extension illisible"); var t = new byte[n]; Buffer.BlockCopy(crx, 12, t, 0, n); var c = Champs(t).ToList(); var signe = c.FirstOrDefault(x => x.champ == 10000).octets; if (signe == null) throw new InvalidDataException("extension sans signature");
      var tout = new MemoryStream(); var m = Encoding.ASCII.GetBytes("CRX3 SignedData\0"); tout.Write(m, 0, m.Length); tout.Write(BitConverter.GetBytes(signe.Length), 0, 4); tout.Write(signe, 0, signe.Length); tout.Write(crx, 12 + n, crx.Length - 12 - n); var octets = tout.ToArray();
      using (var h = SHA256.Create()) foreach (var (_, preuve) in c.Where(x => x.champ == 2)) { var p = Champs(preuve).ToList(); var cle = p.FirstOrDefault(x => x.champ == 1).octets; var s = p.FirstOrDefault(x => x.champ == 2).octets; if (cle == null || s == null || Nommer(h.ComputeHash(cle)) != id) continue; using (var r = RSA.Create()) { r.ImportParameters(Cle(cle)); if (!r.VerifyData(octets, s, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)) throw new InvalidDataException("la signature de l'extension est fausse"); } var z = new byte[crx.Length - 12 - n]; Buffer.BlockCopy(crx, 12 + n, z, 0, z.Length); return (z, Convert.ToBase64String(cle)); }
      throw new InvalidDataException("ce fichier n'est pas l'extension demandée");
    }
    public static Extension Poser(byte[] crx, string id) {
      var (zip, cle) = Verifier(crx, id); var tmp = Path.Combine(Dossier, id, "." + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(tmp); try {
        long total = 0; var racine = Path.GetFullPath(tmp) + "\\"; using (var a = new ZipArchive(new MemoryStream(zip))) foreach (var e in a.Entries) { var f = Path.GetFullPath(Path.Combine(tmp, e.FullName.Replace('/', '\\'))); if (!f.StartsWith(racine, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("extension piégée"); if (e.FullName.StartsWith("_metadata/")) continue; if (e.FullName.EndsWith("/")) { Directory.CreateDirectory(f); continue; } if ((total += e.Length) > 600000000) throw new InvalidDataException("extension trop grosse"); Directory.CreateDirectory(Path.GetDirectoryName(f)); e.ExtractToFile(f, true); }       // « _metadata » est réservé à la boutique : le moteur refuserait le dossier
        var mf = Path.Combine(tmp, "manifest.json"); var j = File.ReadAllText(mf); if (!Regex.IsMatch(j, "\"key\"\\s*:")) { int k = j.IndexOf('{'); File.WriteAllText(mf, j.Substring(0, k + 1) + "\"key\":\"" + cle + "\"," + j.Substring(k + 1)); }       // la clé garde le même nom que dans Chrome : sans elle, beaucoup d'extensions ne reconnaissent plus leur propre site
        var x = Lire(tmp, id); var ou = Path.Combine(Dossier, id, Regex.Replace(x.Version, @"[^\d.]", "") + "_" + Guid.NewGuid().ToString("N").Substring(0, 6)); Directory.Move(tmp, ou); x.Ou = ou; return x;
      } catch { try { Directory.Delete(tmp, true); } catch { } throw; }
    }
    static string Texte(string f) { try { return File.Exists(f) && new FileInfo(f).Length < 4000000 ? File.ReadAllText(f) : ""; } catch { return ""; } }
    static string Mot(string j, string motif) { var m = Regex.Match(j, motif); return m.Success ? Regex.Unescape(m.Groups[1].Value.Replace("\\/", "/")) : null; }
    public static string Nom(string d) { var j = Texte(Path.Combine(d, "manifest.json")); var n = Mot(j, "(?m)^\\s*(?:\\{\\s*)?\"name\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)+)\"") ?? Mot(j, "\"name\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)+)\""); if (n == null || !n.StartsWith("__MSG_")) return n ?? ""; var k = Regex.Escape(n.Substring(6, Math.Max(0, n.Length - 8))); foreach (var l in new[] { "fr", Mot(j, "\"default_locale\"\\s*:\\s*\"([A-Za-z_]+)\"") ?? "en", "en" }) { var v = Mot(Texte(Path.Combine(d, "_locales", l, "messages.json")), "(?i)\"" + k + "\"\\s*:\\s*\\{[^}]*?\"message\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)+)\""); if (v != null) return v; } return n; }
    public static Extension Lire(string d, string id) { var j = Texte(Path.Combine(d, "manifest.json")); var v = Mot(j, "\"version\"\\s*:\\s*\"([\\d.]+)\""); if (v == null) throw new InvalidDataException("extension incomplète"); return new Extension { Id = id, Nom = Nom(d), Version = v, Page = (Mot(j, "\"default_popup\"\\s*:\\s*\"([^\"]+)\"") ?? Mot(j, "\"options_ui\"\\s*:\\s*\\{[^}]*\"page\"\\s*:\\s*\"([^\"]+)\"") ?? Mot(j, "\"options_page\"\\s*:\\s*\"([^\"]+)\""))?.TrimStart('/'), Ou = d, Droits = Droits(j) }; }
    /// <summary>Ce que l'extension pourra faire, en clair.</summary>
    public static string[] Droits(string j) {
      var b = new HashSet<string>(Regex.Matches(j, "\"(?:permissions|host_permissions|matches)\"\\s*:\\s*\\[([^\\]]*)\\]").Cast<Match>().SelectMany(m => Regex.Matches(m.Groups[1].Value, "\"([^\"]+)\"").Cast<Match>().Select(x => x.Groups[1].Value))); var r = new List<string>(); void D(string t, params string[] q) { if (q.Any(b.Contains)) r.Add(t); }
      if (b.Any(x => x == "<all_urls>" || Regex.IsMatch(x, @"^(\*|https?)://\*/"))) r.Add("Voir et changer tout ce que tu fais sur tous les sites"); else { var s = b.Where(x => x.Contains("://")).Select(x => Regex.Match(x, @"://(?:\*\.)?([^/]+)").Groups[1].Value).Where(x => x != "").Distinct().OrderBy(x => x).ToList(); if (s.Count > 0) r.Add("Voir et changer " + string.Join(", ", s.Take(4)) + (s.Count > 4 ? " et " + (s.Count - 4) + " autres sites" : "")); }
      D("Lire ton historique", "history"); D("Lire tes favoris", "bookmarks"); D("Lire les cookies de ces sites", "cookies"); D("Voir ce que tu copies", "clipboardRead"); D("Gérer tes téléchargements", "downloads"); D("Parler à un programme de ton PC", "nativeMessaging"); D("Changer ta connexion", "proxy"); D("Savoir où tu es", "geolocation"); D("Prendre le contrôle des pages (débogage)", "debugger"); return r.ToArray();
    }
    /// <summary>Celles que l'utilisateur a déjà dans Chrome, Edge ou Brave : on ne reprend que leur nom, le fichier vient de la boutique.</summary>
    public static List<(string id, string nom)> Ailleurs() {
      var l = new List<(string, string)>(); var b = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData); foreach (var n in new[] { @"Google\Chrome", @"Microsoft\Edge", @"BraveSoftware\Brave-Browser", "Vivaldi" }) try { var u = Path.Combine(b, n, "User Data"); if (!Directory.Exists(u)) continue; foreach (var p in Directory.GetDirectories(u)) { var x = Path.Combine(p, "Extensions"); if (!Directory.Exists(x)) continue; foreach (var i in Directory.GetDirectories(x)) { var id = Path.GetFileName(i); if (!Regex.IsMatch(id, "^[a-p]{32}$") || l.Any(y => y.Item1 == id)) continue; var d = Directory.GetDirectories(i).OrderByDescending(y => y).FirstOrDefault(); var nom = d == null ? "" : Nom(d); if (nom != "" && !nom.StartsWith("__MSG_")) l.Add((id, nom)); } } } catch (Exception e) { Journal.Note("extensions", e); } return l.OrderBy(x => x.Item2).ToList();
    }
    /// <summary>Jette les versions que plus aucun profil n'utilise.</summary>
    public static void Balayer() { try { if (!Directory.Exists(Dossier)) return; var garde = new HashSet<string>(Profils.I.Liste.SelectMany(p => p.Extensions ?? new List<Extension>()).Select(e => e.Ou ?? ""), StringComparer.OrdinalIgnoreCase); foreach (var i in Directory.GetDirectories(Dossier)) { foreach (var v in Directory.GetDirectories(i)) if (!garde.Contains(v)) try { Directory.Delete(v, true); } catch { } if (!Directory.EnumerateFileSystemEntries(i).Any()) Directory.Delete(i); } } catch (Exception e) { Journal.Note("extensions", e); } }
  }

  /// <summary>La petite fenêtre d'une extension, comme sous son icône dans Chrome.</summary>
  sealed class Bulle : Window {
    readonly WebView2 vue = new WebView2 { Margin = new Thickness(1) }; bool pret;
    public Bulle(Window parent, FrameworkElement sous, CoreWebView2Environment env, CoreWebView2ControllerOptions choix, Extension x, Action<string> ouvrir) {
      Owner = parent; Title = x.Nom; Width = 380; Height = 480; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; FontFamily = UI.Police; SetResourceReference(BackgroundProperty, "Bord"); SourceInitialized += (s, e) => { int v = 2; try { Natif.DwmSetWindowAttribute(UI.Poignee(this), 33, ref v, 4); } catch { } };
      var k = PresentationSource.FromVisual(parent)?.CompositionTarget?.TransformFromDevice.M11 ?? 1; var q = sous.PointToScreen(new Point(sous.ActualWidth, sous.ActualHeight)); double droite = q.X * k; Top = q.Y * k + 6; Left = droite - Width; Content = vue; Deactivated += (s, e) => { if (pret) Dispatcher.BeginInvoke(new Action(() => { try { Close(); } catch (InvalidOperationException) { } })); }; PreviewKeyDown += (s, e) => { if (e.Key == System.Windows.Input.Key.Escape) Close(); }; Closed += (s, e) => vue.Dispose();
      Loaded += async (s, e) => { try {
        await vue.EnsureCoreWebView2Async(env, choix); var c = vue.CoreWebView2; if (c == null) return; c.Settings.AreDefaultContextMenusEnabled = false; c.NewWindowRequested += (a, b) => { b.Handled = true; ouvrir(b.Uri); }; c.NavigationStarting += (a, b) => { if (!b.Uri.StartsWith("chrome-extension://" + x.Id + "/")) { b.Cancel = true; if (b.Uri.StartsWith("http")) { ouvrir(b.Uri); Close(); } } };
        c.NavigationCompleted += async (a, b) => { pret = true; for (int i = 0; i < 6; i++) try { await Task.Delay(i == 0 ? 60 : 400); var r = await c.ExecuteScriptAsync("(()=>{const b=document.body;if(!b)return '';const s=getComputedStyle(b),r=b.getBoundingClientRect();return Math.ceil(Math.max(r.width+parseFloat(s.marginLeft)+parseFloat(s.marginRight),b.scrollWidth))+'x'+Math.ceil(Math.max(r.height+parseFloat(s.marginTop)+parseFloat(s.marginBottom),b.scrollHeight))})()"); var t = r.Trim('"').Split('x'); if (t.Length != 2 || !double.TryParse(t[0], out var l) || !double.TryParse(t[1], out var h)) continue; Width = Math.Max(240, Math.Min(800, l + 2)); Height = Math.Max(120, Math.Min(600, h + 2)); Left = Math.Max(8, droite - Width); } catch { return; } };
        c.Navigate("chrome-extension://" + x.Id + "/" + x.Page); vue.Focus();
      } catch (Exception z) { Journal.Note("extension", z); try { Close(); } catch { } } };
    }
  }

  sealed partial class Navigateur {
    List<Extension> Siennes => profil.Extensions ?? (profil.Extensions = new List<Extension>());
    async Task<CoreWebView2ControllerOptions> Options() { var env = await Moteur.Ouvrir(Livre); if (choix == null) { choix = env.CreateCoreWebView2ControllerOptions(); choix.IsInPrivateModeEnabled = prive; if (profil.Cle != "") choix.ProfileName = profil.Cle; } return choix; }
    /// <summary>Parle au moteur sans ouvrir d'onglet.</summary>
    async Task Avec(Func<CoreWebView2Profile, string, Task> f) { var o = await Options(); var env = await Moteur.Ouvrir(Livre); var c = onglets.Select(x => x.Dort ? null : x.Vue?.CoreWebView2).FirstOrDefault(x => x != null); if (c != null) { await f(c.Profile, env.BrowserVersionString); return; } var k = await env.CreateCoreWebView2ControllerAsync(new IntPtr(-3), o); try { await f(k.CoreWebView2.Profile, env.BrowserVersionString); } finally { k.Close(); } }
    static async Task<CoreWebView2BrowserExtension> Trouver(CoreWebView2Profile p, string id) => (await p.GetBrowserExtensionsAsync()).FirstOrDefault(x => x.Id == id);
    static bool chaud;
    /// <summary>Dès la première lettre tapée, le moteur s'allume : il est prêt quand on appuie sur Entrée. Éteint tout seul si rien ne s'ouvre.</summary>
    async void Chauffer() { if (chaud || Ouvertes.Cast<Navigateur>().Any(f => f.onglets.Any(x => x.Vue != null)) || !Moteur.Present()) return; chaud = true; try { var o = await Options(); var k = await (await Moteur.Ouvrir(Livre)).CreateCoreWebView2ControllerAsync(new IntPtr(-3), o); await Task.Delay(8000); k.Close(); } catch (Exception e) { Journal.Note("moteur", e); } finally { chaud = false; } }
    void Noter() { Profils.I.Ecrire(); Etat(); if (ici?.Page == PExtensions) Choisir(ici); }
    void Dire(string t) { var o = ici; if (o?.Url == null) return; o.Info = t; Barrer(); }
    async void AjouterExtension(string id) {
      if (prive) { MessageBox.Show(this, "Les extensions ne marchent pas en fenêtre privée : elles verraient ce que tu y fais.", "Navigateur"); return; } var ou = ici; Dire("Téléchargement de l'extension…"); Cursor = System.Windows.Input.Cursors.AppStarting; try {
        await Avec(async (p, v) => { var b = await Extensions.Telecharger(id, v); var x = await Task.Run(() => Extensions.Poser(b, id)); if (ou != null) ou.Info = null; Barrer(); if (Fiche("Ajouter « " + x.Nom + " » ?", (x.Droits.Length == 0 ? "Elle ne demande rien de particulier." : "Elle pourra :\n• " + string.Join("\n• ", x.Droits)) + "\n\nN'ajoute que ce que tu connais : une extension voit ce que tu vois.", "Ajouter", new (string, string, bool)[0]) == null) { Extensions.Balayer(); return; } await Brancher(p, x); });
      } catch (Exception e) { Journal.Note("extension", e); MessageBox.Show(this, "L'extension n'a pas pu s'ajouter : " + Clair(e), "Navigateur"); } finally { Cursor = null; if (ou != null) ou.Info = null; Barrer(); }
    }
    static string Clair(Exception e) => e is HttpRequestException || e is TaskCanceledException ? "la boutique ne répond pas. Vérifie ta connexion." : e.Message;
    async Task Brancher(CoreWebView2Profile p, Extension x) { var e = await p.AddBrowserExtensionAsync(x.Ou); if (e.Id != x.Id) { await e.RemoveAsync(); throw new InvalidDataException("son nom ne correspond pas"); } var a = Siennes.FirstOrDefault(y => y.Id == x.Id); x.Eteinte = a?.Eteinte == true; if (x.Eteinte) await e.EnableAsync(false); if (string.IsNullOrWhiteSpace(x.Nom) || x.Nom.StartsWith("__MSG_")) x.Nom = e.Name; Siennes.RemoveAll(y => y.Id == x.Id); Siennes.Add(x); Noter(); }
    /// <summary>Tous les deux jours. Une nouvelle version qui demande plus de droits attend ton accord.</summary>
    async void ActualiserExtensions() {
      if (prive || Siennes.Count == 0 || DateTime.Now - profil.VuExtensions < TimeSpan.FromDays(2)) return; profil.VuExtensions = DateTime.Now; Profils.I.Ecrire(); foreach (var x in Siennes.ToList()) try { await Avec(async (p, v) => { if (await Extensions.Chercher(x, v) == null) return; var b = await Extensions.Telecharger(x.Id, v); var n = await Task.Run(() => Extensions.Poser(b, x.Id)); if (n.Droits.Except(x.Droits ?? new string[0]).Any()) { x.Nouvelle = true; Noter(); return; } if (Siennes.Contains(x)) await Brancher(p, n); }); } catch (Exception e) { Journal.Note("extension", e); }
    }
    async void OuvrirExtension(Extension x) { try { if (x.Page == null) { MessageBox.Show(this, x.Nom + " travaille toute seule : elle n'a pas de fenêtre à ouvrir.", "Navigateur"); return; } var o = await Options(); new Bulle(this, pieces, await Moteur.Ouvrir(Livre), o, x, u => Nouveau(u, true, ici)).Show(); } catch (Exception e) { Journal.Note("extension", e); MessageBox.Show(this, Clair(e), "Navigateur"); } }
    void MenuExtensions() { var m = new ContextMenu(); foreach (var x in Siennes.Where(y => !y.Eteinte)) m.Items.Add(UI.Entree(x.Nom, () => OuvrirExtension(x))); if (m.Items.Count > 0) m.Items.Add(new Separator()); m.Items.Add(UI.Entree("Gérer les extensions…", () => OuvrirPage(PExtensions))); Deplier(m, pieces); }
    void LesExtensions() {
      var s = Feuille(PExtensions, "Celles de la boutique Chrome. Elles ne valent que pour ce profil."); var h = new WrapPanel { Margin = new Thickness(0, 0, 0, 14) }; void B(string t, Action<Button> a) { Button b = null; b = UI.Bouton(t, () => a(b), "Second"); b.Margin = new Thickness(0, 0, 8, 0); h.Children.Add(b); } B("Ouvrir la boutique Chrome", b => Nouveau(Extensions.Boutique, true, ici));
      B("Reprendre celles de Chrome", b => { var m = new ContextMenu(); foreach (var x in Extensions.Ailleurs().Where(y => Siennes.All(z => z.Id != y.id))) m.Items.Add(UI.Entree(x.nom, () => AjouterExtension(x.id))); if (m.Items.Count == 0) m.Items.Add(UI.Entree("Rien à reprendre dans Chrome, Edge, Brave ou Vivaldi", () => { }, null, false)); Deplier(m, b); }); s.Children.Add(h);
      if (Siennes.Count == 0) { var n = UI.Texte("Aucune pour l'instant. Dans la boutique, ouvre une extension : Limpide te proposera de l'ajouter.", 13, "Gris"); n.Margin = new Thickness(4, 0, 0, 0); s.Children.Add(n); return; }
      s.Children.Add(UI.Groupe(Siennes.Select(x => { var d = new StackPanel { Orientation = Orientation.Horizontal }; void K(string t, string st, Action a) { var b = UI.Bouton(t, a, st); b.Margin = new Thickness(0, 0, 8, 0); b.VerticalAlignment = VerticalAlignment.Center; System.Windows.Automation.AutomationProperties.SetName(b, t + " " + x.Nom); d.Children.Add(b); } if (x.Nouvelle) K("Mettre à jour", "Principal", () => AjouterExtension(x.Id)); if (x.Page != null && !x.Eteinte) K("Ouvrir", "Second", () => OuvrirExtension(x)); K("Retirer", "Plat", () => RetirerExtension(x)); d.Children.Add(UI.Inter(!x.Eteinte, v => Basculer(x, v), x.Nom)); return (UIElement)UI.Ligne(null, x.Nom, x.Nouvelle ? "Une nouvelle version demande plus de droits." : "Version " + x.Version, d); })));
      var f = UI.Texte("Certaines extensions faites pour la barre de Chrome peuvent rester muettes ici.", 12, "Gris"); f.Margin = new Thickness(4, 10, 0, 0); s.Children.Add(f);
    }
    async void Basculer(Extension x, bool oui) { try { await Avec(async (p, v) => { var e = await Trouver(p, x.Id); if (e != null) await e.EnableAsync(oui); else if (oui) await p.AddBrowserExtensionAsync(x.Ou); }); x.Eteinte = !oui; } catch (Exception e) { Journal.Note("extension", e); MessageBox.Show(this, Clair(e), "Navigateur"); } Noter(); }
    async void RetirerExtension(Extension x) { try { await Avec(async (p, v) => { var e = await Trouver(p, x.Id); if (e != null) await e.RemoveAsync(); }); Siennes.Remove(x); Noter(); Extensions.Balayer(); } catch (Exception e) { Journal.Note("extension", e); MessageBox.Show(this, Clair(e), "Navigateur"); } }
  }
}
