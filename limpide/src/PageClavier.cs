using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Runtime.Serialization; using System.Threading.Tasks; using System.Windows; using System.Windows.Controls; using System.Windows.Input; using System.Windows.Interop; using System.Windows.Media; using System.Windows.Threading;

namespace Limpide {
  [DataContract] class Lien { [DataMember] public int Code; [DataMember] public string Raccourci; }
  [DataContract] class MemoireClavier { [DataMember] public List<Lien> Liens; }

  /// <summary>Le Keyz Titanium HE de The G-Lab, réglé d'ici : une ou deux actions par touche, selon la profondeur.</summary>
  static class Keyz {
    public const string Nom = "The G-Lab Keyz Titanium HE"; static readonly object un = new object(); static FauxClavier faux;
    static ITuyau Tuyau() { if (Environment.GetEnvironmentVariable("LIMPIDE_ESSAI") != null && Environment.GetEnvironmentVariable("LIMPIDE_CLAVIER") != null) return faux ?? (faux = new FauxClavier()); return Usb.Ouvrir(Magnetique.MARQUE, Magnetique.MODELE); }
    public static bool Branche => Environment.GetEnvironmentVariable("LIMPIDE_ESSAI") != null && Environment.GetEnvironmentVariable("LIMPIDE_CLAVIER") != null || Usb.Branche(Magnetique.MARQUE, Magnetique.MODELE);
    static string Origine => Path.Combine(Config.Dossier, "clavier-origine.bin"); public static bool Garde => File.Exists(Origine);
    /// <summary>Ouvre le clavier, agit, referme. Avant le tout premier changement, ses réglages sont copiés.</summary>
    public static Task<T> Faire<T>(Func<Magnetique, T> a, bool change = false) => Task.Run(() => { lock (un) using (var t = Tuyau()) { if (t == null) throw new IOException("Le clavier est branché, mais il ne répond pas aux réglages. Ferme la page web de The G-Lab si elle est ouverte, puis réessaie."); var m = new Magnetique(t); if (change && !Garde) { Directory.CreateDirectory(Config.Dossier); var c = m.Copie(); File.WriteAllBytes(Origine + ".neuf", c); File.Move(Origine + ".neuf", Origine); } return a(m); } });
    public static Task Remettre() => Faire(m => { m.Remettre(File.ReadAllBytes(Origine)); return 0; });

