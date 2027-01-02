using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Limpide {
  static class Programme {
    /// <summary>Navigateur.exe, Meteo.exe et Fichiers.exe : une seule de nos applis, sans le bureau et sans rien installer. Null dans Limpide.exe.</summary>
    public static readonly string[] Noms = { "Navigateur", "Meteo", "Fichiers", "Parametres", "Entretien", "Recopie", "Envoi", "Captures", "Agenda", "Apercu", "Sauvegarde", "Piles", "Concentration", "Raccourcis", "Magasin", "Taches" };
    public static readonly string Seul = Noms.FirstOrDefault(x => x == typeof(Programme).Assembly.GetName().Name);
    const string NOM = "Limpide.Instance", MONTRER = "Limpide.Montrer", QUITTER = "Limpide.Quitter";
    static Mutex unique; static Application app; static HwndSource messages; static uint barreRecree;
    static Barre barre; static Centre centre; static Volet volet; static Fleche fleche; static Recherche recherche; static Lanceur lanceur; static Principal principal;
    public static DockBas Dock; static readonly List<(Barre barre, DockBas dock)> annexes = new List<(Barre, DockBas)>(); public static bool RaccourciPose, SuivantePose; public static string ToucheDevant; public static ImageSource Logo;

    // Entre la fin de l'ancien et le début du nouveau, le gardien patiente au lieu de faire réapparaître la barre des tâches.
    const string RELAIS = "Limpide.Relais"; static Mutex relais; static bool enSilence;
    public static bool EnRelais { get { if (!Mutex.TryOpenExisting(RELAIS, out var m)) return false; m.Dispose(); return true; } }
    /// <summary>Limpide laisse sa place à un Limpide neuf, qui n'a rien accumulé. Seulement quand personne ne regarde et que rien n'est en cours.</summary>
    public static bool PeutSeRelayer => Seul == null && barre != null && principal == null && recherche == null && lanceur == null && !DesFenetres && !Principal.Occupe && !Copies.EnCours && !AirPlay.Actif && !Telephone.Occupe && !Eveil.Actif && !Fenetres.DesEpinglees && !Fenetres.PleinEcran && !BarreWindows.EnApercu && Calme.E.Actif == null;
    public static void Relayer() { enSilence = true; Quitter(() => Process.Start(new ProcessStartInfo(Installation.Ici, "--apres " + Process.GetCurrentProcess().Id + " --discret" + (Installation.Portable ? " --portable" : "")) { UseShellExecute = false })); }

    public static bool DejaOuvert() { if (!Mutex.TryOpenExisting(NOM, out var m)) return false; m.Dispose(); return true; }
    static bool Signaler(string nom) { if (!EventWaitHandle.TryOpenExisting(nom, out var e)) return false; using (e) e.Set(); return true; }
    public static void FermerLAutre() { bool dit = false; for (int i = 0; i < 100 && DejaOuvert(); i++) { dit = dit || Signaler(QUITTER); Thread.Sleep(150); } }       // tout juste ouvert, il n'écoute pas encore. Dit une seule fois : sinon c'est le suivant qui l'entendrait, et se fermerait
    /// <summary>Le même programme, encore là après qu'on lui a demandé de partir : on l'arrête. Son gardien remet la barre des tâches.</summary>
    public static void Achever() {
      FermerLAutre(); if (!DejaOuvert()) return; using (var moi = Process.GetCurrentProcess()) foreach (var p in Process.GetProcessesByName(moi.ProcessName).OrderByDescending(p => { try { return p.PrivateMemorySize64; } catch { return 0; } })) using (p) try { if (p.Id != moi.Id && p.SessionId == moi.SessionId) { Journal.Note("désinstallation", new TimeoutException("arrêt forcé")); p.Kill(); p.WaitForExit(3000); break; } } catch { }
    }

    public static int Lancer(string[] a) {
      Pieces.Brancher(); try { System.IO.Directory.CreateDirectory(Config.Dossier); System.Runtime.ProfileOptimization.SetProfileRoot(Config.Dossier); System.Runtime.ProfileOptimization.StartProfile((Seul ?? "Limpide") + ".demarrage"); } catch { }       // Windows retient ce qui sert au démarrage, et le prépare sur plusieurs cœurs la fois d'après
      try {
        if (a.Length > 1 && a[0] == "--apres") { relais = new Mutex(true, RELAIS); try { Process.GetProcessById(int.Parse(a[1])).WaitForExit(10000); } catch (ArgumentException) { } a = a.Skip(2).ToArray(); }       // relancé par lui-même : l'ancien finit de se fermer
        if (a.Length == 2 && a[0] == "--admin" && a[1].StartsWith("majwindows:")) return Pilotes.Poser(a[1].Substring(11), true);
        if (a.Length == 2 && a[0] == "--admin" && a[1].StartsWith("pilotes:")) return Pilotes.Poser(a[1].Substring(8));
        if (a.Length == 2 && a[0] == "--admin") return Avance.Executer(a[1]) ? 0 : 1;
        if (a.Length == 4 && a[0] == "--demarrage") { Demarrage.Ecrire(true, a[1], Encoding.UTF8.GetString(Convert.FromBase64String(a[3])), a[2] == "1"); return 0; }
        if (Seul != null) return LancerSeul(a);
        if (a.Length > 0 && a[0] == "--desinstaller") { Installation.Desinstaller(a.Contains("--oui")); return 0; }
        Installation.Portable = a.Contains("--portable");
        bool discret = a.Contains("--discret");
        if (!Installation.Portable && !Installation.Installe && System.IO.File.Exists(Installation.Cible)) {   // déjà installé : on l'ouvre, après mise à jour si celui-ci est différent
          if (!Installation.Pareil() && !Installation.PlusVieux()) { FermerLAutre(); Installation.Copier(); }
          Process.Start(new ProcessStartInfo(Installation.Cible, string.Join(" ", a.Select(x => "\"" + x.Replace("\"", "") + "\""))) { UseShellExecute = false }); return 0;
        }
        unique = new Mutex(true, NOM, out var premier); relais?.Dispose(); relais = null;
        if (!premier) { int w = Array.IndexOf(a, "--web"); if (w >= 0) Demander("App", "Navigateur", w + 1 < a.Length ? a[w + 1] : null); else if (a.Contains("--parametres")) Demander("App", "Parametres", null); else if (Array.IndexOf(a, "--fichiers") is int fi && fi >= 0) Demander("App", "Fichiers", fi + 1 < a.Length ? a[fi + 1] : null); else if (Array.IndexOf(a, "--appli") is int ap && ap >= 0 && ap + 1 < a.Length && Noms.Contains(a[ap + 1])) Demander("App", a[ap + 1], ap + 2 < a.Length ? a[ap + 2] : null); else if (!discret) Signaler(MONTRER); return 0; }
        Ouvrir(discret, a);
        return 0;
      } catch (Exception e) { Journal.Note("principal", e); if (Seul == null && Config.I.EtatBarre >= 0) BarreWindows.Rendre(); MessageBox.Show((Seul ?? "Limpide") + " s'est arrêté : " + e.Message, Seul ?? "Limpide"); return 1; }
    }

    // ---- Nos applis, chacune dans son .exe ----
    static string Mot(string appli) => System.IO.Path.Combine(Config.Dossier, "ouvrir-" + appli + ".txt");
    /// <summary>Demande à celui qui tourne déjà d'ouvrir l'appli : deux programmes ne doivent pas écrire dans les mêmes fichiers.</summary>
    static bool Demander(string qui, string appli, string quoi) { if (!EventWaitHandle.TryOpenExisting("Limpide." + qui + "." + appli, out var e)) return false; using (e) { try { System.IO.Directory.CreateDirectory(Config.Dossier); System.IO.File.WriteAllText(Mot(appli), quoi ?? ""); } catch { } Natif.AllowSetForegroundWindow(-1); e.Set(); } return true; }
    public static bool DemanderSeul(string appli, string quoi) => Demander("Seul", appli, quoi);
    static readonly List<object> ecoutes = new List<object>();
    static void Attendre(string qui, string appli) { var e = new EventWaitHandle(false, EventResetMode.AutoReset, "Limpide." + qui + "." + appli); ecoutes.Add(e); ecoutes.Add(ThreadPool.RegisterWaitForSingleObject(e, (s, t) => app.Dispatcher.BeginInvoke(new Action(() => { var q = ""; try { q = System.IO.File.ReadAllText(Mot(appli)); System.IO.File.Delete(Mot(appli)); } catch { } OuvrirAppli(appli, q); })), null, -1, false)); }
    static void OuvrirAppli(string appli, string quoi) { if (Fonctions.ParId(appli)?.Creer != null) Fonctions.Ouvrir(appli, quoi); else if (appli == "Meteo") OuvrirMeteo(); else if (appli == "Parametres") OuvrirParametres(quoi); else if (appli == "Entretien") OuvrirPrincipal(Seul == null ? "Problèmes" : null); else if (appli == "Recopie") OuvrirPrincipal("Recopie"); else if (appli == "Taches") Taches.Ouvrir(); else if (appli == "Fichiers") OuvrirFichiers(Lointain.Est(quoi) || System.IO.Directory.Exists(quoi) ? quoi : null, true); else OuvrirNavigateur(ParDefaut.Lien(quoi), Navigateurs.Count == 0 || string.IsNullOrWhiteSpace(quoi)); }
    static int LancerSeul(string[] a) {
      Installation.Portable = true; var quoi = a.FirstOrDefault(x => !x.StartsWith("--")); if (Demander("Seul", Seul, quoi) || Demander("App", Seul, quoi)) return 0;
      unique = new Mutex(true, "Limpide.Seul." + Seul + ".Instance"); Habiller(); Attendre("Seul", Seul); if (Seul == "Fichiers" || Seul == "Parametres" || Seul == "Entretien" || Seul == "Raccourcis" || Seul == "Magasin") Applis.Demarrer(false); if (Seul == "Entretien" || Seul == "Recopie") Fenetres.Suivre(); if (Seul == "Recopie" && Config.I.Telephone) Telephone.Demarrer(); if (Seul == "Navigateur") ParDefaut.Suivre(); Maj.Veiller(); app.Startup += (s, e) => OuvrirAppli(Seul, quoi); app.Run(); GC.KeepAlive(unique); return 0;
    }
    static void Habiller() {
      app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
      app.DispatcherUnhandledException += (s, e) => { Journal.Note("interface", e.Exception); e.Handled = true; };
      app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/src/theme.xaml") });
      Memoire.Regler(); Theme.Appliquer(Config.I.Theme);
      var lo = new BitmapImage(); lo.BeginInit(); lo.UriSource = new Uri("pack://application:,,,/limpide.png"); lo.DecodePixelWidth = 64; lo.CacheOption = BitmapCacheOption.OnLoad; lo.EndInit(); lo.Freeze(); Logo = lo;
    }

    static void Ouvrir(bool discret, string[] a) {
      Habiller(); app.SessionEnding += (s, e) => FermerBureau(); foreach (var x in Noms) Attendre("App", x);
      Ecoute(MONTRER, () => OuvrirPrincipal()); Ecoute(QUITTER, () => Quitter(null));
      messages = new HwndSource(new HwndSourceParameters("Limpide messages") { WindowStyle = unchecked((int)0x80000000), ExtendedWindowStyle = 0x80, Width = 0, Height = 0 }); messages.AddHook(Message); Keyz.Demarrer(messages.Handle);
      barreRecree = Natif.RegisterWindowMessage("TaskbarCreated");
      if (Config.I.EtatBarre >= 0 && !Config.I.BureauActif) BarreWindows.Rendre();     // un arrêt brutal est passé par là
      Applis.Demarrer();
      app.Startup += (s, e) => {       // une fois la boucle d'interface prête, sinon les tâches ne savent pas où revenir
        if (Config.I.BureauActif) OuvrirBureau();
        if (a.Contains("--accueil") || Depart.Voulu && !a.Any(x => x == "--web" || x == "--meteo" || x == "--fichiers" || x == "--parametres" || x == "--appli")) Depart.Montrer(); else if ((!Config.I.BureauActif || !discret) && !a.Any(x => x == "--web" || x == "--meteo" || x == "--fichiers" || x == "--parametres" || x == "--appli")) OuvrirPrincipal(); if (Installation.Installe) ParDefaut.Suivre(); if (Config.I.Telephone) Telephone.Demarrer(); Maj.Veiller(); if (a.Contains("--parametres")) OuvrirParametres();
        int ap = Array.IndexOf(a, "--appli"); if (ap >= 0 && ap + 1 < a.Length && Noms.Contains(a[ap + 1])) OuvrirAppli(a[ap + 1], ap + 2 < a.Length ? a[ap + 2] : null);
        if (Array.IndexOf(a, "--meteo") >= 0) OuvrirMeteo();
        int w = Array.IndexOf(a, "--web"); if (w >= 0) OuvrirNavigateur(w + 1 < a.Length ? ParDefaut.Lien(a[w + 1]) : null);
        int q = Array.IndexOf(a, "--fichiers"); if (q >= 0) OuvrirFichiers(q + 1 < a.Length ? a[q + 1] : null, true);
        int p = Array.IndexOf(a, "--page"); if (p >= 0) OuvrirPrincipal(a[p + 1]);
      };
      app.Run();
      GC.KeepAlive(unique);
    }
    static void Ecoute(string nom, Action a) {
      var e = new EventWaitHandle(false, EventResetMode.AutoReset, nom);
      new Thread(() => { while (true) { e.WaitOne(); app.Dispatcher.BeginInvoke(a); } }) { IsBackground = true }.Start();
    }
    /// <summary>L'Explorateur vient de redémarrer : on reprend nos bandes. Il est parfois trop occupé pour nous entendre, alors on vérifie. Les petites icônes ne reviennent qu'après.</summary>
    static void Revenir(int fois) {
      BarreWindows.Cacher(); barre.Refaire(); Dock.Refaire(); foreach (var x in annexes) { x.barre.Refaire(); x.dock.Refaire(); }
      var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }; t.Tick += (s, e) => { t.Stop(); if (barre == null) return; bool tenue = Place.HautPris; if (!tenue) Aspiration.Noter("Explorateur revenu : place non prise, essai " + fois); if (!tenue && fois < 6) Revenir(fois + 1); else if (Config.I.PetitesIcones) Plateau.Commencer(); }; t.Start();
    }
    static IntPtr Message(IntPtr h, int m, IntPtr w, IntPtr l, ref bool traite) {
      if (m == 0x312) { if (Keyz.Recu((int)w)) { } else if ((int)w == 2) Fenetres.Epingler(Natif.GetForegroundWindow()); else if ((int)w == 3) Fenetres.Suivante(); else if ((int)w == 4) { Aspiration.Noter("touche de capture : reçue"); Captures.Viser(); } else OuvrirRecherche(); }
      else if (m == barreRecree && barre != null) { var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) }; t.Tick += (s, e) => { t.Stop(); if (barre != null) Revenir(1); }; t.Start(); }
      else if (m == coque && barre != null && (int)((long)w & 0xFFFF) == 0x8006) Fenetres.Appeler(l);
      return IntPtr.Zero;
    }

    // ---- Bureau ----
    public static void Activer() {
      Config.I.BureauActif = true; Config.I.Ecrire();
      if (!Installation.Portable && !Installation.Installe) try {
        Installation.Copier(); Demarrage.Limpide = Depart.AuDemarrage;
        Quitter(() => Process.Start(Installation.Cible)); return;      // la suite se passe dans la copie installée
      } catch (Exception e) { Journal.Note("installation", e); }
      if (!Installation.Portable) Demarrage.Limpide = Depart.AuDemarrage;
      OuvrirBureau(); principal?.Rafraichir(); Parametres.Une?.Rafraichir();
    }
    public static void Desactiver() { Config.I.BureauActif = false; Config.I.Ecrire(); FermerBureau(); OuvrirPrincipal(); Parametres.Une?.Rafraichir(); }

    static void OuvrirBureau() {
      if (barre != null) return;
      BarreWindows.LancerGardien();          // avant de cacher quoi que ce soit
      BarreWindows.Cacher();
      Fenetres.Suivre(); Fenetres.Passage += BarreWindows.Maintenir;
      var ep = Moniteurs.Principal; barre = new Barre(ep, 1); Dock = new DockBas(ep, 1); Ecranner(); Applis.Change += LesDocks; if (RegisterShellHookWindow(messages.Handle) is false) Aspiration.Noter("appels : refusés");
      centre = new Centre(); volet = new Volet(); fleche = new Fleche();
      PoserRaccourci(); Gestes.Regler(); Veilleurs(); Memoire.Alleger();
      foreach (var r in new[] { ("Win+Ctrl+T", 0xAu), ("Win+Alt+T", 0x9u), ("Win+Ctrl+Alt+T", 0xBu) }) if (Natif.RegisterHotKey(messages.Handle, 2, r.Item2 | 0x4000, 0x54)) { ToucheDevant = r.Item1; break; }       // toujours devant ; les Windows récents gardent parfois le premier pour eux
      Aspiration.Noter("toujours devant : " + (ToucheDevant ?? "aucun"));
      SuivantePose = Natif.RegisterHotKey(messages.Handle, 3, 0x1 | 0x4000, Natif.MapVirtualKey(0x29, 3));             // Alt + la touche sous Échap (²) : fenêtre suivante de l'appli
    }
    static void FermerBureau() {
      if (barre == null) return;
      for (int i = 1; i < 5; i++) Natif.UnregisterHotKey(messages.Handle, i); RaccourciPose = false; ToucheDevant = null; ToucheCapture = null; Apercu.Fermer(); Accents.Fermer(); Eveil.Mettre(false);
      Fenetres.Passage -= BarreWindows.Maintenir; Applis.Change -= LesDocks; DeregisterShellHookWindow(messages.Handle); changes?.Stop(); foreach (var x in annexes) { x.barre.Fermer(); x.dock.Fermer(); } annexes.Clear();
      barre.Fermer(); Dock.Fermer(); centre.Fermer(); volet.Fermer(); fleche.Fermer(); reseau?.Fermer(); reseau = null; recherche?.Fermer(); lanceur?.Fermer(); Fenetres.Arreter();
      barre = null; Dock = null; centre = null; volet = null; fleche = null; recherche = null; lanceur = null; Gestes.Regler(); Veilleurs();
      if (!enSilence) BarreWindows.Rendre();
    }
    public static void BarresClaires() { barre?.Eclaircir(); foreach (var x in annexes) x.barre.Eclaircir(); }
    public static void RangerBarre() { barre?.Ranger(); foreach (var x in annexes) x.barre.Ranger(); }
    static readonly int coque = (int)Natif.RegisterWindowMessage("SHELLHOOK");
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool RegisterShellHookWindow(IntPtr h);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool DeregisterShellHookWindow(IntPtr h);

    // ---- Un écran, ou plusieurs ----
    static void LesDocks() => ChaqueDock(d => d.Relire());
    public static void ChaqueDock(Action<DockBas> a) { if (Dock == null) return; a(Dock); foreach (var x in annexes.ToList()) a(x.dock); }
    /// <summary>Le Dock de l'écran où est cette fenêtre, sinon celui du principal.</summary>
    public static DockBas DockDe(IntPtr h) { var m = Fenetres.EcranDe(h); foreach (var x in annexes) if (x.dock.E.M == m) return x.dock; return Dock; }
    static DispatcherTimer changes;
    /// <summary>Chaque fenêtre nous le dit, et Windows en plusieurs fois : on attend que ce soit calmé.</summary>
    public static void EcransChanges() { app.Dispatcher.BeginInvoke(new Action(() => { if (barre == null) return; if (changes == null) { changes = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) }; changes.Tick += (s, e) => { changes.Stop(); Ecranner(); }; } changes.Stop(); changes.Start(); })); }
    /// <summary>Met une barre et un Dock sur chaque écran branché, et retire ceux des écrans partis.</summary>
    public static void Ecranner() {
      if (barre == null) return; var l = Moniteurs.Tous(); var autres = Config.I.EcransTous ? l.Where(m => !m.Principal).ToList() : new List<Moniteur>();
      foreach (var x in annexes.Where(x => !autres.Any(m => m.Nom == x.dock.E.Nom)).ToList()) { annexes.Remove(x); x.barre.Fermer(); x.dock.Fermer(); }
      barre.E = Dock.E = l[0]; barre.Placer(); Dock.Placer();
      foreach (var m in autres) { var x = annexes.FirstOrDefault(y => y.dock.E.Nom == m.Nom); if (x.dock == null) annexes.Add((new Barre(m, l.IndexOf(m) + 1), new DockBas(m, l.IndexOf(m) + 1))); else { x.barre.E = x.dock.E = m; x.barre.Placer(); x.dock.Placer(); } }
      BarreWindows.Maintenir(); LesDocks(); Aspiration.Noter("écrans : " + string.Join(" ; ", l.Select(m => $"{m.Nom} {m.R.Left},{m.R.Top} {m.R.L}x{m.R.H} à {m.K * 100:0} %")));
    }
    public static string ToucheCapture;
    /// <summary>Ce qui attend en silence : la touche de capture, les rappels. Rien ne tourne pour une fonction coupée.</summary>
    public static void Veilleurs() {
      bool b = barre != null; Memo.Veiller((b || Seul == "Agenda" || Fonctions.Ouvertes.Any(x => x.Id == "Agenda")) && Fonctions.Active("Agenda"));
      bool V(string id) => (b || Seul == id || Fonctions.Ouvertes.Any(x => x.Id == id)) && Fonctions.Active(id); Repos.Veiller(b); Memoire.Veiller(b); Notifs.Veiller(b && Config.I.CentreNotifs); if (b && Config.I.PetitesIcones) Plateau.Commencer(); else Plateau.Finir(); Rangement.Veiller(V("Piles")); Calme.Veiller(V("Concentration")); Copies.Veiller(V("Sauvegarde")); Taches.Regler(); if (messages == null) return; Natif.UnregisterHotKey(messages.Handle, 4); ToucheCapture = null; if (!b) return; barre.Horloge();
      if (Fonctions.Active("Captures")) foreach (var r in new[] { ("Impr. écran", 0u), ("Ctrl + Impr. écran", 2u) }) if (Natif.RegisterHotKey(messages.Handle, 4, r.Item2 | 0x4000, 0x2C)) { ToucheCapture = r.Item1; break; }
      Aspiration.Noter("touche de capture : " + (ToucheCapture ?? "aucune"));
    }
    public static void PoserRaccourci() {
      if (barre == null) return;
      Natif.UnregisterHotKey(messages.Handle, 1);
      RaccourciPose = Natif.RegisterHotKey(messages.Handle, 1, (Config.I.Raccourci == "ctrl" ? 2u : 1u) | 0x4000, 0x20);
    }

    // Créés à la demande et jetés après usage : cachés, ils garderaient une image de tout l'écran.
    public static void FermerRecherche() => recherche?.Fermer();
    public static void OuvrirRecherche() { if (recherche != null) { recherche.Fermer(); return; } if (barre == null) return; recherche = new Recherche(() => { recherche = null; Memoire.Alleger(); }); recherche.Montrer(); }
    /// <summary>Sous l'heure : notre centre de notifications, ou celui de Windows si le nôtre est coupé.</summary>
    public static void OuvrirVolet() { if (Config.I.CentreNotifs) volet?.Basculer(); else Natif.Touches(0x5B, (byte)(Reglage.Windows11 ? 0x4E : 0x41)); }
    public static void OuvrirFleche(FrameworkElement sous) { if (fleche == null) return; if (Config.I.PetitesIcones && sous != null) fleche.Basculer(sous); else ApercuWindows(); }
    static PanneauReseau reseau;
    public static void OuvrirReseau(FrameworkElement sous) => (reseau ?? (reseau = new PanneauReseau())).Basculer(sous);
    public static void OuvrirCentre() => centre?.Basculer();
    public static void OuvrirLanceur() { if (lanceur != null) { lanceur.Fermer(); return; } if (barre == null) return; lanceur = new Lanceur(() => { lanceur = null; Memoire.Alleger(); }); lanceur.Montrer(); }
    public static void OuvrirPrincipal() => OuvrirPrincipal(-1);
    public static void OuvrirPrincipal(string page) => OuvrirPrincipal(Principal.Rang(page));
    static void OuvrirPrincipal(int page) {
      if (Seul == null) { OuvrirParametres(page < 0 ? null : Principal.Nom(page)); return; }
      if (principal == null) { principal = new Principal(); principal.StateChanged += (s, e) => { if (principal?.WindowState == WindowState.Minimized) Memoire.Alleger(); }; principal.Closed += (s, e) => { if (principal == null) return; principal = null; if (barre == null && !DesFenetres) Quitter(null); else Memoire.Alleger(); }; principal.Show(); }
      if (principal.WindowState == WindowState.Minimized) principal.WindowState = WindowState.Normal;
      if (page >= 0) principal.Aller(page);
      principal.Activate();
    }
    /// <summary>neuve : une fenêtre de plus ; sinon on reprend celle qui est ouverte.</summary>
    public static void OuvrirFichiers(string dossier = null, bool neuve = false) {
      if (!neuve && Fichiers.Ouvertes.Count > 0) { Fenetres.Activer(UI.Poignee(Fichiers.Ouvertes.Last())); return; }
      var f = new Fichiers(dossier ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)); Places.Suivre(f, ":fichiers"); f.Show(); f.Activate(); Natif.SetForegroundWindow(UI.Poignee(f));
    }
    public static void OuvrirParametres(string page = null) { if (Parametres.Une == null) new Parametres().Show(); if (!string.IsNullOrWhiteSpace(page)) Parametres.Une.Aller(page); if (Parametres.Une.WindowState == WindowState.Minimized) Parametres.Une.WindowState = WindowState.Normal; Fenetres.Activer(UI.Poignee(Parametres.Une)); }
    public static void OuvrirMeteo() { if (Seul == null && FenetreMeteo.Une == null && Demander("Seul", "Meteo", null)) return; if (FenetreMeteo.Une == null) { var f = new FenetreMeteo(); Places.Suivre(f, Disposition.DockId("Meteo")); f.Show(); } Fenetres.Activer(UI.Poignee(FenetreMeteo.Une)); }
    public static void OuvrirNavigateur(string url = null, bool neuve = false, bool prive = false, Profil qui = null) {
      if (!neuve && url == null && Programme.Navigateurs.Count > 0) { Fenetres.Activer(UI.Poignee(Programme.Navigateurs.Last())); return; }
      if (Seul == null && Navigateurs.Count + Minis.Count == 0 && Demander("Seul", "Navigateur", url)) return;
      var f = new Navigateur(url, prive, qui); Places.Suivre(f, ":navigateur"); f.Show(); f.Activate(); Natif.SetForegroundWindow(UI.Poignee(f));
    }
    public static readonly List<Window> Navigateurs = new List<Window>(), Minis = new List<Window>();       // ici, pour que le Dock les compte sans charger le navigateur
    static bool DesFenetres => Fonctions.Ouvertes.Count > 0 || Annonce.Visible || Captures.Occupe || Chaines.EnCours || Fichiers.Ouvertes.Count > 0 || FenetreMeteo.Une != null || Parametres.Une != null || Depart.Une != null || Programme.Navigateurs.Count + Minis.Count > 0;
    public static void FichiersFermes() { if (barre == null && principal == null && !DesFenetres) Quitter(null); }
    public static void Sombre(bool v) => Reglage.Sombre = v;

    /// <summary>Remontre un instant la vraie barre des tâches, pour ses icônes (antivirus, VPN, Discord…).</summary>
    public static void ApercuWindows() {
      if (BarreWindows.EnApercu) return;
      BarreWindows.Montrer(); Dock.Relire();
      var debut = DateTime.Now; var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
      t.Tick += (s, e) => {
        if (barre == null) { t.Stop(); return; }
        Natif.GetCursorPos(out var p); var ec = Natif.EcranPrincipal(out var k); var c = Natif.Classe(Natif.GetForegroundWindow());
        if ((DateTime.Now - debut).TotalSeconds < 6 || p.Y > ec.Bottom - 70 * k || c == "NotifyIconOverflowWindow" || c == "TopLevelWindowForOverflowXamlIsland" || c == "#32768") return;
        t.Stop(); BarreWindows.EnApercu = false; BarreWindows.Cacher(); LesDocks();
      };
      t.Start();
    }

    public static void Quitter(Action apres) {
      if (Seul == null || Seul == "Recopie") { AirPlay.Quitter(); Telephone.Arreter(); } if (Seul == null) FermerBureau();
      if (principal != null) { var p = principal; principal = null; p.Hide(); }
      try { unique.ReleaseMutex(); } catch { }
      unique.Dispose();
      try { apres?.Invoke(); } catch (Exception e) { Journal.Note("suite", e); }
      app.Shutdown();
    }
  }
}
