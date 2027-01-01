using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Microsoft.Web.WebView2.Core;

namespace Limpide {
  // Encore le navigateur : glisser les onglets, vidéo dans un coin, lecture, traduction, favoris repris et moteurs de recherche au choix.
  sealed partial class Navigateur {
    // ---- Les pages de Limpide : une seule de chaque, dans un onglet ----
    const string PReglages = "Réglages", PHistorique = "Historique", PCles = "Mots de passe", PFavoris = "Favoris", PRaccourcis = "Raccourcis clavier", PMoteur = "Moteur de recherche", PExtensions = "Extensions";
    void OuvrirPage(string nom) { var d = onglets.FirstOrDefault(x => x.Page == nom); if (d != null) { Choisir(d); return; } var o = ici != null && ici.Url == null && ici.Page == null ? ici : Nouveau(null, false); o.Page = nom; o.Nom.Text = o.Titre = nom; Choisir(o); }
    void DessinerPage(string nom) { switch (nom) { case PReglages: LesReglages(); break; case PHistorique: LaListe(false); break; case PFavoris: LaListe(true); break; case PCles: LesCles(); break; case PRaccourcis: LesRaccourcis(); break; case PMoteur: LeMoteur(); break; case PExtensions: LesExtensions(); break; } }
    StackPanel Feuille(string titre, string detail = null) { var s = new StackPanel { Width = 620, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 24, 0, 30) }; var t = UI.Texte(titre, 20, "Texte", true); t.Margin = new Thickness(4, 0, 0, 4); s.Children.Add(t); if (detail != null) { var d = UI.Texte(detail, 13, "Gris"); d.Margin = new Thickness(4, 0, 0, 12); s.Children.Add(d); } page.Children.Add(new ScrollViewer { Content = s, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }); return s; }

    void LesRaccourcis() {
      var s = Feuille("Raccourcis clavier"); void G(string t, string l) { var h = UI.Texte(t, 14, "Texte", true); h.Margin = new Thickness(4, 16, 0, 8); s.Children.Add(h); s.Children.Add(UI.Groupe(l.Split('|').Select(x => x.Split('=')).Select(x => (UIElement)UI.Ligne(null, x[0], null, UI.Texte(x[1], 12.5, "Gris", true))))); }
      G("Onglets", "Nouvel onglet=Ctrl+T|Fermer l'onglet=Ctrl+W|Fermer tous les onglets=Ctrl+Maj+W|Rouvrir ce qui vient d'être fermé=Ctrl+Maj+T|Tous les onglets, en grille=Ctrl+Maj+A|Mettre l'onglet dans un groupe=Ctrl+G|Onglet suivant=Ctrl+Tab|Onglet 1 à 8, ou le dernier=Ctrl+1 … 9");
      G("Dans une page", "Écrire une adresse=Ctrl+L|Garder en favori=Ctrl+D|Chercher dans la page=Ctrl+F|Mode lecture=F9|Traduire, ou revenir à l'original=Ctrl+Maj+L|Vidéo dans un coin=Ctrl+Maj+V|Recharger=F5"); G("Le reste", "Historique=Ctrl+H|Favoris=Ctrl+Maj+O|Mots de passe=Ctrl+Maj+P|Changer de profil=Ctrl+Maj+M|Nouvelle fenêtre=Ctrl+N|Fenêtre privée=Ctrl+Maj+N|Réglages=Ctrl+,|Cette liste=F1");
    }