    // ---- Les touches : leur numéro dans le clavier, ce qui est écrit dessus, leur code, leur largeur ----
    public sealed class T { public int N, Code; public string Nom; public double L; }
    static T[] R(string s) => s.Split(' ').Select(x => { var p = x.Split('|'); return new T { N = int.Parse(p[0]), Nom = p[1].Replace('_', ' '), Code = int.Parse(p[2]), L = p.Length > 3 ? double.Parse(p[3], System.Globalization.CultureInfo.InvariantCulture) : 1 }; }).ToArray();
    public static readonly T[][] Rangs = {
      R("0|Échap|41 17|&_1|30 18|é_2|31 19|\"_3|32 20|'_4|33 21|(_5|34 22|-_6|35 23|è_7|36 24|8|37 25|ç_9|38 26|à_0|39 27|)|45 28|=|46 92|Retour|42|2 106|Suppr|76"),
      R("32|Tab|43|1.5 33|A|20 34|Z|26 35|E|8 36|R|21 37|T|23 38|Y|28 39|U|24 40|I|12 41|O|18 42|P|19 43|^|47 44|$|48 76|Entrée|40|1.5 107|Fin|77"),
      R("48|Verr_Maj|57|1.75 49|Q|4 50|S|22 51|D|7 52|F|9 53|G|10 54|H|11 55|J|13 56|K|14 57|L|15 58|M|51 59|ù|52 97|*|50|2.25 105|Page_↑|75"),
      R("64|Maj|225|1.25 98|<|100 65|W|29 66|X|27 67|C|6 68|V|25 69|B|5 70|N|17 71|,|16 72|;|54 73|:|55 74|!|56 75|Maj|229|1.75 90|↑|82 108|Page_↓|78"),
      R("80|Ctrl|224|1.25 81|Win|227|1.25 82|Alt|226|1.25 83|Espace|44|6.25 84|AltGr|230 85|Fn|0 87|Ctrl|228 88|←|80 89|↓|81 91|→|79"),
    };
    static readonly (int code, string nom)[] Plus = Enumerable.Range(0, 12).Select(i => (58 + i, "F" + (i + 1))).Concat(new[] { (70, "Impr. écran"), (71, "Arrêt défil"), (72, "Pause"), (73, "Inser"), (74, "Début"), (101, "Menu"), (231, "Win droite") }).ToArray();
    /// <summary>Les touches F13 à F24 n'existent sur aucun clavier courant : le clavier les envoie, et Limpide lance l'action choisie.</summary>
    public const int F13 = 0x68; static MemoireClavier mem; static MemoireClavier Mem { get { if (mem == null) { mem = Registre2.Lire<MemoireClavier>("clavier"); if (mem.Liens == null) mem.Liens = new List<Lien>(); } return mem; } }
    public static string Dire(int code) { if (code == 0) return "Rien"; if (code >= F13 && code < F13 + 12) { var l = Mem.Liens.FirstOrDefault(x => x.Code == code); var c = l == null ? null : Chaines.L.FirstOrDefault(x => x.Id == l.Raccourci); return c?.Nom ?? "F" + (code - F13 + 13); } var t = Rangs.SelectMany(x => x).FirstOrDefault(x => x.Code == code); if (t != null) return code == 229 || code == 228 ? t.Nom + " droite" : t.Nom; foreach (var (c2, n) in Plus) if (c2 == code) return n; return "Touche " + code; }
    public static int Code(Key k) { var v = KeyInterop.VirtualKeyFromKey(k); if (Etendues.TryGetValue(v, out var x)) return x; var s = Natif.MapVirtualKey((uint)v, 4); return Codes.TryGetValue((int)s, out var c) ? c : 0; }       // par l'emplacement de la touche : le même en AZERTY et en QWERTY
    static readonly Dictionary<int, int> Codes = Faire(); static readonly Dictionary<int, int> Etendues = new Dictionary<int, int> { [0x21] = 75, [0x22] = 78, [0x23] = 77, [0x24] = 74, [0x25] = 80, [0x26] = 82, [0x27] = 79, [0x28] = 81, [0x2D] = 73, [0x2E] = 76, [0x5B] = 227, [0x5C] = 231, [0x5D] = 101, [0xA3] = 228, [0xA5] = 230, [0x2C] = 70, [0x13] = 72 };       // celles que Windows confond avec le pavé numérique
    static Dictionary<int, int> Faire() {
      var d = new Dictionary<int, int>(); void S(int debut, params int[] c) { for (int i = 0; i < c.Length; i++) if (c[i] != 0) d[debut + i] = c[i]; }
      S(0x01, 41, 30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 45, 46, 42, 43, 20, 26, 8, 21, 23, 28, 24, 12, 18, 19, 47, 48, 40, 224, 4, 22, 7, 9, 10, 11, 13, 14, 15, 51, 52, 53, 225, 50, 29, 27, 6, 25, 5, 17, 16, 54, 55, 56, 229, 85, 226, 44, 57, 58, 59, 60, 61, 62, 63, 64, 65, 66, 67); d[0x56] = 100; d[0x57] = 68; d[0x58] = 69;
      return d;
    }
    /// <summary>Réserve une touche F13 à F24 pour un raccourci, en reprenant la sienne s'il en a déjà une.</summary>
    public static int Lier(Chaine c) { var l = Mem.Liens.FirstOrDefault(x => x.Raccourci == c.Id); if (l == null) { Mem.Liens.RemoveAll(x => Chaines.L.All(y => y.Id != x.Raccourci)); int n = Enumerable.Range(F13, 12).FirstOrDefault(i => Mem.Liens.All(x => x.Code != i)); if (n == 0) throw new IOException("Douze raccourcis sont déjà placés sur ton clavier : c'est le maximum."); Mem.Liens.Add(l = new Lien { Code = n, Raccourci = c.Id }); Registre2.Ecrire("clavier", Mem); Ecouter(); } return l.Code; }

