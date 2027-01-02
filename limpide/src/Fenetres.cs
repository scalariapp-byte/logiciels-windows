using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Threading;

namespace Limpide {
  class Fenetre { public IntPtr H; public string Titre, Exe, Id; public Appli Appli; public string Cle => Appli?.Id ?? (Id != "" && Exe.EndsWith("ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase) ? Id : Exe); }

  /// <summary>Suit les fenêtres ouvertes. Windows prévient des changements : pas de scrutation permanente.</summary>
  static class Fenetres {
    public static List<Fenetre> Ouvertes = new List<Fenetre>();
    public static IntPtr Active; public static string NomActif = "Bureau";
    public static bool PleinEcran;
    static HashSet<IntPtr> pleins = new HashSet<IntPtr>();
    /// <summary>Un jeu ou une vidéo couvre-t-il cet écran ?</summary>
    public static bool PleinSur(IntPtr ecran) => pleins.Contains(ecran);
    /// <summary>L'écran où le menu Démarrer est ouvert.</summary>
    public static IntPtr Demarrer;
    /// <summary>Les fenêtres qui appellent, et depuis quand.</summary>
    public static readonly Dictionary<IntPtr, DateTime> Appels = new Dictionary<IntPtr, DateTime>();
    public static event Action Change;
    static readonly uint Nous = (uint)Process.GetCurrentProcess().Id;
    static readonly List<IntPtr> Crochets = new List<IntPtr>();
    static Natif.EvenementWin garde;          // référence gardée : sinon le ramasse-miettes la supprime et Windows appelle dans le vide
    static DispatcherTimer bientot, secours;

    public static void Suivre() {
      if (garde != null) return;
      bientot = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) }; bientot.Tick += (s, e) => { bientot.Stop(); Revoir(); };
      secours = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) }; secours.Tick += (s, e) => Revoir(); secours.Start();
      garde = (k, evt, h, objet, enfant, t, m) => { if (evt == 0x8002 && objet == 0 && BarreWindows.Cachee && BarreWindows.EstBarre(h)) { BarreWindows.Maintenir(); return; } if (evt == 0x3 && Natif.Classe(h) == "Windows.UI.Core.CoreWindow") { Revoir(); return; } if (evt == 0x16 && objet == 0) Aspiration.Entrer(h); if (objet == 0 && enfant == 0) { if (evt == 0xA) Places.Prise(h); else if ((evt == 0x8002 || evt == 0x8018) && Places.Utile(h) && EstFenetre(h) && Natif.Classe(h) != "ApplicationFrameWindow") Places.Arrivee(Decrire(h)); } if (objet == 0 && enfant == 0 && !bientot.IsEnabled && Compte(evt, h)) bientot.Start(); };
      foreach (var p in new[] { (0x3u, 0x3u), (0xAu, 0xBu), (0x16u, 0x17u), (0x8001u, 0x8003u), (0x8017u, 0x8018u) }) Crochets.Add(Natif.SetWinEventHook(p.Item1, p.Item2, IntPtr.Zero, garde, 0, 0, 2));
      Applis.Change += Relire; Places.Commencer();
      Relire();
    }
    public static void Arreter() { foreach (var h in Crochets) Natif.UnhookWinEvent(h); Crochets.Clear(); bientot?.Stop(); secours?.Stop(); Applis.Change -= Relire; garde = null; Deguise.Rendre(); Places.Finir(); Aspiration.Rendre(); foreach (var h in Epinglees) Natif.SetWindowPos(h, (IntPtr)(-2), 0, 0, 0, 0, 0x4000 | 0x1 | 0x2 | 0x10); Epinglees.Clear(); }