    // ---- Accorder le moteur de recherche ----
    void LeMoteur() {
      var c = Livre; var s = Feuille("Moteur de recherche", "Choisis ton moteur, puis ce que tu veux voir sur ses pages."); var w = new WrapPanel { Margin = new Thickness(0, 0, 0, 14) }; s.Children.Add(w); var b = new List<Button>();
      foreach (var x in Toiles.Chercheurs) { Button k = null; k = UI.Bouton(x.nom, () => { c.Chercheur = x.url; Appliquer(); foreach (var y in b) y.SetResourceReference(StyleProperty, y == k ? "ToucheClaire" : "Touche"); }, (c.Chercheur ?? Toiles.Chercheurs[0].url) == x.url ? "ToucheClaire" : "Touche"); k.Height = 38; k.Padding = new Thickness(18, 0, 18, 0); k.Margin = new Thickness(0, 0, 6, 0); System.Windows.Automation.AutomationProperties.SetName(k, "Chercher avec " + x.nom); b.Add(k); w.Children.Add(k); }
      var h = UI.Texte("Afficher sur la page de résultats", 14, "Texte", true); h.Margin = new Thickness(4, 4, 0, 8); s.Children.Add(h); s.Children.Add(UI.Groupe(Moteur.Cachables.Select(x => (UIElement)UI.Ligne(null, x.nom, x.detail, UI.Inter(!c.Caches.Contains(x.cle), v => { c.Caches.Remove(x.cle); if (!v) c.Caches.Add(x.cle); Appliquer(); }, x.nom))))); var n = UI.Texte("Valable pour les prochaines recherches. Un moteur peut changer ses pages : si quelque chose réapparaît, c'est à corriger dans Limpide.", 12, "Gris"); n.Margin = new Thickness(4, 10, 0, 0); s.Children.Add(n);
    }

    // ---- Glisser un onglet ----
    Onglet tire; double tireX; bool glisse; Ensemble survole;
    void Saisir(Onglet o, MouseButtonEventArgs e) { tire = o; tireX = e.GetPosition(rangee).X; }
    void SuivreSouris() {
      rangee.PreviewMouseMove += (s, e) => { if (tire == null) return; if (e.LeftButton != MouseButtonState.Pressed || !onglets.Contains(tire)) { Lacher(); return; } var x = e.GetPosition(rangee).X; if (!glisse) { if (Math.Abs(x - tireX) < 8) return; glisse = true; if (tire != ici) Choisir(tire); rangee.CaptureMouse(); } Glisser(x); e.Handled = true; };
      rangee.PreviewMouseLeftButtonUp += (s, e) => { if (glisse) e.Handled = true; Lacher(); }; rangee.LostMouseCapture += (s, e) => { if (glisse && !rangee.IsMouseCaptured) { glisse = false; tire = null; } };
    }
    void Lacher() { var g = glisse; glisse = false; tire = null; survole = null; if (g) rangee.ReleaseMouseCapture(); }
    void Glisser(double x) {
      var o = tire; foreach (FrameworkElement f in rangee.Children) {
        var a = f.TranslatePoint(new Point(), rangee).X; if (x < a || x >= a + f.ActualWidth) continue; if (f == o.Touche) { survole = null; return; }
        var g = Groupes.FirstOrDefault(y => y.Touche == f); if (g != null) { if (survole == g) return; survole = g; if (o.Groupe == g) { o.Groupe = null; onglets.Remove(o); int k = onglets.FindIndex(y => y.Groupe == g); onglets.Insert(Math.Max(0, k), o); Ranger(); } else Grouper(o, g); return; }
        survole = null; var t = onglets.FirstOrDefault(y => y.Touche == f); if (t == null) return; int i = onglets.IndexOf(o), j = onglets.IndexOf(t); if (j > i ? x < a + f.ActualWidth / 2 : x > a + f.ActualWidth / 2) return; onglets.RemoveAt(i); onglets.Insert(j, o); var av = j > 0 ? onglets[j - 1].Groupe : null; var ap = j + 1 < onglets.Count ? onglets[j + 1].Groupe : null; if (av != null && av == ap) o.Groupe = av; else if (o.Groupe != av && o.Groupe != ap) o.Groupe = null; Ranger(); return;
      }
    }

