using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Limpide {
  /// <summary>
  /// Les gros logiciels ouverts mais oubliés derrière les autres dépensent moins : Windows les fait tourner sur ses cœurs économes et reprend la mémoire qu'ils n'utilisent pas.
  /// Ils ne sont ni fermés ni figés : messages, téléchargements et notifications continuent. Dès qu'on y revient, tout est remis comme avant.
  /// On laisse tranquille ce qui joue un son, ce qui écoute le micro, ce qui travaille et ce qui se voit à l'écran.
  /// </summary>
  static class Repos {
    [StructLayout(LayoutKind.Sequential)] struct FREIN { public uint Version, Masque, Etat; }
    [DllImport("kernel32.dll")] static extern bool SetProcessInformation(IntPtr p, int quoi, ref FREIN f, int taille);
    [DllImport("kernel32.dll")] static extern bool GetProcessInformation(IntPtr p, int quoi, ref FREIN f, int taille);
    [DllImport("kernel32.dll")] static extern bool SetProcessInformation(IntPtr p, int quoi, ref uint v, int taille);
    [DllImport("kernel32.dll")] static extern bool GetProcessInformation(IntPtr p, int quoi, ref uint v, int taille);
    [DllImport("kernel32.dll")] static extern bool SetProcessWorkingSetSize(IntPtr p, IntPtr min, IntPtr max);
    [DllImport("kernel32.dll")] static extern bool GetProcessTimes(IntPtr p, out long ne, out long fin, out long noyau, out long perso);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Natif.POINT p);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint q);

    class Ralenti { public uint Pid, Memoire; public long Ne; public bool Frein; }
    class Endormi { public string Exe, Nom; public long Rendu; public List<Ralenti> L; }
    static readonly Dictionary<string, Endormi> endormis = new Dictionary<string, Endormi>(); static readonly Dictionary<string, DateTime> vus = new Dictionary<string, DateTime>();
    static DispatcherTimer tour; static bool occupe; static Dictionary<long, Conso.Releve> avant; static DateTime quand; static uint dernier; static string cleDernier = "", dit0;
    /// <summary>Les essais raccourcissent l'attente.</summary>
    static readonly int Vite = int.TryParse(Environment.GetEnvironmentVariable("LIMPIDE_REPOS"), out var n) ? n : 0;
    static TimeSpan Attente(bool reduite) => Vite > 0 ? TimeSpan.FromSeconds(Vite) : TimeSpan.FromMinutes(reduite ? 5 : 10);
    /// <summary>En dessous, il n'y a rien à gagner : on ne touche pas aux petits.</summary>
    public const long Gros = 120L << 20;
    static string Fichier => Path.Combine(Config.Dossier, "repos.txt");
    public static event Action Change;
    public static int Combien => endormis.Count;
    public static long Rendu => endormis.Values.Sum(e => e.Rendu);

    public static void Veiller(bool oui) {
      if (!oui || !Config.I.Repos || IntPtr.Size != 8) { if (tour == null) return; tour.Stop(); tour = null; Fenetres.Passage -= Voir; foreach (var k in endormis.Keys.ToList()) Reveiller(k); vus.Clear(); avant = null; return; }
      if (tour != null) return; Reprendre(); tour = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(Vite > 0 ? 5 : 60) }; tour.Tick += async (s, e) => { try { await Passer(); } catch (Exception x) { occupe = false; Journal.Note("repos", x); } }; tour.Start(); Fenetres.Passage += Voir; Voir();
    }

    static uint Pid(IntPtr h) { Natif.GetWindowThreadProcessId(h, out var p); return p; }
    /// <summary>L'appli de devant : si elle dormait, elle se réveille à l'instant.</summary>
    static void Voir() {
      var w = Natif.GetForegroundWindow(); if (Natif.IsIconic(w) || !Natif.IsWindowVisible(w)) return;       // Windows laisse parfois « devant » une fenêtre réduite
      var p = Pid(w); if (p != dernier) { dernier = p; cleDernier = p == 0 ? "" : Natif.CheminProcessus(p).ToLowerInvariant(); }
      if (cleDernier == "") return; vus[cleDernier] = DateTime.UtcNow; Reveiller(cleDernier);
    }
    /// <summary>Un bout de la fenêtre est-il visible ?</summary>
    static bool SeVoit(IntPtr h) {
      if (Natif.IsIconic(h) || !Natif.GetWindowRect(h, out var r)) return false; int l = r.Right - r.Left, t = r.Bottom - r.Top;
      foreach (var q in new[] { (.5, .5), (.1, .12), (.9, .12), (.1, .88), (.9, .88), (.5, .15), (.5, .85) }) if (GetAncestor(WindowFromPoint(new Natif.POINT { X = r.Left + (int)(l * q.Item1), Y = r.Top + (int)(t * q.Item2) }), 2) == h) return true; return false;
    }
    static readonly HashSet<string> Jamais = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "limpide", "obs64", "obs32", "uxplay", "uxplay-windows", "vmware", "vmware-vmx", "virtualbox", "virtualboxvm", "vmconnect", "parsecd", "anydesk", "teamviewer", "rustdesk" };
    public static bool Exclu(string exe) => exe == "" || exe.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows) + "\\", StringComparison.OrdinalIgnoreCase) || Jamais.Contains(Path.GetFileNameWithoutExtension(exe)) || Config.I.Eveilles.Contains(Path.GetFileName(exe), StringComparer.OrdinalIgnoreCase);

    /// <summary>Un programme et ceux qu'il a lancés, sans descendre dans une autre appli à fenêtre (un jeu lancé depuis sa boutique, par exemple).</summary>
    public static HashSet<long> Famille(IEnumerable<long> racines, Dictionary<long, Conso.Releve> tous, HashSet<long> autres) {
      var enfants = tous.Where(x => x.Value.Parent != 0).ToLookup(x => x.Value.Parent, x => x.Key); var r = new HashSet<long>(); var pile = new Stack<long>(racines.Where(tous.ContainsKey));
      while (pile.Count > 0) { var p = pile.Pop(); if (!r.Add(p)) continue; foreach (var e in enfants[p]) if (!autres.Contains(e) && tous[e].Naissance >= tous[p].Naissance) pile.Push(e); }       // né avant son « parent » : Windows a redonné le numéro à un autre
      return r;
    }

    static async Task Passer() {
      if (occupe) return; occupe = true; var ici = DateTime.UtcNow; int nous = System.Diagnostics.Process.GetCurrentProcess().Id; Voir();
      var apps = new Dictionary<string, (List<IntPtr> f, HashSet<long> p)>(); foreach (var f in Fenetres.Ouvertes) { if (string.IsNullOrEmpty(f.Exe)) continue; var k = f.Exe.ToLowerInvariant(); if (!apps.TryGetValue(k, out var x)) apps[k] = x = (new List<IntPtr>(), new HashSet<long>()); x.f.Add(f.H); x.p.Add(Pid(f.H)); }
      foreach (var k in endormis.Keys.Where(k => !apps.ContainsKey(k)).ToList()) Reveiller(k); foreach (var k in vus.Keys.Where(k => !apps.ContainsKey(k)).ToList()) vus.Remove(k);
      var voulus = new List<string>(); foreach (var a in apps) { if (!vus.ContainsKey(a.Key)) { vus[a.Key] = ici; continue; } bool visible = a.Value.f.Any(SeVoit); if (visible) { Reveiller(a.Key); continue; } if (!endormis.ContainsKey(a.Key) && !Exclu(a.Key) && ici - vus[a.Key] >= Attente(a.Value.f.All(Natif.IsIconic))) voulus.Add(a.Key); }
      if (Vite > 0) { var vu = string.Join("; ", apps.Select(a => Path.GetFileName(a.Key) + (a.Value.f.Any(SeVoit) ? " visible" : "") + (a.Value.f.All(Natif.IsIconic) ? " réduite" : "") + (endormis.ContainsKey(a.Key) ? " dort" : ""))) + " ; devant : " + Path.GetFileName(cleDernier); if (vu != dit0) { dit0 = vu; Aspiration.Noter("repos, fenêtres : " + vu); } }
      var dorment = endormis.ToDictionary(x => x.Key, x => x.Value.L.Select(y => (long)y.Pid).ToList()); if (voulus.Count + dorment.Count == 0) { avant = null; occupe = false; return; }
      var faits = await Task.Run(() => {
        var l = new List<(string cle, Endormi e)>(); var tous = Conso.Relever(); var t = DateTime.UtcNow; var base0 = avant; double duree = (t - quand).TotalMilliseconds * 10000; avant = tous; quand = t; if (base0 == null) return l;
        var sons = Sons.Actifs(); if (sons == null) return l; double Part(IEnumerable<long> f) => f.Sum(p => tous.TryGetValue(p, out var b) && base0.TryGetValue(p, out var a) && a.Naissance == b.Naissance ? b.Temps - a.Temps : 0) / Math.Max(1, duree);
        foreach (var d in dorment) if (d.Value.Any(sons.Contains) || Part(d.Value) > .25) l.Add((d.Key, null));        // il s'est remis à travailler
        foreach (var k in voulus) {
          var autres = new HashSet<long>(apps.Where(x => x.Key != k).SelectMany(x => x.Value.p)) { nous }; var f = Famille(apps[k].p, tous, autres); long rss = f.Sum(p => tous[p].Presente);
          if (Vite > 0) Aspiration.Noter($"repos ? {Path.GetFileName(k)} : {rss >> 20} Mo, {Part(f):0.000} d'un cœur, son : {f.Any(sons.Contains)}");
          if (rss < Gros || f.Any(sons.Contains) || Part(f) > .03) continue; var e = new Endormi { Exe = k, L = new List<Ralenti>() }; foreach (var p in f) { var r = Ralentir((uint)p, tous[p].Naissance); if (r != null) e.L.Add(r); } if (e.L.Count == 0) continue;
          System.Threading.Thread.Sleep(1500); var apres = Conso.Relever(); e.Rendu = Math.Max(0, rss - f.Sum(p => apres.TryGetValue(p, out var x) ? x.Presente : 0)); l.Add((k, e));
        }
        return l;
      });
      occupe = false; bool change = false; foreach (var (k, e) in faits) { if (e == null) { vus[k] = DateTime.UtcNow; Reveiller(k); continue; } change = true; e.Nom = Fenetres.Ouvertes.FirstOrDefault(f => string.Equals(f.Exe, k, StringComparison.OrdinalIgnoreCase)) is Fenetre w ? w.Appli?.Nom ?? Applis.NomExe(w.Exe) : Path.GetFileNameWithoutExtension(k); endormis[k] = e; Aspiration.Noter("au repos : " + e.Nom + ", " + (e.Rendu >> 20) + " Mo rendus"); }
      if (change) { Ecrire(); Change?.Invoke(); } Voir(); if (tour == null) foreach (var k in endormis.Keys.ToList()) Reveiller(k);       // revenu devant, ou coupé, pendant le travail
    }

    static Ralenti Ralentir(uint pid, long ne) {
      var h = Natif.OpenProcess(0x1300, false, pid); if (h == IntPtr.Zero) return null;       // demander sa mémoire, ses réglages ; refusé pour un programme lancé en administrateur
      try {
        if (!GetProcessTimes(h, out var n, out _, out _, out _) || n != ne) return null; var r = new Ralenti { Pid = pid, Ne = ne, Memoire = 5 }; GetProcessInformation(h, 0, ref r.Memoire, 4);
        var f = new FREIN { Version = 1 }; if (!GetProcessInformation(h, 4, ref f, 12) || f.Masque == 0) { f = new FREIN { Version = 1, Masque = 5, Etat = 5 }; r.Frein = SetProcessInformation(h, 4, ref f, 12); if (!r.Frein) { f = new FREIN { Version = 1, Masque = 1, Etat = 1 }; r.Frein = SetProcessInformation(h, 4, ref f, 12); } }       // s'il gère déjà ses économies, on ne s'en mêle pas ; Windows 10 sait les régler mais pas les lire
        uint bas = 1; SetProcessInformation(h, 0, ref bas, 4); SetProcessWorkingSetSize(h, (IntPtr)(-1), (IntPtr)(-1)); return r;
      } finally { Natif.CloseHandle(h); }
    }
    static void Rendre(Ralenti r) {
      var h = Natif.OpenProcess(0x1200, false, r.Pid); if (h == IntPtr.Zero) return;
      try { if (!GetProcessTimes(h, out var n, out _, out _, out _) || n != r.Ne) return; if (r.Frein) { var f = new FREIN { Version = 1 }; SetProcessInformation(h, 4, ref f, 12); } var m = r.Memoire; SetProcessInformation(h, 0, ref m, 4); } finally { Natif.CloseHandle(h); }
    }
    static void Reveiller(string cle) { if (!endormis.TryGetValue(cle, out var e)) return; endormis.Remove(cle); foreach (var r in e.L) Rendre(r); Aspiration.Noter("réveillé : " + e.Nom); Ecrire(); Change?.Invoke(); }

    // ---- Noté sur disque : si Limpide est arrêté brutalement, ses dormeurs sont quand même réveillés ----
    static void Ecrire() { try { if (endormis.Count == 0) { File.Delete(Fichier); return; } Directory.CreateDirectory(Config.Dossier); File.WriteAllLines(Fichier, endormis.Values.SelectMany(e => e.L).Select(r => $"{r.Pid};{r.Ne};{(r.Frein ? 1 : 0)};{r.Memoire}")); } catch (Exception e) { Journal.Note("repos", e); } }
    public static void Reprendre() {
      try { if (!File.Exists(Fichier)) return; foreach (var l in File.ReadAllLines(Fichier)) { var c = l.Split(';'); if (c.Length == 4) Rendre(new Ralenti { Pid = uint.Parse(c[0]), Ne = long.Parse(c[1], CultureInfo.InvariantCulture), Frein = c[2] == "1", Memoire = uint.Parse(c[3]) }); } File.Delete(Fichier); } catch (Exception e) { Journal.Note("repos", e); }
    }

    /// <summary>Dans la page « Alléger ».</summary>
    public static void Page(StackPanel s) {
      var dit = UI.Texte(" ", 12.5, "Gris"); dit.Margin = new Thickness(4, 10, 0, 0); var liste = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
      void Dire() {
        int n = Combien; dit.Text = !Config.I.Repos ? "Coupé." : n == 0 ? "Aucun au repos pour l'instant. Ça commence après 5 à 10 minutes sans y toucher." : (n == 1 ? "1 logiciel au repos" : n + " logiciels au repos") + ", " + Nettoyage.Lisible(Rendu) + " de mémoire rendue."; liste.Children.Clear(); var l = new List<UIElement>();
        foreach (var e in endormis.Values.ToList()) l.Add(UI.Ligne(null, e.Nom, "Au repos, " + Nettoyage.Lisible(e.Rendu) + " rendus.", Bouton("Garder éveillé", e.Nom, () => { Config.I.Eveilles.Add(Path.GetFileName(e.Exe)); Config.I.Ecrire(); Reveiller(e.Exe); Dire(); })));
        foreach (var x in Config.I.Eveilles.ToList()) l.Add(UI.Ligne(null, Path.GetFileNameWithoutExtension(x), "Toujours éveillé.", Bouton("Laisser dormir", x, () => { Config.I.Eveilles.Remove(x); Config.I.Ecrire(); Dire(); }))); if (l.Count > 0) liste.Children.Add(UI.Groupe(l));
      }
      Button Bouton(string t, string qui, Action a) { var b = UI.Bouton(t, a, "Second"); System.Windows.Automation.AutomationProperties.SetName(b, t + " : " + qui); return b; }
      s.Children.Add(UI.Groupe(new UIElement[] { UI.Ligne(null, "Mettre au repos les gros logiciels oubliés", "Ouverts mais cachés depuis un moment, ils rendent leur mémoire et calculent à l'économie. Ils restent ouverts, reçoivent leurs messages, et repartent dès que tu y reviens. Musique, appels et calculs en cours ne sont pas touchés.", UI.Inter(Config.I.Repos, v => { Config.I.Repos = v; Config.I.Ecrire(); Programme.Veilleurs(); Dire(); }, "Mettre au repos les gros logiciels oubliés")) }));
      s.Children.Add(dit); s.Children.Add(liste); Action suivre = Dire; Change += suivre; s.Unloaded += (o, e) => Change -= suivre; Dire();
    }
  }

  /// <summary>Qui joue un son ou écoute le micro en ce moment.</summary>
  static class Sons {
    
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IEnumerateur { [PreserveSig] int Appareils(int sens, int etat, out ICollection l); }
    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ICollection { [PreserveSig] int Combien(out uint n); [PreserveSig] int Un(uint i, out IAppareil a); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IAppareil { [PreserveSig] int Activer(ref Guid id, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IGestion { void A(); void B(); [PreserveSig] int Sessions(out ISessions s); }
    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ISessions { [PreserveSig] int Combien(out int n); [PreserveSig] int Une(int i, [MarshalAs(UnmanagedType.IUnknown)] out object s); }
    [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ISession { [PreserveSig] int Etat(out int e); void B(); void C(); void D(); void E(); void F(); void G(); void H(); void I(); void J(); void K(); [PreserveSig] int Processus(out uint p); }

    /// <summary>Un seul chemin pour tout Limpide : Windows ne donne qu'un objet par programme, et .NET refuse de le voir sous deux noms.</summary>
    public static object Appareils() => Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E"), true));
    /// <summary>null : Windows n'a pas répondu, on ne sait pas.</summary>
    public static HashSet<long> Actifs() {
      var r = new HashSet<long>(); object tout = null;
      try {
        try { tout = Sons.Appareils(); } catch (COMException) { return r; }       // pas de son du tout sur ce PC
        if (((IEnumerateur)tout).Appareils(2, 1, out var l) != 0) return r; l.Combien(out var n); var id = typeof(IGestion).GUID;
        for (uint i = 0; i < n; i++) {
          if (l.Un(i, out var a) != 0 || a.Activer(ref id, 23, IntPtr.Zero, out var g) != 0) continue; if (((IGestion)g).Sessions(out var s) != 0) return null; s.Combien(out var k);
          for (int j = 0; j < k; j++) { if (s.Une(j, out var o) != 0) continue; var x = (ISession)o; if (x.Etat(out var e) == 0 && e == 1) { x.Processus(out var p); if (p != 0) r.Add(p); } Marshal.ReleaseComObject(o); }
          Marshal.ReleaseComObject(s); Marshal.ReleaseComObject(g); Marshal.ReleaseComObject(a);
        }
        Marshal.ReleaseComObject(l); return r;
      } catch (Exception e) { Journal.Note("sons", e); return null; } finally { if (tout != null) Marshal.ReleaseComObject(tout); }
    }
  }
}