    // ---- L'écoute : une touche réservée arrive, son raccourci part ----
    const int ID = 0x4B00; static IntPtr ou; static DispatcherTimer attente; static int enAttente; public static void Ecouter(IntPtr h) { ou = h; Ecouter(); }
    static void Ecouter() { if (ou == IntPtr.Zero) return; for (int i = 0; i < 12; i++) { Natif.UnregisterHotKey(ou, ID + i); if (Mem.Liens.Any(x => x.Code == F13 + i)) Natif.RegisterHotKey(ou, ID + i, 0x4000, (uint)(0x7C + i)); } }
    static readonly Dictionary<int, int> suivante = new Dictionary<int, int>();
    /// <summary>Un appui à fond passe toujours par l'appui léger. Quand les deux lancent un raccourci, on attend un instant le second : un seul part.</summary>
    public static bool Recu(int id) {
      int i = id - ID; if (i < 0 || i > 11) return false; int c = F13 + i; attente?.Stop(); if (enAttente != 0 && !(suivante.TryGetValue(enAttente, out var s) && s == c)) { var x = enAttente; enAttente = 0; Lancer(x); } enAttente = 0;
      if (!suivante.ContainsKey(c)) { Lancer(c); return true; } enAttente = c; if (attente == null) { attente = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(180) }; attente.Tick += (o, e) => { attente.Stop(); var x = enAttente; enAttente = 0; if (x != 0) Lancer(x); }; } attente.Start(); return true;
    }
    static void Lancer(int code) { var l = Mem.Liens.FirstOrDefault(x => x.Code == code); var c = l == null ? null : Chaines.L.FirstOrDefault(x => x.Id == l.Raccourci); Aspiration.Noter("clavier : " + code + " lance " + (c?.Nom ?? "rien")); if (c != null) { var _ = Chaines.Lancer(c); } }
    public static void Retenir(Magnetique.Etat e) { suivante.Clear(); foreach (var p in e.Etages.Values) if (p.Leger >= F13 && p.Leger < F13 + 12 && p.Fond >= F13 && p.Fond < F13 + 12) suivante[p.Leger] = p.Fond; }
    public static async void Demarrer(IntPtr h) { Ecouter(h); if (Mem.Liens.Count < 2) return; try { if (await Task.Run(() => Branche)) Retenir(await Faire(m => m.Tout())); } catch (Exception e) { Journal.Note("clavier", e); } }