    // ---- Une vidéo dans un coin, qui survit au navigateur ----
    public const string LaVideo = "[...document.querySelectorAll('video')].filter(v=>v.readyState>0&&v.videoWidth>0).sort((a,b)=>(b.paused?0:1e9)+b.clientWidth*b.clientHeight-(a.paused?0:1e9)-a.clientWidth*a.clientHeight)[0]";
    public bool Est(Profil p, bool pr) => profil == p && prive == pr;
    async void Detacher() {
      var o = ici; var c = o?.Vue?.CoreWebView2; if (c == null) return; try {
        if (await c.ExecuteScriptAsync("!!(" + LaVideo + ")") != "true") { MessageBox.Show(this, "Pas de vidéo lancée sur cette page. Lance-la d'abord, puis recommence.", "Navigateur"); return; } if (ici != o || o.Vue?.CoreWebView2 != c) return;
        if (c.ContainsFullScreenElement) await c.ExecuteScriptAsync("document.exitFullscreen()"); var i = onglets.IndexOf(o); page.Children.Remove(o.Vue); onglets.Remove(o); ici = null; o.Comptes = o.AttenteVue = false; var m = new Mini(o, profil, prive); if (onglets.Count == 0) Nouveau(null); else { Ranger(); Choisir(onglets[Math.Min(i, onglets.Count - 1)]); } m.Show();
        // Le plein écran d'une page remplit la fenêtre qui la contient : ici, la petite. Le moteur exige un geste de l'utilisateur, et c'en est un.
        await c.CallDevToolsProtocolMethodAsync("Runtime.evaluate", "{\"userGesture\":true,\"awaitPromise\":true,\"expression\":" + Json("(async v=>{if(!v)return;const joue=!v.paused;await v.requestFullscreen();if(joue)v.play()})(" + LaVideo + ")") + "}");
      } catch (Exception e) { Journal.Note("vidéo", e); }
    }
    public void Recevoir(string url, double secondes) { var v = ici?.Url == null && ici?.Page == null ? ici : null; if (v != null) { v.Reprise = secondes; Aller(v, url); } else Nouveau(url, false).Reprise = secondes; if (v == null) Choisir(onglets.Last(x => x.Url == url)); }
    static async Task Revenir(Onglet o, CoreWebView2 c) { if (o.Reprise <= 1) return; var t = o.Reprise.ToString(System.Globalization.CultureInfo.InvariantCulture); o.Reprise = 0; await c.ExecuteScriptAsync("(()=>{let n=0;const f=()=>{const v=" + LaVideo + ";if(v&&v.duration>" + t + "){v.currentTime=" + t + ";return}if(++n<40)setTimeout(f,300)};f()})()"); }

    // ---- Mode lecture ----
    async void Lire() {
      var o = ici; var c = o?.Vue?.CoreWebView2; if (c == null) return; try {
        var b = Encoding.UTF8.GetString(Pieces.Lire("Readability.js")); int i = b.LastIndexOf("if (typeof module", StringComparison.Ordinal); if (i > 0) b = b.Substring(0, i); var t = Encoding.UTF8.GetString(Pieces.Lire("lecture.js")).Replace("__REGLAGE__", "{\"taille\":" + Livre.Lettres + ",\"fond\":" + Json(Livre.Papier) + "}");
        if (await c.ExecuteScriptAsync("(()=>{" + b + "\nreturn " + t.Substring(t.IndexOf("((reglage)", StringComparison.Ordinal)) + "})()") == "\"rien\"") MessageBox.Show(this, "Pas d'article à lire sur cette page.", "Navigateur"); } catch (Exception e) { Journal.Note("lecture", e); }
    }