    static bool EstFenetre(IntPtr h) {
      if (!Natif.IsWindowVisible(h)) return false;
      int ex = Natif.GetWindowLong(h, -20);
      if ((ex & 0x80) != 0 || ((ex & 0x08000000) != 0 && (ex & 0x40000) == 0)) return false;
      if (Natif.GetWindow(h, 4) != IntPtr.Zero && (ex & 0x40000) == 0) return false;
      try { if (Natif.DwmGetWindowAttribute(h, 14, out int cache, 4) == 0 && cache != 0) return false; } catch { }
      return true;
    }
    /// <summary>Les fenêtres visibles, de la plus proche à la plus cachée.</summary>
    public static List<IntPtr> Empilees() { var l = new List<IntPtr>(); Natif.EnumWindows((h, p) => { if (EstFenetre(h) && !Natif.IsIconic(h)) l.Add(h); return true; }, IntPtr.Zero); return l; }
    static Appli Notre(IntPtr h) {
      var id = Programme.Navigateurs.Any(x => UI.Poignee(x) == h) ? "Navigateur" : Fichiers.Ouvertes.Any(x => UI.Poignee(x) == h) ? "Fichiers" : Fonctions.Ouvertes.FirstOrDefault(x => UI.Poignee(x) == h)?.Id ?? (FenetreMeteo.Une is Window m && UI.Poignee(m) == h ? "Meteo" : Parametres.Une is Window p && UI.Poignee(p) == h ? "Parametres" : null);
      return id == null ? new Appli { Id = ":limpide", Nom = "Limpide", Cle = "limpide" } : new Appli { Id = Disposition.DockId(id), Nom = Disposition.ParId(id).Nom, Cle = id.ToLowerInvariant() };
    }
    /// <summary>Bulles, menus et ombres s'affichent sans arrêt : seul ce qui peut changer la liste des fenêtres mérite qu'on la relise.</summary>
    static bool Compte(uint evt, IntPtr h) => evt < 0x8001 || Ouvertes.Any(f => f.H == h) || (evt == 0x8002 || evt == 0x8018) && GetAncestor(h, 2) == h && EstFenetre(h);

    // Le programme d'une fenêtre ne change pas ; le demander à Windows à chaque fois coûte bien plus que tout le reste
    class Su { public uint Pid; public string Exe, Id; public int Vu, Lu; }
    static readonly Dictionary<IntPtr, Su> sus = new Dictionary<IntPtr, Su>();
    static Su Savoir(IntPtr h, uint pid) {
      int t = Environment.TickCount; if (!sus.TryGetValue(h, out var s) || s.Pid != pid) sus[h] = s = new Su { Pid = pid, Exe = Natif.CheminProcessus(pid), Id = Natif.IdAppli(h), Vu = t, Lu = t };
      else if (t - s.Vu < 6000 || t - s.Lu > 30000) { s.Id = Natif.IdAppli(h); s.Lu = t; if (s.Exe == "") s.Exe = Natif.CheminProcessus(pid); }       // certaines applis ne disent leur nom qu'un peu après s'être ouvertes
      return s;
    }
    static Fenetre Decrire(IntPtr h) {
      Natif.GetWindowThreadProcessId(h, out var pid);
      var su = Savoir(h, pid); var f = new Fenetre { H = h, Titre = Natif.Titre(h), Exe = su.Exe, Id = su.Id };
      f.Appli = pid == Nous ? Notre(h) : Deguise.EstAirPlay(f.Exe) ? new Appli { Id = Disposition.DockId("Recopie"), Nom = "Recopie", Cle = "recopie" } : Applis.Trouver(f.Id, f.Exe);
      return f;
    }

    static readonly Dictionary<IntPtr, IntPtr> places = new Dictionary<IntPtr, IntPtr>();
    /// <summary>L'écran d'une fenêtre ; réduite, celui où elle était.</summary>
    public static IntPtr EcranDe(IntPtr h) => Natif.IsIconic(h) && places.TryGetValue(h, out var m) && Moniteurs.Existe(m) ? m : Natif.MonitorFromWindow(h, 2);