    // ---- La page ----
    static int choisie = 49;
    public static async void Page(StackPanel s, Window f, Func<bool> encore) {
      var dit = UI.Texte("Recherche du clavier…", 13.5, "Gris"); dit.Margin = new Thickness(0, -6, 0, 16); s.Children.Add(dit); bool la = await Task.Run(() => Branche); if (!encore()) return;
      if (!la) { dit.Text = "Branche ton clavier en USB, puis reviens ici. Pour l'instant, Limpide sait régler la profondeur d'un seul modèle : le " + Nom + "."; return; }
      Magnetique.Etat e; try { e = await Faire(m => m.Tout()); } catch (Exception x) { dit.Text = x.Message; Journal.Note("clavier", x); return; } if (!encore()) return; Retenir(e);
      dit.Text = Nom + ". Choisis une touche, puis ce qu'elle fait. Le réglage est gardé dans le clavier : il marche aussi en jeu et sur un autre PC."; var dessin = new Canvas { Width = 16.2 * 42, Height = 5 * 42 }; var detail = new StackPanel { Margin = new Thickness(0, 6, 0, 0) }; s.Children.Add(new Viewbox { Child = dessin, MaxHeight = 230, Margin = new Thickness(0, 0, 0, 12), HorizontalAlignment = HorizontalAlignment.Stretch }); s.Children.Add(detail); var bas = new StackPanel(); s.Children.Add(bas);
      async Task Changer(Func<Magnetique, int> a) { s.IsEnabled = false; try { e = await Faire(m => { a(m); return m.Tout(); }, true); Retenir(e); } catch (Exception x) { Journal.Note("clavier", x); MessageBox.Show(f, x.Message, "Clavier"); } finally { s.IsEnabled = true; } if (encore()) Tout(); }
      void Tout() { Dessiner(); Detailler(); Bas(); }
      void Dessiner() {
        dessin.Children.Clear(); for (int y = 0; y < Rangs.Length; y++) { double x = 0; foreach (var t in Rangs[y]) {
          var g = new Grid(); var n = UI.Texte(t.Nom, t.Nom.Length > 3 ? 9.5 : 13, "Herite"); n.TextAlignment = TextAlignment.Center; n.HorizontalAlignment = HorizontalAlignment.Center; n.VerticalAlignment = VerticalAlignment.Center; g.Children.Add(n); if (e.Etages.ContainsKey(t.N) || e.Simples.ContainsKey(t.N)) { var p = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 3) }; for (int i = 0; i < (e.Etages.ContainsKey(t.N) ? 2 : 1); i++) { var o = new System.Windows.Shapes.Ellipse { Width = 4, Height = 4, Margin = new Thickness(1, 0, 1, 0) }; o.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, t.N == choisie ? "Blanc" : "Accent"); p.Children.Add(o); } g.Children.Add(p); }
          var b = UI.Bouton(g, () => { choisie = t.N; Tout(); }, t.N == choisie ? "Principal" : "Second"); b.Width = t.L * 42 - 4; b.Height = 38; b.Padding = new Thickness(0); b.IsEnabled = t.Code != 0; System.Windows.Automation.AutomationProperties.SetName(b, "Touche " + Dire2(t)); Canvas.SetLeft(b, x * 42); Canvas.SetTop(b, y * 42); dessin.Children.Add(b); x += t.L; } }
      }
      string Dire2(T t) => t.Code == 0 ? t.Nom : Dire(t.Code);
      void Detailler() {
        detail.Children.Clear(); var t = Rangs.SelectMany(x => x).First(x => x.N == choisie); e.Etages.TryGetValue(t.N, out var p); e.Simples.TryGetValue(t.N, out var simple); var ti = UI.Texte("Touche " + Dire2(t), 17, "Texte", true); ti.FontFamily = UI.Titres; ti.Margin = new Thickness(2, 0, 0, 10); detail.Children.Add(ti); if (e.Autres.Contains(t.N)) { var av = UI.Texte("Cette touche porte une fonction réglée ailleurs (macro, son…). Un choix ici la remplace.", 12.5, "Gris"); av.Margin = new Thickness(2, 0, 0, 10); detail.Children.Add(av); }
        int mode = p != null ? 2 : simple != 0 ? 1 : 0; detail.Children.Add(UI.Choix(new[] { ("Normale", "Normale", mode == 0, (Action)(() => { if (mode != 0) { var _ = Changer(m => { m.Simple(t.N, 0); return 0; }); } })), ("Autre action", "Autre action", mode == 1, () => Choisir(f, "Que fait la touche " + Dire2(t) + " ?", false, c => { var _ = Changer(m => { m.Simple(t.N, c); return 0; }); })), ("Selon la profondeur", "Selon la profondeur", mode == 2, () => { if (mode != 2) { var _ = Changer(m => { m.Regler(t.N, new Profondeur { Leger = simple != 0 ? simple : t.Code }); return 0; }); } }) }));
        var l = new List<UIElement>(); Button K(int c, string nom, bool rien, Action<int> a) { var k = UI.Bouton(Dire(c), () => Choisir(f, nom, rien, a), "Second"); k.MinWidth = 110; System.Windows.Automation.AutomationProperties.SetName(k, nom + " : " + Dire(c)); return k; }
        if (mode == 1) l.Add(UI.Ligne(null, "Elle fait", null, K(simple, "Autre action", false, c => { var _ = Changer(m => { m.Simple(t.N, c); return 0; }); })));
        if (mode == 2) {
          Profondeur N(Action<Profondeur> a) { var q = new Profondeur { Un = p.Un, Deux = p.Deux, Leger = p.Leger, Fond = p.Fond, Relache = p.Relache, Tenu = p.Tenu }; a(q); return q; } void Poser(Action<Profondeur> a) { var q = N(a); var _ = Changer(m => { m.Regler(t.N, q); return 0; }); }
          l.Add(UI.Ligne(null, "Appui léger", "Dès " + p.Un.ToString("0.0") + " mm", K(p.Leger, "Appui léger", true, c => Poser(q => q.Leger = c)))); l.Add(UI.Ligne(null, "Appui à fond", "Dès " + p.Deux.ToString("0.0") + " mm", K(p.Fond, "Appui à fond", true, c => Poser(q => q.Fond = c)))); l.Add(UI.Ligne(null, "En relâchant", null, K(p.Relache, "En relâchant", true, c => Poser(q => q.Relache = c))));
          l.Add(Glisse("Profondeur de l'appui léger", p.Un, .1, Magnetique.Course - .2, v => Poser(q => { q.Un = v; if (q.Deux <= v) q.Deux = v + .1; }))); l.Add(Glisse("Profondeur de l'appui à fond", p.Deux, .2, Magnetique.Course - .1, v => Poser(q => { q.Deux = v; if (q.Un >= v) q.Un = v - .1; })));
          l.Add(UI.Ligne(null, "Garder enfoncé", "L'action dure tant que ton doigt reste à cette profondeur. Coupé, elle part une seule fois.", UI.Inter(p.Tenu, v => Poser(q => q.Tenu = v), "Garder enfoncé")));
        } else if (e.Axes.TryGetValue(t.N, out var mm)) l.Add(Glisse("Elle se déclenche à", mm, .1, Magnetique.Course, v => { var _ = Changer(m => { m.Axe(new[] { t.N }, v); return 0; }); }));
        if (l.Count > 0) { var g = UI.Groupe(l); ((FrameworkElement)g).Margin = new Thickness(0, 12, 0, 0); detail.Children.Add(g); }
        if (mode == 2) { bool deux = p.Leger != 0 && p.Fond != 0, nous = suivante.ContainsKey(p.Leger); var n = UI.Texte(!deux ? "Un appui léger et un appui à fond peuvent faire deux choses différentes." : nous ? "Limpide attend un court instant pour savoir si tu vas au fond : une seule des deux actions part." : "Pour aller au fond, ton doigt passe par l'appui léger : sa première action part aussi, juste avant.", 12.5, "Gris"); n.Margin = new Thickness(4, 10, 0, 0); detail.Children.Add(n); }
      }
      void Bas() {
        bas.Children.Clear(); var l = new List<UIElement>(); var toutes = Rangs.SelectMany(x => x).Where(x => x.Code != 0).Select(x => x.N).ToList(); double moyen = toutes.Where(e.Axes.ContainsKey).Select(x => e.Axes[x]).DefaultIfEmpty(1.2).GroupBy(x => x).OrderByDescending(x => x.Count()).First().Key;
        l.Add(Glisse("Toutes les touches se déclenchent à", moyen, .1, Magnetique.Course, v => { var _ = Changer(m => { m.Axe(toutes, v); return 0; }); }));
        if (Garde) { var b = UI.Bouton("Remettre", () => { if (MessageBox.Show(f, "Remettre le clavier comme il était avant ton premier réglage dans Limpide ?", "Clavier", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes) { var _ = Changer(m => { m.Remettre(File.ReadAllBytes(Origine)); return 0; }); } }, "Second"); System.Windows.Automation.AutomationProperties.SetName(b, "Remettre le clavier comme avant"); l.Add(UI.Ligne(null, "Comme avant Limpide", "Ses réglages d'origine ont été copiés avant le premier changement.", b)); }
        var t = UI.Texte("Tout le clavier", 14, "Texte", true); t.Margin = new Thickness(2, 22, 0, 9); bas.Children.Add(t); bas.Children.Add(UI.Groupe(l));
      }
      Tout();
    }
    /// <summary>Le curseur n'écrit dans le clavier qu'une fois lâché : sa mémoire s'use un peu à chaque écriture.</summary>
    static UIElement Glisse(string nom, double v, double min, double max, Action<double> a) {
      var dit = UI.Texte(v.ToString("0.0") + " mm", 12.5, "Gris"); dit.Width = 52; dit.TextAlignment = TextAlignment.Right; double la = Math.Round(v, 1); var att = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) }; Slider c = null; c = UI.Curseur(min, max, v, x => { var n = Math.Round(x, 1); dit.Text = n.ToString("0.0") + " mm"; att.Stop(); att.Start(); }, nom); c.Width = 190; att.Tick += (s, e) => { if (Mouse.LeftButton == MouseButtonState.Pressed && c.IsMouseCaptureWithin) return; att.Stop(); var n = Math.Round(c.Value, 1); if (Math.Abs(n - la) > .01 && c.IsLoaded) { la = n; a(n); } };
      var d = new StackPanel { Orientation = Orientation.Horizontal }; d.Children.Add(c); d.Children.Add(dit); return UI.Ligne(null, nom, null, d);
    }
    /// <summary>On appuie sur la touche voulue, ou on choisit dans la liste.</summary>
    static void Choisir(Window f, string titre, bool rien, Action<int> fait) {
      var m = new ContextMenu { MaxHeight = 480 }; MenuItem T(string t) { var x = new MenuItem { Header = t }; m.Items.Add(x); return x; } void E(ItemsControl ou, string n, int c) => ou.Items.Add(UI.Entree(n, () => fait(c)));
      m.Items.Add(UI.Entree("Appuyer sur une touche…", () => Capter(f, titre, fait))); if (rien) E(m, "Rien", 0); var let = T("Lettres et chiffres"); foreach (var t in Rangs.SelectMany(x => x).Where(x => x.Code != 0 && x.L == 1 && x.Code < 57 || x.Code == 100).OrderBy(x => x.Code)) E(let, Dire(t.Code), t.Code); var spe = T("Maj, Ctrl, Entrée, flèches…"); foreach (var t in Rangs.SelectMany(x => x).Where(x => x.Code != 0 && !(x.L == 1 && x.Code < 57 || x.Code == 100))) E(spe, Dire(t.Code), t.Code); var fo = T("F1 à F12 et autres"); foreach (var (c, n) in Plus) E(fo, n, c);
      if (Programme.Seul == null) { var ra = T("Lancer un raccourci de Limpide"); foreach (var c in Chaines.L) ra.Items.Add(UI.Entree(c.Nom, () => { try { fait(Lier(c)); } catch (IOException x) { MessageBox.Show(f, x.Message, "Clavier"); } })); ra.Items.Add(UI.Entree("Créer un raccourci (appli, site, son…)", () => Fonctions.Ouvrir("Raccourcis"))); } m.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint; m.IsOpen = true;
    }
    static void Capter(Window f, string titre, Action<int> fait) {
      var w = new Window { Owner = f, Title = titre, Width = 380, Height = 170, WindowStartupLocation = WindowStartupLocation.CenterOwner, WindowStyle = WindowStyle.ToolWindow, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, FontFamily = UI.Police }; w.SetResourceReference(Control.BackgroundProperty, "Fond"); var s = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; var t = UI.Texte("Appuie sur la touche voulue", 17, "Texte", true); t.TextAlignment = TextAlignment.Center; s.Children.Add(t); var d = UI.Texte("Ferme cette fenêtre pour annuler.", 12.5, "Gris"); d.TextAlignment = TextAlignment.Center; d.Margin = new Thickness(0, 6, 0, 0); s.Children.Add(d); w.Content = s;
      int vu = 0; w.PreviewKeyDown += (o, e) => { e.Handled = true; vu = Code(e.Key == Key.System ? e.SystemKey : e.Key); if (vu == 0) d.Text = "Cette touche n'est pas reconnue. Choisis-la dans la liste."; }; w.PreviewKeyUp += (o, e) => { e.Handled = true; if (vu == 0) return; int c = vu; vu = 0; w.Close(); fait(c); }; w.ShowDialog();       // on attend qu'elle remonte : Windows annonce AltGr comme « Ctrl, puis Alt »
    }
  }
}
