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
    public static event Action Change;
    static readonly uint Nous = (uint)Process.GetCurrentProcess().Id;
    static readonly List<IntPtr> Crochets = new List<IntPtr>();
    static Natif.EvenementWin garde;          // référence gardée : sinon le ramasse-miettes la supprime et Windows appelle dans le vide
    static DispatcherTimer bientot, secours;

    public static void Suivre() {
      if (garde != null) return;
      bientot = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) }; bientot.Tick += (s, e) => { bientot.Stop(); Relire(); };
      secours = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) }; secours.Tick += (s, e) => Relire(); secours.Start();
      garde = (k, evt, h, objet, enfant, t, m) => { if (evt == 0x16 && objet == 0) Aspiration.Entrer(h); if (objet == 0 && enfant == 0) { if (evt == 0xA) Places.Prise(h); else if ((evt == 0x8002 || evt == 0x8018) && Places.Utile(h) && EstFenetre(h) && Natif.Classe(h) != "ApplicationFrameWindow") Places.Arrivee(Decrire(h)); } if (objet == 0 && enfant == 0 && !bientot.IsEnabled) bientot.Start(); };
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
    static Fenetre Decrire(IntPtr h) {
      Natif.GetWindowThreadProcessId(h, out var pid);
      var f = new Fenetre { H = h, Titre = Natif.Titre(h), Exe = Natif.CheminProcessus(pid), Id = Natif.IdAppli(h) };
      f.Appli = pid == Nous ? Notre(h) : Deguise.EstAirPlay(f.Exe) ? new Appli { Id = Disposition.DockId("Recopie"), Nom = "Recopie", Cle = "recopie" } : Applis.Trouver(f.Id, f.Exe);
      return f;
    }

    public static void Relire() {
      var l = new List<Fenetre>();
      Natif.EnumWindows((h, p) => { if (EstFenetre(h) && Natif.Titre(h) != "") { var c = Natif.Classe(h); if (c != "Progman" && c != "WorkerW") { var f = Decrire(h); if (f.Cle != "") l.Add(f); } } return true; }, IntPtr.Zero);
      Ouvertes = l; Deguise.Suivre(l); Aspiration.Suivre(l.Select(f => f.H));
      var a = Natif.GetForegroundWindow();
      Natif.GetWindowThreadProcessId(a, out var pid);
      var cl = Natif.Classe(a);
      if (a != IntPtr.Zero && (pid != Nous || l.Any(f => f.H == a)) && cl != "Shell_TrayWnd") {
        Active = a;
        NomActif = l.FirstOrDefault(f => f.H == a) is Fenetre x ? x.Appli?.Nom ?? Applis.NomExe(x.Exe) : "Bureau";
      } else if (!Natif.IsWindow(Active)) { Active = IntPtr.Zero; NomActif = "Bureau"; }
      PleinEcran = EstPleinEcran(a, cl, pid); Gestes.Regler(); Places.Relire(l);
      Change?.Invoke();
    }
    /// <summary>Un jeu ou une vidéo couvre l'écran principal : nos barres doivent s'effacer.</summary>
    static bool EstPleinEcran(IntPtr h, string classe, uint pid) {
      if (h == IntPtr.Zero || pid == Nous || classe == "Progman" || classe == "WorkerW" || classe == "#32769" || classe == "Shell_TrayWnd" || classe == "Windows.UI.Core.CoreWindow" || classe == "XamlExplorerHostIslandWindow" || !Natif.IsWindowVisible(h)) return false;
      var e = Natif.EcranPrincipal(out _);
      return Natif.GetWindowRect(h, out var r) && r.Left <= e.Left && r.Top <= e.Top && r.Right >= e.Right && r.Bottom >= e.Bottom;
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