    // ---- Traduction, sur ce PC ----
    [DataContract] sealed class Langue { [DataMember(Name = "langue")] public string Annonce { get; set; } [DataMember(Name = "texte")] public string Texte { get; set; } }
    static async Task<string> Parler(CoreWebView2 c) { var r = await c.ExecuteScriptAsync(Encoding.UTF8.GetString(Pieces.Lire("langue.js"))); var ser = new DataContractJsonSerializer(typeof(string)); string j; using (var m = new MemoryStream(Encoding.UTF8.GetBytes(r))) j = (string)ser.ReadObject(m); if (j == null) return ""; Langue l; using (var m = new MemoryStream(Encoding.UTF8.GetBytes(j))) l = (Langue)new DataContractJsonSerializer(typeof(Langue)).ReadObject(m); return Traducteur.Deviner(l.Annonce, l.Texte); }
    /// <summary>Le bouton n'apparaît que sur une page dans une autre langue.</summary>
    async Task Ecouter(Onglet o, CoreWebView2 c) { try { var u = c.Source; if (!u.StartsWith("http")) return; var l = await Parler(c); if (o.Vue?.CoreWebView2 == c && c.Source == u) { o.Langue = l; Etat(); } } catch { } }       // page partie entre-temps
    async void Traduire() {
      var o = ici; var c = o?.Vue?.CoreWebView2; if (c == null) return; try {
        if (o.Traduit != null) { o.Traduit = null; o.Info = null; await c.ExecuteScriptAsync("window.__limpideTraduit&&__limpideTraduit.rendre()"); Etat(); return; }
        var de = string.IsNullOrEmpty(o.Langue) ? await Parler(c) : o.Langue; if (de == "fr" || de == "") { MessageBox.Show(this, de == "fr" ? "Cette page est déjà en français." : "Je ne reconnais pas la langue de cette page.", "Navigateur"); return; }
        var p = Traducteur.Paires(de).Count(x => !Traducteur.La(x)); o.Info = p > 0 ? "Téléchargement de la langue : environ " + p * 30 + " Mo, une seule fois…" : "Traduction…"; Barrer(); var u = c.Source; await Traducteur.Preparer(de, Livre); if (o.Vue?.CoreWebView2 != c || c.Source != u) return; o.Traduit = de; o.Info = "Page en " + Traducteur.Nom(de) + ", traduite sur ton PC"; await c.ExecuteScriptAsync(Encoding.UTF8.GetString(Pieces.Lire("traduire.js"))); Etat();
      } catch (Exception e) { o.Traduit = null; o.Info = null; Etat(); Journal.Note("traduction", e); MessageBox.Show(this, e is System.Net.Http.HttpRequestException ? "Pas réussi à télécharger la langue. Vérifie ta connexion." : "Traduction impossible : " + e.Message, "Navigateur"); }
    }
    async void Rendre(Onglet o, CoreWebView2 c, int id, string[] textes) {
      string[] r = null; try { r = await Traducteur.Traduire(o.Traduit, textes, Livre); } catch (Exception e) { if (!(e is OperationCanceledException)) Journal.Note("traduction", e); }
      try { if (o.Vue?.CoreWebView2 == c && o.Traduit != null) await c.ExecuteScriptAsync("window.__limpideTraduit&&__limpideTraduit.recevoir(" + id + "," + (r == null ? "null" : "[" + string.Join(",", r.Select(Json)) + "]") + ")"); } catch { }
    }