    static string dernier; static bool force = true;
    /// <summary>Tout redessiner, même si les fenêtres n'ont pas bougé : un réglage a changé.</summary>
    public static void Relire() { force = true; Revoir(); }
    /// <summary>À chaque passage, même quand rien n'a changé.</summary>
    public static event Action Passage;
    /// <summary>Tout ce que le Dock et la barre montrent des fenêtres.</summary>
    static string Etat(List<Fenetre> l) {
      var s = new System.Text.StringBuilder(64 + l.Count * 64).Append(Active).Append(NomActif).Append('|').Append(Demarrer).Append(PleinEcran ? '1' : '0').Append(BarreWindows.EnApercu ? '1' : '0').Append(Active != IntPtr.Zero && Devant(Active) ? '1' : '0'); foreach (var m in pleins.OrderBy(x => (long)x)) s.Append(',').Append(m);
      foreach (var f in l) s.Append('\n').Append(f.H).Append(Natif.IsIconic(f.H) ? 'r' : 'o').Append(places.TryGetValue(f.H, out var m) ? m : IntPtr.Zero).Append(Appels.ContainsKey(f.H) ? '!' : ' ').Append(f.Cle).Append('|').Append(f.Appli?.Nom).Append('|').Append(f.Titre); return s.ToString();
    }
    static void Revoir() {
      var l = new List<Fenetre>();
      Natif.EnumWindows((h, p) => { if (EstFenetre(h) && Natif.Titre(h) != "") { var c = Natif.Classe(h); if (c != "Progman" && c != "WorkerW") { var f = Decrire(h); if (f.Cle != "") l.Add(f); } } return true; }, IntPtr.Zero);
      foreach (var h in places.Keys.Where(h => !l.Any(f => f.H == h)).ToList()) places.Remove(h); foreach (var h in sus.Keys.Where(h => !l.Any(f => f.H == h)).ToList()) if (!Natif.IsWindow(h)) sus.Remove(h); foreach (var f in l) if (!Natif.IsIconic(f.H)) places[f.H] = Natif.MonitorFromWindow(f.H, 2);
      Ouvertes = l; Deguise.Suivre(l); Aspiration.Suivre(l.Select(f => f.H));
      var a = Natif.GetForegroundWindow();
      Natif.GetWindowThreadProcessId(a, out var pid);
      var cl = Natif.Classe(a);
      if (a != IntPtr.Zero && (pid != Nous || l.Any(f => f.H == a)) && cl != "Shell_TrayWnd" && cl != "Shell_SecondaryTrayWnd") {
        Active = a;
        NomActif = l.FirstOrDefault(f => f.H == a) is Fenetre x ? x.Appli?.Nom ?? Applis.NomExe(x.Exe) : "Bureau";
      } else if (!Natif.IsWindow(Active)) { Active = IntPtr.Zero; NomActif = "Bureau"; }
      PleinEcran = EstPleinEcran(a, cl, pid); Demarrer = EstDemarrer(cl, pid) ? Natif.MonitorFromWindow(a, 2) : IntPtr.Zero; pleins = Pleins(l); if (PleinEcran) pleins.Add(Natif.MonitorFromWindow(a, 2)); pleins.Remove(Demarrer);
      foreach (var h in Appels.Keys.Where(h => h == a || !l.Any(f => f.H == h)).ToList()) Appels.Remove(h); Gestes.Regler(); Places.Relire(l);
      Passage?.Invoke(); var e = Etat(l); if (!force && e == dernier) return; dernier = e; force = false; Change?.Invoke();
    }
    static readonly HashSet<string> Menus = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "StartMenuExperienceHost", "SearchHost", "SearchApp", "SearchUI" };
    static bool EstDemarrer(string classe, uint pid) => classe == "Windows.UI.Core.CoreWindow" && Menus.Contains(System.IO.Path.GetFileNameWithoutExtension(Natif.CheminProcessus(pid)));
    static bool Couvre(IntPtr h, IntPtr m) { var i = new Natif.MONITORINFO { cbSize = System.Runtime.InteropServices.Marshal.SizeOf(typeof(Natif.MONITORINFO)) }; return Natif.GetMonitorInfo(m, ref i) && Natif.GetWindowRect(h, out var r) && r.Left <= i.rcMonitor.Left && r.Top <= i.rcMonitor.Top && r.Right >= i.rcMonitor.Right && r.Bottom >= i.rcMonitor.Bottom; }
    /// <summary>Par écran, la première fenêtre du dessus décide : une vidéo reste en plein écran même quand on travaille à côté, sur l'autre.</summary>
    static HashSet<IntPtr> Pleins(List<Fenetre> l) {
      var r = new HashSet<IntPtr>(); var vus = new HashSet<IntPtr>();
      foreach (var f in l) { if (Natif.IsIconic(f.H)) continue; var m = Natif.MonitorFromWindow(f.H, 2); if (vus.Contains(m)) continue; bool c = Couvre(f.H, m); if (!c && Devant(f.H)) continue; vus.Add(m); if (c) r.Add(m); }
      return r;
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint q);
    /// <summary>Windows dit qu'une appli appelle (message, téléchargement fini…).</summary>
    public static void Appeler(IntPtr h) {
      if (garde == null) return; var f = Ouvertes.FirstOrDefault(x => x.H == h) ?? Ouvertes.FirstOrDefault(x => x.H == GetAncestor(h, 3)); if (f == null) { Natif.GetWindowThreadProcessId(h, out var p); f = Ouvertes.FirstOrDefault(x => { Natif.GetWindowThreadProcessId(x.H, out var q); return p != 0 && p == q; }); }
      if (f == null || f.H == Natif.GetForegroundWindow() || Appels.ContainsKey(f.H)) return;       // elle clignote plusieurs fois : une seule annonce
      Appels[f.H] = DateTime.Now; Aspiration.Noter("appel : " + f.Titre); Change?.Invoke();
    }
    /// <summary>Un jeu ou une vidéo couvre son écran : nos barres doivent s'effacer.</summary>
    static bool EstPleinEcran(IntPtr h, string classe, uint pid) {
      if (h == IntPtr.Zero || pid == Nous || classe == "Progman" || classe == "WorkerW" || classe == "#32769" || classe == "Shell_TrayWnd" || classe == "Shell_SecondaryTrayWnd" || classe == "Windows.UI.Core.CoreWindow" || classe == "XamlExplorerHostIslandWindow" || !Natif.IsWindowVisible(h)) return false;
      return Couvre(h, Natif.MonitorFromWindow(h, 2));
    }

    public static void Activer(IntPtr h) { if (Natif.IsIconic(h)) Aspiration.Sortir(h, () => { Natif.ShowWindowAsync(h, 9); Natif.SetForegroundWindow(h); }); else Natif.SetForegroundWindow(h); }
    // ---- Toujours devant ----
    public static bool DesEpinglees => Epinglees.Count > 0;
    static readonly HashSet<IntPtr> Epinglees = new HashSet<IntPtr>();       // remises à leur place en quittant
    public static bool Devant(IntPtr h) => (Natif.GetWindowLong(h, -20) & 8) != 0;
    public static void Epingler(IntPtr h) {
      if (!Ouvertes.Any(f => f.H == h)) return; bool oui = !Devant(h);
      if (!Natif.SetWindowPos(h, (IntPtr)(oui ? -1 : -2), 0, 0, 0, 0, 0x1 | 0x2 | 0x10)) return;       // fenêtre d'administrateur
      if (oui) Epinglees.Add(h); else Epinglees.Remove(h); Change?.Invoke();
    }
    /// <summary>Passe à la fenêtre suivante de la même appli.</summary>
    public static void Suivante() {
      var f = Ouvertes.FirstOrDefault(x => x.H == Natif.GetForegroundWindow()); if (f == null) return;
      var l = Ouvertes.Where(x => x.Cle == f.Cle).OrderBy(x => x.H.ToInt64()).ToList(); if (l.Count > 1) Activer(l[(l.IndexOf(f) + 1) % l.Count].H);
    }
    public static void Fermer(IntPtr h) => Natif.PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero);
    public static void Reduire(IntPtr h) => Natif.ShowWindowAsync(h, 6);
    public static void Agrandir(IntPtr h) => Natif.ShowWindowAsync(h, Natif.IsZoomed(h) ? 9 : 3);
    public static void Ranger(IntPtr h, bool gauche) { Activer(h); Natif.Touches(0x5B, (byte)(gauche ? 0x25 : 0x27)); }
  }
}