    // ---- Favoris de Chrome, Edge ou Brave ----
    [DataContract] internal sealed class Noeud { [DataMember(Name = "type")] public string Genre { get; set; } [DataMember(Name = "name")] public string Nom { get; set; } [DataMember(Name = "url")] public string Url { get; set; } [DataMember(Name = "children")] public Noeud[] Enfants { get; set; } }
    [DataContract] sealed class Racines { [DataMember(Name = "bookmark_bar")] public Noeud Barre { get; set; } [DataMember(Name = "other")] public Noeud Autres { get; set; } [DataMember(Name = "synced")] public Noeud Mobile { get; set; } }
    [DataContract] sealed class Marques { [DataMember(Name = "roots")] public Racines Racines { get; set; } }
    internal static List<Lieu> LireFavoris(string json) { Marques m; using (var s = new MemoryStream(Encoding.UTF8.GetBytes(json))) m = (Marques)new DataContractJsonSerializer(typeof(Marques)).ReadObject(s); var l = new List<Lieu>(); void V(Noeud n, int p) { if (n == null || p > 30) return; if (n.Url != null && (n.Url.StartsWith("http://") || n.Url.StartsWith("https://"))) l.Add(new Lieu { Url = n.Url, Titre = string.IsNullOrWhiteSpace(n.Nom) ? Toiles.Court(n.Url) : n.Nom }); foreach (var e in n.Enfants ?? new Noeud[0]) V(e, p + 1); } V(m?.Racines?.Barre, 0); V(m?.Racines?.Mobile, 0); V(m?.Racines?.Autres, 0); return l.GroupBy(x => x.Url).Select(g => g.First()).ToList(); }
    void ReprendreFavoris(Button sous) {
      var m = new ContextMenu(); var b = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData); foreach (var (nom, d) in new[] { ("Chrome", @"Google\Chrome"), ("Edge", @"Microsoft\Edge"), ("Brave", @"BraveSoftware\Brave-Browser"), ("Vivaldi", "Vivaldi") }) try { var u = Path.Combine(b, d, "User Data"); if (!Directory.Exists(u)) continue; foreach (var p in Directory.GetDirectories(u)) { var f = Path.Combine(p, "Bookmarks"); if (!File.Exists(f)) continue; var l = LireFavoris(File.ReadAllText(f)); if (l.Count == 0) continue; var q = Path.GetFileName(p); var qui = Extrait(Lisible(Path.Combine(p, "Preferences")), "\"profile\"\\s*:\\s*\\{.*?\"name\"\\s*:\\s*\"([^\"]+)\"") ?? q; m.Items.Add(UI.Entree(nom + " – " + qui + " (" + l.Count + ")", () => { int n = 0; foreach (var x in l) if (!Livre.EstFavori(x.Url)) { Livre.Favoris.Add(x); n++; } Livre.Ecrire(); Choisir(ici); MessageBox.Show(this, n == 0 ? "Tu les avais déjà tous." : n + " favoris ajoutés.", "Navigateur"); })); } } catch (Exception e) { Journal.Note("favoris", e); }
      if (m.Items.Count == 0) m.Items.Add(UI.Entree("Aucun favori trouvé dans Chrome, Edge, Brave ou Vivaldi", () => { }, null, false)); Deplier(m, sous);
    }

    // ---- Sauvegarde des mots de passe ----
    async void SauverCles() {
      if (profil.Coffre.Cles.Count == 0) { MessageBox.Show(this, "Il n'y a pas encore de mot de passe à sauvegarder.", "Navigateur"); return; } if (!await Coffre.Autoriser()) return; var r = Fiche("Sauvegarder les mots de passe", "Choisis un code d'au moins 8 caractères. Sans lui, le fichier ne s'ouvre pas, même pour moi : note-le quelque part.", "Continuer", new[] { ("Code", "", false), ("Le même code, encore", "", false) }); if (r == null) return; var v = r.Value.v; if (v[0].Length < 8 || v[0] != v[1]) { MessageBox.Show(this, v[0] != v[1] ? "Les deux codes sont différents." : "Il faut au moins 8 caractères.", "Navigateur"); return; }
      var d = new Microsoft.Win32.SaveFileDialog { Title = "Où garder la sauvegarde ? Une clé USB, c'est bien.", FileName = "Mots de passe " + profil.Nom + ".limpide", Filter = "Sauvegarde de Limpide|*.limpide" }; foreach (var c in Path.GetInvalidFileNameChars()) d.FileName = d.FileName.Replace(c, '-'); if (d.ShowDialog(this) != true) return; try { var cf = profil.Coffre; var b = await Task.Run(() => cf.Sauver(v[0])); File.WriteAllBytes(d.FileName, b); MessageBox.Show(this, cf.Cles.Count + " mots de passe sauvegardés.\nPour les reprendre : « Importer », puis ce fichier et ton code.", "Navigateur"); } catch (Exception e) { Journal.Note("coffre", e); MessageBox.Show(this, "Pas réussi : " + e.Message, "Navigateur"); }
    }
    bool ReprendreCles(byte[] f) { if (!Coffre.EstSauvegarde(f)) return false; var r = Fiche("Reprendre une sauvegarde", "Le code choisi le jour de la sauvegarde.", "Ouvrir", new[] { ("Code", "", false) }); if (r == null) return true; int n = profil.Coffre.Reprendre(f, r.Value.v[0]); if (n >= 0 && ici?.Page == PCles) Choisir(ici); MessageBox.Show(this, n < 0 ? "Ce code n'ouvre pas ce fichier." : n + " mots de passe repris.", "Navigateur"); return true; }
  }
}
