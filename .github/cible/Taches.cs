using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;

namespace Limpide {
  /// <summary>
  /// Le gestionnaire des tâches. Il doit s'ouvrir quand plus rien ne répond : il vit dans le gardien, prêt d'avance, et se dessine lui-même sans WPF.
  /// Il passe avant les autres programmes, sa mémoire ne part pas sur le disque, et aucune lecture de fichier ni aucun appel à une fenêtre bloquée ne le retient.
  /// Ne rien utiliser ici qui charge l'interface de Limpide.
  /// </summary>
  static class Taches {
    const string CLASSE = "Limpide.Taches"; const uint OUVRIR = 0x8001, REGLER = 0x8002, REDESSINER = 0x8003, REMETTRE = 0x8004;
    #region Windows
    delegate IntPtr Fonction(IntPtr h, uint m, IntPtr w, IntPtr l); delegate IntPtr Crochet(int n, IntPtr w, IntPtr l); delegate bool Chaque(IntPtr h, IntPtr l);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct CLASSEF { public uint taille, style; public Fonction f; public int c, d; public IntPtr inst, icone, curseur, fond; public string menu, nom; public IntPtr petite; }
    [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr h; public uint m; public IntPtr w, l; public uint t; public int x, y; }
    [StructLayout(LayoutKind.Sequential)] struct R4 { public int G, H, D, B; public R4(int g, int h, int d, int b) { G = g; H = h; D = d; B = b; } public int L => D - G; public int T => B - H; public bool Dans(int x, int y) => x >= G && x < D && y >= H && y < B; }
    [StructLayout(LayoutKind.Sequential)] struct P2 { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct PEINT { public IntPtr dc; public int f; public R4 r; public int a, b; public long c, d, e, g; }
    [StructLayout(LayoutKind.Sequential)] struct MEM { public uint taille, charge; public ulong total, libre, a, b, c, d, e; }
    [StructLayout(LayoutKind.Sequential)] struct ECRAN { public int taille; public R4 tout, travail; public uint f; }
    [StructLayout(LayoutKind.Sequential)] struct COPIE { public IntPtr quoi; public int n; public IntPtr p; }
    [StructLayout(LayoutKind.Sequential)] struct FREIN { public uint Version, Masque, Etat; }
    [StructLayout(LayoutKind.Sequential)] struct GDIP { public uint v; public IntPtr a; public int b, c; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern ushort RegisterClassExW(ref CLASSEF c);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateWindowExW(uint ex, string c, string t, uint s, int x, int y, int l, int h, IntPtr p, IntPtr m, IntPtr i, IntPtr q);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr DefWindowProcW(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern int GetMessageW(out MSG m, IntPtr h, uint a, uint b);
    [DllImport("user32.dll")] static extern bool TranslateMessage(ref MSG m);
    [DllImport("user32.dll")] static extern IntPtr DispatchMessageW(ref MSG m);
    [DllImport("user32.dll")] static extern bool PostMessageW(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern IntPtr SendMessageTimeoutW(IntPtr h, uint m, IntPtr w, ref COPIE l, uint f, uint t, out IntPtr r);
    [DllImport("user32.dll")] static extern void PostQuitMessage(int c);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowW(string c, string t);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int n);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsHungAppWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool EnumWindows(Chaque f, IntPtr l);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint q);
    [DllImport("user32.dll")] static extern int GetWindowLongW(IntPtr h, int i);
    [DllImport("user32.dll")] static extern int GetWindowTextLengthW(IntPtr h);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h); [DllImport("user32.dll")] static extern void SwitchToThisWindow(IntPtr h, bool alt); [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow(); [DllImport("user32.dll")] static extern bool UpdateWindow(IntPtr h); [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassNameW(IntPtr h, [Out] char[] s, int n);
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int l, int t, uint f);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out R4 r);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out R4 r);
    [DllImport("user32.dll")] static extern bool ScreenToClient(IntPtr h, ref P2 p);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out P2 p);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(P2 p, uint f);
    [DllImport("user32.dll")] static extern bool GetMonitorInfoW(IntPtr m, ref ECRAN e);
    [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr m, int t, out uint x, out uint y);
    [DllImport("user32.dll")] static extern IntPtr BeginPaint(IntPtr h, out PEINT p);
    [DllImport("user32.dll")] static extern bool EndPaint(IntPtr h, ref PEINT p);
    [DllImport("user32.dll")] static extern bool InvalidateRect(IntPtr h, IntPtr r, bool e);
    [DllImport("user32.dll")] static extern IntPtr SetTimer(IntPtr h, IntPtr id, uint ms, IntPtr f);
    [DllImport("user32.dll")] static extern bool KillTimer(IntPtr h, IntPtr id);
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint m, uint v);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookExW(int id, Crochet f, IntPtr m, uint t);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int n, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int v);
    [DllImport("user32.dll")] static extern void keybd_event(byte v, byte s, uint f, UIntPtr e);
    [DllImport("user32.dll")] static extern IntPtr LoadCursorW(IntPtr i, IntPtr n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int DrawTextW(IntPtr dc, string t, int n, ref R4 r, uint f);
    [DllImport("user32.dll")] static extern bool DrawIconEx(IntPtr dc, int x, int y, IntPtr i, int l, int h, uint e, IntPtr b, uint f);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint PrivateExtractIconsW(string f, int i, int l, int h, out IntPtr ic, out uint id, uint n, uint d);
    [DllImport("user32.dll")] static extern int SetWindowRgn(IntPtr h, IntPtr r, bool d);
    [DllImport("gdi32.dll")] static extern IntPtr CreateRoundRectRgn(int a, int b, int c, int d, int e, int f);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr d);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleBitmap(IntPtr d, int l, int h);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr d, IntPtr o);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
    [DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr d, int x, int y, int l, int h, IntPtr s, int a, int b, uint r);
    [DllImport("gdi32.dll")] static extern int SetBkMode(IntPtr d, int m);
    [DllImport("gdi32.dll")] static extern uint SetTextColor(IntPtr d, uint c);
    [DllImport("gdi32.dll")] static extern int IntersectClipRect(IntPtr d, int a, int b, int c, int e);
    [DllImport("gdi32.dll")] static extern int SelectClipRgn(IntPtr d, IntPtr r);
    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateFontW(int h, int l, int e, int o, int g, uint i, uint s, uint b, uint c, uint p, uint q, uint t, uint f, string n);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr d);
    [DllImport("gdiplus.dll")] static extern int GdiplusStartup(out IntPtr j, ref GDIP i, IntPtr o);
    [DllImport("gdiplus.dll")] static extern int GdipCreateFromHDC(IntPtr d, out IntPtr g);
    [DllImport("gdiplus.dll")] static extern int GdipDeleteGraphics(IntPtr g);
    [DllImport("gdiplus.dll")] static extern int GdipSetSmoothingMode(IntPtr g, int m);
    [DllImport("gdiplus.dll")] static extern int GdipCreatePath(int m, out IntPtr p);
    [DllImport("gdiplus.dll")] static extern int GdipAddPathArc(IntPtr p, float x, float y, float l, float h, float a, float b);
    [DllImport("gdiplus.dll")] static extern int GdipClosePathFigure(IntPtr p);
    [DllImport("gdiplus.dll")] static extern int GdipDeletePath(IntPtr p);
    [DllImport("gdiplus.dll")] static extern int GdipCreateSolidFill(uint c, out IntPtr b);
    [DllImport("gdiplus.dll")] static extern int GdipCreateLineBrushI(ref P2 a, ref P2 b, uint c, uint d, int m, out IntPtr p);
    [DllImport("gdiplus.dll")] static extern int GdipDeleteBrush(IntPtr b);
    [DllImport("gdiplus.dll")] static extern int GdipFillPath(IntPtr g, IntPtr b, IntPtr p);
    [DllImport("gdiplus.dll")] static extern int GdipCreatePen1(uint c, float l, int u, out IntPtr p);
    [DllImport("gdiplus.dll")] static extern int GdipDeletePen(IntPtr p);
    [DllImport("gdiplus.dll")] static extern int GdipDrawPath(IntPtr g, IntPtr p, IntPtr t);
    [DllImport("gdiplus.dll")] static extern int GdipDrawLine(IntPtr g, IntPtr p, float a, float b, float c, float d);
    [DllImport("ntdll.dll")] static extern int NtQuerySystemInformation(int q, IntPtr b, int n, out int r);
    [DllImport("ntdll.dll")] static extern int NtSuspendProcess(IntPtr p);
    [DllImport("ntdll.dll")] static extern int NtResumeProcess(IntPtr p);
    [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr OpenProcess(uint a, bool b, uint pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool TerminateProcess(IntPtr p, uint c);
    [DllImport("kernel32.dll")] static extern bool GetProcessTimes(IntPtr p, out long ne, out long fin, out long noyau, out long perso);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageNameW(IntPtr p, uint f, System.Text.StringBuilder s, ref int n);
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MEM m);
    [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
    [DllImport("kernel32.dll")] static extern uint GetCurrentProcessId();
    [DllImport("kernel32.dll")] static extern bool SetPriorityClass(IntPtr p, uint c);
    [DllImport("kernel32.dll")] static extern bool SetProcessWorkingSetSizeEx(IntPtr p, IntPtr min, IntPtr max, uint f);
    [DllImport("kernel32.dll")] static extern bool SetProcessInformation(IntPtr p, int q, ref FREIN f, int n);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandleW(string n);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern IntPtr ShellExecuteW(IntPtr h, string v, string f, string a, string d, int s);
    [DllImport("imm32.dll")] static extern bool ImmDisableIME(uint fil); [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
    #endregion

    // ---- Côté Limpide ----
    /// <summary>Le menu de la goutte, la recherche, la grille. Si le gardien n'a pas la fenêtre, elle s'ouvre dans un programme à elle.</summary>
    public static void Ouvrir() {
      AllowSetForegroundWindow(-1); var w = FindWindowW(CLASSE, null); if (w != IntPtr.Zero && PostMessageW(w, OUVRIR, IntPtr.Zero, IntPtr.Zero)) return;
      System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(typeof(Taches).Assembly.Location, "--taches " + Teintes()) { UseShellExecute = false });
    }
    /// <summary>Le raccourci suit l'interrupteur de Fonctionnalités, les couleurs suivent le thème.</summary>
    public static void Regler() {
      var w = FindWindowW(CLASSE, null); if (w == IntPtr.Zero) return; PostMessageW(w, REGLER, (IntPtr)(Fonctions.Active("Taches") ? 1 : 0), IntPtr.Zero); var t = Teintes(); var c = new COPIE { n = t.Length * 2 + 2, p = Marshal.StringToHGlobalUni(t) };
      try { SendMessageTimeoutW(w, 0x4A, IntPtr.Zero, ref c, 2, 300, out _); } finally { Marshal.FreeHGlobal(c.p); }
    }
    public static string Ordre => (Fonctions.Active("Taches") ? "oui " : "non ") + Teintes();
    static string Teintes() => Teintes(Theme.Actuel);
    static string Teintes(Theme t) => string.Join(",", new[] { "Texte", "Gris", "Accent", "SurAccent", "Fond", "Carte", "Creux", "Bord" }.Select(k => t.Couleurs[k]).Concat(t.Encres).Concat(t.Choisie)).Replace("#", "");
    [MethodImpl(MethodImplOptions.NoInlining)] static string TeintesGardees() => Teintes(Theme.ParId(Config.I.Theme));

    // ---- Les couleurs : celles du thème Toile en attendant ----
    static uint[] c = Lire("F4F5F7,A3A7AF,F4F5F7,101114,17181B,1F2124,0B0C0D,24FFFFFF,555A62,24272B,2C2F34,3E4148,2EFFFFFF,F4F5F7,D5D7DB,8F939B,E9EBEE,FFFFFF,FFFFFF,101114");
    static uint[] Lire(string t) => t.Split(',').Select(x => x.Length == 8 ? Convert.ToUInt32(x, 16) : 0xFF000000 | Convert.ToUInt32(x, 16)).ToArray();
    static uint Texte => c[0]; static uint Gris => c[1]; static uint Accent => c[2]; const uint ROUGE = 0xFFE5484D;
    static uint Voile(uint x, double a) => x & 0xFFFFFF | (uint)(Math.Max(0, Math.Min(1, a)) * 255) << 24;

    // ---- Les mesures : un seul appel à Windows pour tous les programmes ----
    public class Groupe { public string Cle, Image, Nom, Exe; public Suspects.Avis Avis; public List<KeyValuePair<uint, long>> Pids = new List<KeyValuePair<uint, long>>(); public double Cpu; public long Memoire, Echange; public bool Fige, Protege; public IntPtr Fenetre; }
    static readonly HashSet<string> Intouchables = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "", "System", "Registry", "Memory Compression", "MemCompression", "Secure System", "Interrupts", "smss.exe", "csrss.exe", "wininit.exe", "winlogon.exe", "services.exe", "lsass.exe", "lsaiso.exe", "svchost.exe", "fontdrvhost.exe", "dwm.exe", "LogonUI.exe", "sihost.exe", "conhost.exe" };
    static IntPtr tampon; static int place = 1 << 20; static Dictionary<KeyValuePair<uint, long>, KeyValuePair<long, long>> avant = new Dictionary<KeyValuePair<uint, long>, KeyValuePair<long, long>>(); static long avantQuand; static Dictionary<KeyValuePair<uint, long>, string> chemins = new Dictionary<KeyValuePair<uint, long>, string>(); static readonly System.Text.StringBuilder large = new System.Text.StringBuilder(1024); static readonly uint moi = GetCurrentProcessId();
    public static List<Groupe> Tous = new List<Groupe>(); public static double Cpu, Ram; static ulong ramTotale; static readonly Dictionary<uint, long> enPause = new Dictionary<uint, long>();
    static readonly Dictionary<uint, KeyValuePair<IntPtr, bool>> fenetres = new Dictionary<uint, KeyValuePair<IntPtr, bool>>(); static readonly Chaque relever = Relever;
    static bool Relever(IntPtr h, IntPtr l) {
      if (!IsWindowVisible(h) || GetWindow(h, 4) != IntPtr.Zero || (GetWindowLongW(h, -20) & 0x80) != 0 || GetWindowTextLengthW(h) == 0) return true;
      GetWindowThreadProcessId(h, out var p); if (GetClassNameW(h, nomClasse, 32) == 5 && nomClasse[0] == 'G' && nomClasse[1] == 'h' && nomClasse[4] == 't') return true;       // le fantôme que Windows pose sur un programme figé : ce n'est pas Windows qui ne répond plus
      bool fige = IsHungAppWindow(h); if (!fenetres.TryGetValue(p, out var v) || fige && !v.Value) fenetres[p] = new KeyValuePair<IntPtr, bool>(h, fige); return true;
    }
    /// <summary>Demandé une fois par programme, et Windows le sait sans lire le disque. Deux programmes du même nom à deux endroits restent séparés : c'est la ruse la plus courante.</summary>
    static string Chemin(KeyValuePair<uint, long> id, Dictionary<KeyValuePair<uint, long>, string> neufs) {
      if (!chemins.TryGetValue(id, out var c)) { var h = OpenProcess(0x1000, false, id.Key); if (h != IntPtr.Zero) { int n = large.Capacity; large.Length = 0; if (QueryFullProcessImageNameW(h, 0, large, ref n)) c = large.ToString(); CloseHandle(h); } } neufs[id] = c; return c;
    }
    static readonly string Windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows).TrimEnd('\\') + "\\"; static bool Systeme(string nom, string exe) => Intouchables.Contains(nom) && (exe == null || exe.StartsWith(Windows, StringComparison.OrdinalIgnoreCase) || exe.IndexOf(':') < 0);
    public static void Mesurer() {
      if (IntPtr.Size != 8) return; if (tampon == IntPtr.Zero) tampon = Marshal.AllocHGlobal(place);
      int besoin; while (NtQuerySystemInformation(5, tampon, place, out besoin) == unchecked((int)0xC0000004)) { place = Math.Max(besoin, place) + (1 << 18); Marshal.FreeHGlobal(tampon); tampon = Marshal.AllocHGlobal(place); }
      fenetres.Clear(); EnumWindows(relever, IntPtr.Zero);
      long quand = System.Diagnostics.Stopwatch.GetTimestamp(); double duree = avantQuand == 0 ? 0 : (quand - avantQuand) / (double)System.Diagnostics.Stopwatch.Frequency; avantQuand = quand; double coeurs = duree * 1e7 * Environment.ProcessorCount;
      var apres = new Dictionary<KeyValuePair<uint, long>, KeyValuePair<long, long>>(avant.Count + 16); var neufs = new Dictionary<KeyValuePair<uint, long>, string>(avant.Count + 16); var g = new Dictionary<string, Groupe>(StringComparer.OrdinalIgnoreCase); double repos = -1;
      for (var p = tampon; ; p += Marshal.ReadInt32(p)) {
        uint pid = (uint)Marshal.ReadInt64(p, 80); long ne = Marshal.ReadInt64(p, 32), temps = Marshal.ReadInt64(p, 40) + Marshal.ReadInt64(p, 48), echange = Marshal.ReadInt64(p, 232) + Marshal.ReadInt64(p, 240); int n = Marshal.ReadInt16(p, 56); var q = Marshal.ReadIntPtr(p, 64);
        var id = new KeyValuePair<uint, long>(pid, ne); apres[id] = new KeyValuePair<long, long>(temps, echange); double part = 0; long debit = 0; if (coeurs > 0 && avant.TryGetValue(id, out var a)) { part = Math.Max(0, (temps - a.Key) / coeurs); debit = Math.Max(0, (long)((echange - a.Value) / duree)); }
        if (pid == 0) repos = part;
        else if (pid != moi) {
          var nom = n > 0 && q != IntPtr.Zero ? Marshal.PtrToStringUni(q, n / 2) : "System"; var ou = pid == 4 ? null : Chemin(id, neufs); var cle = ou == null ? nom : nom + "|" + ou.ToLowerInvariant(); if (!g.TryGetValue(cle, out var x)) g[cle] = x = new Groupe { Cle = cle, Image = nom, Exe = ou, Nom = Propre(nom), Protege = true };
          x.Pids.Add(id); x.Cpu += part; x.Memoire += Math.Max(0, Marshal.ReadInt64(p, 8)) is var m && m > 0 ? m : Marshal.ReadInt64(p, 144); x.Echange += debit; if (Marshal.ReadInt32(p, 100) != 0 && !Systeme(nom, ou)) x.Protege = false;
          if (fenetres.TryGetValue(pid, out var f)) { if (x.Fenetre == IntPtr.Zero || f.Value) x.Fenetre = f.Key; x.Fige |= f.Value; }
        }
        if (Marshal.ReadInt32(p) == 0) break;
      }
      avant = apres; chemins = neufs; foreach (var k in enPause.Keys.Where(k => !apres.ContainsKey(new KeyValuePair<uint, long>(k, enPause[k]))).ToList()) enPause.Remove(k);
      Cpu = coeurs <= 0 ? 0 : repos >= 0 ? Math.Max(0, Math.Min(1, 1 - repos)) : Math.Min(1, g.Values.Sum(x => x.Cpu)); var e = new MEM { taille = (uint)Marshal.SizeOf(typeof(MEM)) }; if (GlobalMemoryStatusEx(ref e)) { Ram = e.charge / 100.0; ramTotale = e.total; }
      foreach (var x in g.Values) lock (connus) { if (connus.TryGetValue(x.Cle, out var v)) x.Nom = v.Nom; if (avis.TryGetValue(x.Cle, out var s)) { x.Avis = s; x.Nom = x.Image; } }       // un suspect garde son vrai nom de fichier : l'autre, il l'a choisi
      foreach (var x in g.Values) if (x.Cpu > .2 && x.Fenetre == IntPtr.Zero && !x.Protege) { chauds.TryGetValue(x.Cle, out int n); chauds[x.Cle] = n + 1; } else chauds.Remove(x.Cle);
      Tous = g.Values.ToList();
    }
    static string Propre(string n) => n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? n.Substring(0, n.Length - 4) : n;
    static bool EnPause(Groupe g) => g.Pids.Any(p => enPause.TryGetValue(p.Key, out var n) && n == p.Value);

    /// <summary>Ce qui gêne le plus, en une phrase.</summary>
    public static string Diagnostic(IList<Groupe> l, double cpu, double ram, out Groupe qui) {
      qui = l.Where(x => x.Avis?.Louche == true).OrderByDescending(x => x.Avis.Points).FirstOrDefault(); if (qui != null) return (qui.Avis.Suspect ? "Suspect : " : "À vérifier : ") + qui.Nom + " " + qui.Avis.Pourquoi + "."; qui = l.FirstOrDefault(x => x.Fige); if (qui != null) return qui.Nom + " ne répond pas."; var s = l.Where(x => !x.Protege).ToList();
      qui = s.OrderByDescending(x => x.Cpu).FirstOrDefault(); if (qui != null && cpu > .7 && qui.Cpu > .25) return qui.Nom + " prend " + Pct(qui.Cpu) + " du processeur.";
      qui = s.OrderByDescending(x => x.Memoire).FirstOrDefault(); if (qui != null && ram > .88) return "La mémoire est presque pleine : " + qui.Nom + " en prend " + Poids(qui.Memoire) + ".";
      qui = null; return cpu > .85 ? "Le processeur est très occupé." : "Rien ne bloque le PC.";
    }
    public static string Pct(double x) => x < .0005 ? "0 %" : x < .1 ? (x * 100).ToString("0.0", Fr) + " %" : (x * 100).ToString("0", Fr) + " %"; static readonly System.Globalization.CultureInfo Fr = new System.Globalization.CultureInfo("fr-FR");
    public static string Poids(long o) => o >= 1L << 30 ? (o / 1073741824.0).ToString("0.0", Fr) + " Go" : o >= 10L << 20 ? (o >> 20) + " Mo" : o >= 1 << 20 ? (o / 1048576.0).ToString("0.0", Fr) + " Mo" : (o >> 10) + " Ko";

    // ---- Noms et icônes : lus sur le disque, donc à part, et jamais attendus ----
    class Connu { public string Nom; public IntPtr Icone; } static readonly Dictionary<string, Connu> connus = new Dictionary<string, Connu>(StringComparer.OrdinalIgnoreCase); static readonly Queue<KeyValuePair<string, string>> aLire = new Queue<KeyValuePair<string, string>>(); static readonly HashSet<string> demandes = new HashSet<string>(StringComparer.OrdinalIgnoreCase); static Thread lecteur; static string trace;
    static void Demander() { lock (aLire) { foreach (var g in Tous) { if (g.Exe == null) continue; if (!Systeme(g.Image, g.Exe) && demandes.Add(g.Cle)) aLire.Enqueue(new KeyValuePair<string, string>(g.Cle, g.Exe)); bool chaud = chauds.TryGetValue(g.Cle, out int n) && n >= 6; if (!Systeme(g.Image, g.Exe) && juges.Add(g.Cle + (chaud ? "+" : ""))) lock (aJuger) { aJuger.Enqueue(() => Examiner(g.Cle, g.Exe, chaud)); Monitor.Pulse(aJuger); } } if (juge == null) { juge = new Thread(Juger) { IsBackground = true, Name = "suspects" }; juge.SetApartmentState(ApartmentState.STA); juge.Start(); } if (lecteur == null) { lecteur = new Thread(Renseigner) { IsBackground = true, Name = "noms" }; lecteur.Start(); } Monitor.Pulse(aLire); } }
    static void Renseigner() {
      while (true) {
        KeyValuePair<string, string> x; string t; lock (aLire) { while (aLire.Count == 0 && trace == null) Monitor.Wait(aLire); t = trace; trace = null; x = aLire.Count > 0 ? aLire.Dequeue() : default; }
        try {
          if (t != null) { var ft = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Limpide", "taches.txt"); if (t.Contains("ouvert en")) File.WriteAllText(ft, t); else File.AppendAllText(ft, t); } if (x.Key == null) continue;
          var v = new Connu { Nom = Propre(Path.GetFileName(x.Value)) }; if (PrivateExtractIconsW(x.Value, 0, (int)(24 * k), (int)(24 * k), out v.Icone, out _, 1, 0) == 0) v.Icone = IntPtr.Zero;
          var d = System.Diagnostics.FileVersionInfo.GetVersionInfo(x.Value).FileDescription?.Trim(); if (!string.IsNullOrEmpty(d) && d.Length < 60) v.Nom = d; lock (connus) connus[x.Key] = v; PostMessageW(F, REDESSINER, IntPtr.Zero, IntPtr.Zero);
        } catch { }
      }
    }

    // ---- Les suspects : dans un fil à part, qui laisse passer tout le reste ----
    static readonly Dictionary<string, Suspects.Avis> avis = new Dictionary<string, Suspects.Avis>(StringComparer.OrdinalIgnoreCase); static readonly Dictionary<string, int> chauds = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase); static readonly HashSet<string> juges = new HashSet<string>(StringComparer.OrdinalIgnoreCase); static readonly Queue<Action> aJuger = new Queue<Action>(); static Thread juge; static HashSet<string> demarrages; static volatile string occupe;
    [DllImport("kernel32.dll")] static extern IntPtr GetCurrentThread(); [DllImport("kernel32.dll")] static extern bool SetThreadPriority(IntPtr t, int p);
    static void Juger() { SetThreadPriority(GetCurrentThread(), 0x10000); while (true) { Action a; lock (aJuger) { while (aJuger.Count == 0) Monitor.Wait(aJuger); a = aJuger.Dequeue(); } try { a(); } catch (Exception e) { Noter(e); } } }
    /// <summary>Ce que l'utilisateur vient de demander passe avant les examens, et sans traîner.</summary>
    static void Vite(Action a) { lock (aJuger) { var r = aJuger.ToArray(); aJuger.Clear(); aJuger.Enqueue(() => { SetThreadPriority(GetCurrentThread(), 0x20000); try { a(); } finally { occupe = null; SetThreadPriority(GetCurrentThread(), 0x10000); PostMessageW(F, REDESSINER, IntPtr.Zero, IntPtr.Zero); } }); foreach (var x in r) aJuger.Enqueue(x); Monitor.Pulse(aJuger); } }
    static void Examiner(string cle, string exe, bool chaud) {
      if (demarrages == null) demarrages = Suspects.Demarrages(); if (exe.Equals(typeof(Taches).Assembly.Location, StringComparison.OrdinalIgnoreCase)) return; var a = Suspects.Juger(Suspects.Relever(exe, chaud, demarrages)); if (!a.Louche || Suspects.Sur(exe)) return; lock (connus) avis[cle] = a; lock (aLire) { trace = (trace ?? "") + (a.Suspect ? "suspect : " : "à vérifier : ") + exe + " : " + a.Pourquoi + "\r\n"; Monitor.Pulse(aLire); } PostMessageW(F, REDESSINER, IntPtr.Zero, IntPtr.Zero);
    }
    static void Verifier(Groupe g) {
      if (g?.Avis == null || occupe != null) return; occupe = "Vérification de " + g.Nom + "…"; Vite(() => { var v = Suspects.Verifier(g.Exe); lock (connus) {
        if (v == true) { avis[g.Cle] = new Suspects.Avis { Points = 9, Pourquoi = "contient un virus, dit l'antivirus de Windows" }; Dire("Un virus : supprime-le."); } else if (v == false && !g.Avis.Suspect) { avis.Remove(g.Cle); Dire("Rien trouvé : il a l'air sain."); } else Dire(v == false ? "Rien trouvé, mais reste prudent." : "L'antivirus de Windows ne répond pas."); } });
    }
    static void Croire(Groupe g) { if (g?.Avis == null || occupe != null) return; lock (connus) avis.Remove(g.Cle); g.Avis = null; Dire("D'accord, je ne le signale plus."); Vite(() => Suspects.Croire(g.Exe)); }
    static void Supprimer(Groupe g) {
      if (g?.Avis == null || occupe != null || !Suspects.Supprimable(g.Exe)) return; var cle = "x" + g.Cle; if (confirme != cle || Environment.TickCount - confirmeFin > 0) { confirme = cle; confirmeFin = Environment.TickCount + 5000; return; } confirme = null; occupe = "Suppression…"; int refus = 0;
      foreach (var p in g.Pids) { var h = Prendre(p, 1); if (h == IntPtr.Zero) { if (Marshal.GetLastWin32Error() == 5) refus++; continue; } if (!TerminateProcess(h, 1)) refus++; CloseHandle(h); enPause.Remove(p.Key); }
      Vite(() => { bool ok = refus == 0 && Suspects.Jeter(g.Exe); if (ok) lock (connus) { avis.Remove(g.Cle); juges.RemoveWhere(x => x.StartsWith(g.Cle)); } Dire(ok ? "Supprimé. Il est dans la Corbeille." : "Windows a refusé : lance une analyse de l'antivirus."); });
    }

    // ---- Agir ----
    static string dit; static int ditFin; static string confirme; static int confirmeFin; static List<KeyValuePair<uint, long>> refuses;
    static void Dire(string t) { dit = t; ditFin = Environment.TickCount + 5000; }
    /// <summary>Le même numéro peut servir à un autre programme entre deux relevés : on vérifie sa naissance avant d'agir.</summary>
    static IntPtr Prendre(KeyValuePair<uint, long> p, uint droit) { var h = OpenProcess(droit | 0x1000, false, p.Key); if (h == IntPtr.Zero) return h; if (GetProcessTimes(h, out var ne, out _, out _, out _) && ne == p.Value) return h; CloseHandle(h); return IntPtr.Zero; }
    static void Fermer(Groupe g) { if (g?.Fenetre == IntPtr.Zero || g == null) return; int n = 0; foreach (var f in fenetres) if (g.Pids.Any(p => p.Key == f.Key)) { PostMessageW(f.Value.Key, 0x10, IntPtr.Zero, IntPtr.Zero); n++; } Dire(n > 0 ? "Demandé à " + g.Nom + "." : "Aucune fenêtre à fermer."); }
    static void Forcer(Groupe g) {
      if (g == null || g.Protege) return; if (confirme != g.Cle || Environment.TickCount - confirmeFin > 0) { confirme = g.Cle; confirmeFin = Environment.TickCount + 5000; return; } confirme = null; refuses = new List<KeyValuePair<uint, long>>(); int ok = 0;
      foreach (var p in g.Pids) { var h = Prendre(p, 1); if (h == IntPtr.Zero) { if (Marshal.GetLastWin32Error() == 5) refuses.Add(p); continue; } if (TerminateProcess(h, 1)) ok++; else refuses.Add(p); CloseHandle(h); enPause.Remove(p.Key); }
      if (refuses.Count == 0) { refuses = null; Dire(g.Nom + " est arrêté."); } else Dire(g.Nom + " : Windows demande un administrateur.");
    }
    static void EnAdmin() { var l = refuses; refuses = null; if (l == null) return; ShellExecuteW(F, "runas", Path.Combine(Environment.SystemDirectory, "taskkill.exe"), "/F " + string.Join(" ", l.Select(p => "/PID " + p.Key)), null, 0); }
    static bool Pausable(Groupe g) => g != null && !g.Protege && !g.Image.Equals("explorer.exe", StringComparison.OrdinalIgnoreCase) && !g.Image.Equals("Limpide.exe", StringComparison.OrdinalIgnoreCase);
    static void Pauser(Groupe g) {
      if (!Pausable(g)) return; bool rend = EnPause(g); int n = 0; foreach (var p in g.Pids) { if (rend != enPause.ContainsKey(p.Key)) continue; var h = Prendre(p, 0x800); if (h == IntPtr.Zero) continue; if ((rend ? NtResumeProcess(h) : NtSuspendProcess(h)) >= 0) { n++; if (rend) enPause.Remove(p.Key); else enPause[p.Key] = p.Value; } CloseHandle(h); }
      Dire(n == 0 ? "Windows a refusé." : rend ? g.Nom + " reprend." : g.Nom + " est en pause : il ne travaille plus, et reprendra où il en était.");
    }
    /// <summary>Rien ne doit rester figé si ce programme s'arrête.</summary>
    public static void Liberer() { foreach (var p in enPause.ToList()) { var h = Prendre(p, 0x800); if (h != IntPtr.Zero) { NtResumeProcess(h); CloseHandle(h); } } enPause.Clear(); }

    // ---- La fenêtre ----
    static IntPtr F, graphe, crochet; static readonly Fonction laFonction = Recevoir; static readonly Crochet leCrochet = Touche; static double k = 1; static bool seule, montre, suivie, raccourci; static int largeur, hauteur; static IntPtr dessin, feuille; static IntPtr[] polices = new IntPtr[4];
    static string filtre = "", choisi; static int tri = 1, defile, souris = -1, contenu, appui; static long debut; static List<Groupe> vues = new List<Groupe>(); static readonly ManualResetEvent cachee = new ManualResetEvent(true);
    class Zone { public R4 R; public Action A; public int N; } static readonly List<Zone> zones = new List<Zone>(); static R4 liste;
    static int X(double v) => (int)Math.Round(v * k);

    /// <summary>Dans le gardien : prêt, invisible, et sans rien faire tant qu'on ne l'appelle pas.</summary>
    public static void Garder(bool touche, string teintes) { if (IntPtr.Size != 8) return; var t = new Thread(() => { try { Boucle(touche, teintes, false); } catch (Exception e) { Noter(e); } }, 1 << 19) { IsBackground = true, Priority = ThreadPriority.Highest, Name = "tâches" }; t.SetApartmentState(ApartmentState.STA); t.Start(); }
    /// <summary>Limpide s'est arrêté pendant qu'on regarde la fenêtre : elle reste là jusqu'à ce qu'on la ferme.</summary>
    public static void Attendre() { if (F != IntPtr.Zero) PostMessageW(F, REGLER, IntPtr.Zero, IntPtr.Zero); cachee.WaitOne(); Liberer(); }
    /// <summary>Taches.exe, ou Limpide sans son bureau.</summary>
    public static int Seule(string teintes) {
      if (IntPtr.Size != 8) { ShellExecuteW(IntPtr.Zero, null, "taskmgr.exe", null, null, 1); return 0; } var w = FindWindowW(CLASSE, null); if (w != IntPtr.Zero) { AllowSetForegroundWindow(-1); PostMessageW(w, OUVRIR, IntPtr.Zero, IntPtr.Zero); return 0; }
      Boucle(false, teintes, true); Liberer(); return 0;
    }
    static void Noter(Exception e) { try { File.AppendAllText(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Limpide", "taches-erreur.txt"), DateTime.Now + " " + e + "\r\n"); } catch { } }

    static void Boucle(bool touche, string teintes, bool seul) {
      seule = seul; if (!string.IsNullOrEmpty(teintes)) try { c = Lire(teintes); } catch { }
      SetPriorityClass(GetCurrentProcess(), 0x80); var fr = new FREIN { Version = 1, Masque = 1 }; try { SetProcessInformation(GetCurrentProcess(), 4, ref fr, 12); } catch { }       // passe avant les autres, et jamais ralenti pour économiser
      var gp = new GDIP { v = 1 }; GdiplusStartup(out _, ref gp, IntPtr.Zero); var ici = GetModuleHandleW(null);
      var cl = new CLASSEF { taille = (uint)Marshal.SizeOf(typeof(CLASSEF)), f = laFonction, inst = ici, curseur = LoadCursorW(IntPtr.Zero, (IntPtr)32512), nom = CLASSE }; PrivateExtractIconsW(typeof(Taches).Assembly.Location, 0, 32, 32, out cl.icone, out _, 1, 0); RegisterClassExW(ref cl);
      try { ImmDisableIME(0); } catch { }       // la saisie des langues d'Asie passe par un service que le PC saturé fait attendre ; chercher un programme n'en a pas besoin
      F = CreateWindowExW(0x40008, CLASSE, "Tâches", 0x800E0000, 0, 0, 780, 560, IntPtr.Zero, IntPtr.Zero, ici, IntPtr.Zero); if (F == IntPtr.Zero) return;       // au premier plan, avec sa place dans le Dock
      if (Environment.OSVersion.Version.Build >= 22000) { int v = 2; try { DwmSetWindowAttribute(F, 33, ref v, 4); } catch { } }
      if (touche) Raccourci(true); if (seul) { Montrer(); if (string.IsNullOrEmpty(teintes)) new Thread(() => { try { c = Lire(TeintesGardees()); PostMessageW(F, REDESSINER, IntPtr.Zero, IntPtr.Zero); } catch (Exception e) { Noter(e); } }) { IsBackground = true }.Start(); } else SetTimer(F, (IntPtr)2, 4000, IntPtr.Zero);
      while (GetMessageW(out var m, IntPtr.Zero, 0, 0) > 0) { TranslateMessage(ref m); DispatchMessageW(ref m); }
    }
    /// <summary>Tout a déjà servi une fois, et reste en mémoire même quand elle est pleine : c'est ce qui lui permet de s'ouvrir quand le PC rame.</summary>
    /// <summary>Windows dessine chaque lettre une première fois dans un programme à lui, que le PC saturé fait attendre des secondes. On lui demande donc toutes les lettres d'avance.</summary>
    static void Lettres() {
      var t = new System.Text.StringBuilder(); for (int i = 33; i < 384; i++) if (i < 127 || i > 160) t.Append((char)i); t.Append("…–—‘’“”•€™▏"); var s = t.ToString();
      for (int p = 0; p < 4; p++) for (int i = 0; i < s.Length; i += 12) Ecrire(s.Substring(i, Math.Min(12, s.Length - i)), new R4(0, 0, largeur, X(40)), Texte, p);
    }
    static void Echauffer() {
      // montrée une première fois sans que rien ne se voie : ce que Windows prépare à la première apparition est fait, et plus personne à attendre ensuite
      int voile = 1; try { if (DwmSetWindowAttribute(F, 13, ref voile, 4) == 0) { Placer(true); UpdateWindow(F); ShowWindow(F, 0); } voile = 0; DwmSetWindowAttribute(F, 13, ref voile, 4); } catch (Exception e) { Noter(e); }
      Suivre("préparée"); Preparer(); Mesurer(); Placer(false); Trier(true); Diagnostic(Tous, 0, 0, out _); Lettres(); Suivre("lettres prêtes"); var d = GetDC(F); Peindre(d); ReleaseDC(F, d); avantQuand = 0; avant.Clear();
      GC.Collect(); SetProcessWorkingSetSizeEx(GetCurrentProcess(), (IntPtr)(-1), (IntPtr)(-1), 0); SetProcessWorkingSetSizeEx(GetCurrentProcess(), (IntPtr)(16 << 20), (IntPtr)(64 << 20), 1 | 8); Mesurer(); d = GetDC(F); Peindre(d); ReleaseDC(F, d); avantQuand = 0; avant.Clear();       // on rend ce qui n'a servi qu'au démarrage, puis on garde le nécessaire
    }
    // ---- Ctrl + Maj + Échap ----
    // Windows le garde pour lui : on le prend juste avant, dans un fil à part qui passe devant tout. Trop lent à répondre, Windows nous saute puis nous oublie sans le dire :
    // un second chemin, qui ne se perd jamais, remarque le Ctrl ou le Maj que le premier n'a pas vu, et le remet en place avant que le doigt arrive sur Échap. Il est aussi remis de lui-même de temps en temps.
    [DllImport("user32.dll", SetLastError = true)] static extern bool RegisterRawInputDevices(ref SOURCE s, uint n, uint taille); [DllImport("user32.dll")] static extern int GetRawInputData(IntPtr h, uint quoi, IntPtr ou, ref uint n, uint entete); [DllImport("user32.dll")] static extern bool PostThreadMessageW(uint t, uint m, IntPtr w, IntPtr l); [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [StructLayout(LayoutKind.Sequential)] struct SOURCE { public ushort page, usage; public uint drapeaux; public IntPtr h; }
    static int vuCtrl, vuMaj, remis; static uint filCrochet; static long prisA; static bool ctrl, maj; static readonly IntPtr brut = Marshal.AllocHGlobal(64);
    static void Raccourci(bool oui) {
      if (oui == raccourci) return; raccourci = oui; for (int i = 1; i < 6; i++) UnregisterHotKey(F, i); var s = new SOURCE { page = 1, usage = 6, drapeaux = oui ? 0x100u : 1u, h = oui ? F : IntPtr.Zero }; if (!oui) { RegisterRawInputDevices(ref s, 1, (uint)Marshal.SizeOf(s)); if (filCrochet != 0) PostThreadMessageW(filCrochet, 0x12, IntPtr.Zero, IntPtr.Zero); filCrochet = 0; return; }
      if (RegisterHotKey(F, 1, 0x4006, 0x1B)) { Suivre("raccourci libre, pris"); return; } for (uint i = 0; i < 4; i++) RegisterHotKey(F, (int)i + 2, 0x4000 | i << 1, 0xE8);       // cette touche n'existe sur aucun clavier : elle nous donne le droit de passer devant, même si Ctrl et Maj sont déjà relâchées
      bool br = RegisterRawInputDevices(ref s, 1, (uint)Marshal.SizeOf(s)); Suivre("second chemin : " + br + " " + Marshal.GetLastWin32Error()); using (var pret = new ManualResetEvent(false)) { var t = new Thread(() => Guetter(pret), 1 << 18) { IsBackground = true, Priority = ThreadPriority.Highest, Name = "raccourci" }; t.Start(); pret.WaitOne(2000); }       // on sait alors qui arrêter, même si on coupe aussitôt
    }
    static void Guetter(ManualResetEvent pret) {
      SetThreadPriority(GetCurrentThread(), 15); filCrochet = GetCurrentThreadId(); var ici = GetModuleHandleW(null); crochet = SetWindowsHookExW(13, leCrochet, ici, 0); Suivre("crochet : " + (crochet != IntPtr.Zero) + " " + Marshal.GetLastWin32Error()); try { pret.Set(); } catch (ObjectDisposedException) { }
      SetTimer(IntPtr.Zero, IntPtr.Zero, 10000, IntPtr.Zero); while (GetMessageW(out var m, IntPtr.Zero, 0, 0) > 0) if (m.m == REMETTRE || m.m == 0x113) { UnhookWindowsHookEx(crochet); crochet = SetWindowsHookExW(13, leCrochet, ici, 0); } UnhookWindowsHookEx(crochet); crochet = IntPtr.Zero;
    }
    static IntPtr Touche(int n, IntPtr w, IntPtr l) {
      if (n == 0) { int z = Marshal.ReadInt32(l); if (z == 0x11 || z == 0xA2 || z == 0xA3) vuCtrl = Environment.TickCount; else if (z == 0x10 || z == 0xA0 || z == 0xA1) vuMaj = Environment.TickCount; if (essai && (z == 0x1B || z == 0x11 || z == 0xA2 || z == 0x10 || z == 0xA0)) Suivre("crochet, touche " + z.ToString("X") + " " + ((int)w).ToString("X") + " ctrl " + GetAsyncKeyState(0x11) + " maj " + GetAsyncKeyState(0x10)); }
      if (n == 0 && Marshal.ReadInt32(l) == 0x1B && ((int)w == 0x100 || (int)w == 0x104) && GetAsyncKeyState(0x11) < 0 && GetAsyncKeyState(0x10) < 0 && GetAsyncKeyState(0x12) >= 0) { Appeler(); return (IntPtr)1; }
      return CallNextHookEx(crochet, n, w, l);
    }
    static readonly bool essai = Environment.GetEnvironmentVariable("LIMPIDE_ESSAI") != null; static System.Text.StringBuilder suivi;
    /// <summary>Pour les essais seulement : qui a reçu quoi, et quand.</summary>
    static void Suivre(string t) {
      if (!essai) return; lock (laFonction) { if (suivi == null) { suivi = new System.Text.StringBuilder(); new Thread(() => { while (true) { Thread.Sleep(700); string x; lock (laFonction) { x = suivi.ToString(); suivi.Clear(); } if (x != "") try { File.AppendAllText(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Limpide", "taches-suivi.txt"), x); } catch { } } }) { IsBackground = true }.Start(); } suivi.Append(DateTime.Now.ToString("HH:mm:ss.fff ")).Append(t).Append("\r\n"); }
    }
    static void Appeler() { Suivre("appelé"); prisA = System.Diagnostics.Stopwatch.GetTimestamp(); if (debut == 0) debut = prisA; PostMessageW(F, OUVRIR, IntPtr.Zero, IntPtr.Zero); keybd_event(0xE8, 0, 0, UIntPtr.Zero); keybd_event(0xE8, 0, 2, UIntPtr.Zero); }
    static void Brut(IntPtr h) {
      uint n = 64; if (GetRawInputData(h, 0x10000003, brut, ref n, 24) < 32 || Marshal.ReadInt32(brut) != 1) return; bool bas = (Marshal.ReadInt16(brut, 26) & 1) == 0; int v = Marshal.ReadInt16(brut, 30) & 0xFF; if (essai && v != 0xE8) Suivre("brut, touche " + v.ToString("X") + (bas ? " bas" : " haut") + " " + ctrl + maj); if (v == 0x11 || v == 0xA2 || v == 0xA3) ctrl = bas; else if (v == 0x10 || v == 0xA0 || v == 0xA1) maj = bas; if (!bas || v == 0xE8) return;
      int ici = Environment.TickCount; bool c1 = v == 0x11 || v == 0xA2 || v == 0xA3, m1 = v == 0x10 || v == 0xA0 || v == 0xA1;
      if ((c1 && ici - vuCtrl > 400 || m1 && ici - vuMaj > 400) && ici - remis > 300) { remis = ici; Suivre("crochet perdu, remis"); PostThreadMessageW(filCrochet, REMETTRE, IntPtr.Zero, IntPtr.Zero); }
      if (v == 0x1B && ctrl && maj && GetAsyncKeyState(0x12) >= 0 && System.Diagnostics.Stopwatch.GetTimestamp() - prisA > 2 * System.Diagnostics.Stopwatch.Frequency) { lock (aLire) trace = (trace ?? "") + "raccourci : par le second chemin\r\n"; PostThreadMessageW(filCrochet, REMETTRE, IntPtr.Zero, IntPtr.Zero); Appeler(); }
    }
    /// <summary>Le code de l'ouverture est prêt d'avance : rien à préparer ni à lire sur le disque le jour où tout rame.</summary>
    static void Preparer() {
      var b = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly; var noms = new HashSet<string> { "Touche", "Appeler", "Brut", "Montrer", "Cacher", "Traiter", "Demander", "Forcer", "Bouger", "Refaire", "Clavier" };
      foreach (var m in typeof(Taches).GetMethods(b)) try { if ((m.Attributes & System.Reflection.MethodAttributes.PinvokeImpl) != 0) Marshal.Prelink(m); else if (noms.Contains(m.Name)) System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(m.MethodHandle); } catch { }
    }
    static void Placer(bool montrer) {
      GetCursorPos(out var p); var m = MonitorFromPoint(p, 2); var e = new ECRAN { taille = Marshal.SizeOf(typeof(ECRAN)) }; GetMonitorInfoW(m, ref e); double av = k; k = GetDpiForMonitor(m, 0, out var x, out _) == 0 ? x / 96.0 : 1; if (av != k || polices[0] == IntPtr.Zero) Polices();
      int l = Math.Min(X(780), e.travail.L - X(20)), h = Math.Min(X(560), e.travail.T - X(20)); SetWindowPos(F, (IntPtr)(-1), e.travail.G + (e.travail.L - l) / 2, e.travail.H + (e.travail.T - h) / 2, l, h, montrer ? 0x50u : 0x10u); Taille();       // sans prendre le clavier : ça peut attendre un programme figé, et la fenêtre resterait blanche
    }
    static void Polices() { int i = 0; foreach (var x in new[] { (13.5, 400), (13.5, 600), (12.0, 400), (20.0, 600) }) { if (polices[i] != IntPtr.Zero) DeleteObject(polices[i]); polices[i++] = CreateFontW(-X(x.Item1), 0, 0, 0, x.Item2, 0, 0, 0, 1, 0, 0, 5, 0, "Segoe UI"); } }
    static void Taille() {
      GetClientRect(F, out var r); if (r.L <= 0 || r.T <= 0 || r.L == largeur && r.T == hauteur && dessin != IntPtr.Zero) return; largeur = r.L; hauteur = r.T; var d = GetDC(F); if (dessin == IntPtr.Zero) dessin = CreateCompatibleDC(d); var f = CreateCompatibleBitmap(d, largeur, hauteur); SelectObject(dessin, f); if (feuille != IntPtr.Zero) DeleteObject(feuille); feuille = f; ReleaseDC(F, d);
      if (Environment.OSVersion.Version.Build < 22000) SetWindowRgn(F, CreateRoundRectRgn(0, 0, largeur + 1, hauteur + 1, X(20), X(20)), true);
    }
    static void Montrer() {
      if (debut == 0) debut = System.Diagnostics.Stopwatch.GetTimestamp(); if (montre && IsWindowVisible(F)) { ShowWindow(F, 9); SetForegroundWindow(F); debut = 0; return; } montre = true; cachee.Reset(); KillTimer(F, (IntPtr)2); filtre = ""; choisi = null; demarrages = null; defile = 0; dit = null; confirme = null; refuses = null;
      if (avantQuand != 0 && System.Diagnostics.Stopwatch.GetTimestamp() - avantQuand > 8 * System.Diagnostics.Stopwatch.Frequency) { avantQuand = 0; avant.Clear(); } Mesurer(); Trier(true); Suivre("mesuré"); Placer(true); ShowWindow(F, 8); Suivre("affichée"); InvalidateRect(F, IntPtr.Zero, false); UpdateWindow(F); Suivre("dessinée"); SetForegroundWindow(F); demandes2 = 0; SetTimer(F, (IntPtr)4, 120, IntPtr.Zero); Demander();       // dessinée d'abord : prendre le clavier peut attendre un programme figé SetTimer(F, (IntPtr)1, 300, IntPtr.Zero);       // un premier relevé tout de suite, puis un par seconde
    }
    static int demandes2; static readonly char[] nomClasse = new char[32];
    /// <summary>PC saturé, Windows refuse parfois de nous donner le clavier : on le redemande, trois secondes au plus, et plus du tout dès qu'on l'a eu.</summary>
    static void Clavier() {
      if (!montre || GetForegroundWindow() == F || ++demandes2 > 16) { Suivre("clavier : " + (GetForegroundWindow() == F) + " après " + demandes2); KillTimer(F, (IntPtr)4); return; }
      if (demandes2 % 2 == 1) { keybd_event(0xE8, 0, 0, UIntPtr.Zero); keybd_event(0xE8, 0, 2, UIntPtr.Zero); } else SwitchToThisWindow(F, true); if (demandes2 == 1) SetTimer(F, (IntPtr)4, 200, IntPtr.Zero);
    }
    static void Cacher() { if (seule) { PostQuitMessage(0); return; } KillTimer(F, (IntPtr)1); ShowWindow(F, 0); montre = false; cachee.Set(); }

    static double Valeur(Groupe g) => tri == 1 ? g.Cpu : tri == 2 ? g.Memoire : tri == 3 ? g.Echange : 0;
    /// <summary>La liste ne bouge pas sous la souris : on ne veut pas arrêter le mauvais programme.</summary>
    static void Trier(bool vraiment) {
      if (!vraiment && souris >= 0) { var r = new Dictionary<string, int>(); for (int i = 0; i < vues.Count; i++) r[vues[i].Cle] = i; vues = Filtrer().OrderBy(g => r.TryGetValue(g.Cle, out var i) ? i : int.MaxValue).ToList(); return; }
      var l = Filtrer(); vues = (tri == 0 ? l.OrderBy(g => g.Nom, StringComparer.CurrentCultureIgnoreCase) : l.OrderByDescending(g => g.Avis?.Points ?? 0).ThenByDescending(g => g.Fige).ThenByDescending(g => Math.Round(Valeur(g), 3)).ThenByDescending(g => g.Memoire)).ToList(); if (filtre != "" && vues.Count > 0 && !vues.Any(g => g.Cle == choisi)) choisi = vues[0].Cle;
    }
    static IEnumerable<Groupe> Filtrer() => filtre == "" ? Tous : Tous.Where(g => g.Nom.IndexOf(filtre, StringComparison.CurrentCultureIgnoreCase) >= 0 || g.Image.IndexOf(filtre, StringComparison.OrdinalIgnoreCase) >= 0 || g.Avis?.Louche == true && filtre.StartsWith("susp", StringComparison.OrdinalIgnoreCase));
    static Groupe Choisi => Tous.FirstOrDefault(g => g.Cle == choisi);

    // ---- Dessiner ----
    static IntPtr Chemin(R4 r, double a) { GdipCreatePath(0, out var p); float d = Math.Max(1, Math.Min((float)(a * 2 * k), Math.Min(r.L, r.T))), x = r.G, y = r.H, l = r.L - 1, h = r.T - 1; GdipAddPathArc(p, x, y, d, d, 180, 90); GdipAddPathArc(p, x + l - d, y, d, d, 270, 90); GdipAddPathArc(p, x + l - d, y + h - d, d, d, 0, 90); GdipAddPathArc(p, x, y + h - d, d, d, 90, 90); GdipClosePathFigure(p); return p; }
    static void Pave(R4 r, double a, uint haut, uint bas, uint bord = 0) {
      if (r.L < 2 || r.T < 2) return; var p = Chemin(r, a); IntPtr b; if (haut == bas) GdipCreateSolidFill(haut, out b); else { var u = new P2 { X = r.G, Y = r.H - 1 }; var v = new P2 { X = r.G, Y = r.B + 1 }; GdipCreateLineBrushI(ref u, ref v, haut, bas, 3, out b); } GdipFillPath(graphe, b, p); GdipDeleteBrush(b);
      if (bord != 0) { GdipCreatePen1(bord, 1, 2, out var s); GdipDrawPath(graphe, s, p); GdipDeletePen(s); } GdipDeletePath(p);
    }
    static void Ecrire(string t, R4 r, uint coul, int police = 0, uint f = 0) { SelectObject(dessin, polices[police]); SetTextColor(dessin, (coul & 0xFF) << 16 | coul & 0xFF00 | coul >> 16 & 0xFF); long av = essai ? System.Diagnostics.Stopwatch.GetTimestamp() : 0; DrawTextW(dessin, t, -1, ref r, f | 0x8824); if (essai && System.Diagnostics.Stopwatch.GetTimestamp() - av > System.Diagnostics.Stopwatch.Frequency / 5) Suivre("texte lent : " + t + ", police " + police); }       // une ligne, centrée en hauteur, coupée par …
    /// <summary>Une touche en relief, comme dans le reste de Limpide.</summary>
    static R4 Touche(R4 r, bool choisie, bool active, Action a) {
      int i = choisie ? 14 : 8, n = zones.Count + 1; bool sur = active && souris == -1 && SourisDans(r), bas = sur && appui == n; if (a != null && active) zones.Add(new Zone { R = r, A = a, N = n });
      int e = X(3); Pave(r, 6, c[i], c[i + 1]); var h = new R4(r.G + 1, r.H + (bas ? X(2) : 1), r.D - 1, r.B - (bas ? 1 : e)); Pave(h, 5.5, c[i + 2], c[i + 3], c[i + 4]); if (sur) Pave(h, 5.5, Voile(Accent, .16), Voile(Accent, .06), Accent); return h;
    }
    static P2 pos; static bool SourisDans(R4 r) => suivie && r.Dans(pos.X, pos.Y);
    static void Bouton(R4 r, string t, bool choisie, bool active, Action a) { var h = Touche(r, choisie, active, a); Ecrire(t, h, active ? c[choisie ? 19 : 13] : Voile(Gris, 1), 1, 1); }
    static void Trait(uint coul, double e, params double[] v) { GdipCreatePen1(coul, (float)(e * k), 2, out var p); for (int i = 0; i + 3 < v.Length; i += 4) GdipDrawLine(graphe, p, (float)v[i], (float)v[i + 1], (float)v[i + 2], (float)v[i + 3]); GdipDeletePen(p); }
    static void Jauge(R4 r, string nom, double v, string dit) { Pave(r, 9, c[5], c[5], c[7]); Ecrire(nom, new R4(r.G + X(14), r.H + X(6), r.D, r.H + X(28)), Gris, 2); Ecrire(dit, new R4(r.G, r.H + X(6), r.D - X(14), r.H + X(28)), Texte, 1, 2); var j = new R4(r.G + X(14), r.B - X(16), r.D - X(14), r.B - X(10)); Pave(j, 3, c[6], c[6]); j.D = j.G + (int)(j.L * Math.Max(.01, Math.Min(1, v))); var q = v > .88 ? ROUGE : Accent; Pave(j, 3, q, q); }

    static void Peindre(IntPtr dc) {
      if (dessin == IntPtr.Zero) return; zones.Clear(); GdipCreateFromHDC(dessin, out graphe); GdipSetSmoothingMode(graphe, 4); SetBkMode(dessin, 1); int m = X(16), dr = largeur - m;
      Pave(new R4(-X(20), -X(20), largeur + X(20), hauteur + X(20)), 0, c[4], c[4]);
      for (int i = 0; i < 2; i++) { int j = i; var r = new R4(m + i * X(32), X(13), m + i * X(32) + X(27), X(39)); var h = Touche(r, false, true, () => { if (j == 0) Cacher(); else ShowWindow(F, 6); }); double x = (h.G + h.D) / 2.0, y = (h.H + h.B) / 2.0, q = 3.6 * k; if (i == 0) Trait(c[13], 1.5, x - q, y - q, x + q, y + q, x - q, y + q, x + q, y - q); else Trait(c[13], 1.5, x - q, y, x + q, y); }
      Ecrire("Tâches", new R4(m + X(78), X(10), m + X(240), X(42)), Texte, 1); var ch = new R4(dr - X(230), X(11), dr, X(41)); Pave(ch, 8, c[6], c[6], c[7]); Ecrire(filtre == "" ? "Écris un nom pour chercher" : filtre + "▏", new R4(ch.G + X(12), ch.H, ch.D - X(10), ch.B), filtre == "" ? Gris : Texte);
      int y0 = X(54), lj = (dr - m - X(12)) / 2; Jauge(new R4(m, y0, m + lj, y0 + X(54)), "Processeur", Cpu, Pct(Cpu)); Jauge(new R4(dr - lj, y0, dr, y0 + X(54)), "Mémoire", Ram, Poids((long)(ramTotale * Ram)) + " sur " + Poids((long)ramTotale));
      var diag = Diagnostic(Tous, Cpu, Ram, out var qui); if (Choisi is var lui && lui?.Avis?.Louche == true && lui != qui) { qui = lui; diag = (lui.Avis.Suspect ? "Suspect : " : "À vérifier : ") + lui.Nom + " " + lui.Avis.Pourquoi + "."; } int y1 = y0 + X(62); Ecrire(diag, new R4(m + X(2), y1, qui != null && qui.Cle != choisi ? dr - X(94) : dr, y1 + X(28)), qui?.Avis?.Suspect == true ? ROUGE : qui != null ? Texte : Gris, qui != null ? 1 : 0); if (qui != null && qui.Cle != choisi) { var v = qui; Bouton(new R4(dr - X(84), y1 + X(1), dr, y1 + X(27)), "Choisir", false, true, () => { choisi = v.Cle; filtre = ""; Trier(true); int n = vues.FindIndex(g => g.Cle == v.Cle); defile = Math.Max(0, n * X(38) - X(38)); }); }
      int y2 = y1 + X(32), c3 = dr - X(8), c2 = c3 - X(126), c1 = c2 - X(104), c0 = c1 - X(104); string[] tt = { "Nom", "Processeur", "Mémoire", "Lecture, écriture" }; var tr = new[] { new R4(m + X(12), y2, c0, y2 + X(26)), new R4(c0, y2, c1, y2 + X(26)), new R4(c1, y2, c2, y2 + X(26)), new R4(c2, y2, c3, y2 + X(26)) };
      for (int i = 0; i < 4; i++) { int j = i; if (tri == i) { double fx = i == 0 ? tr[i].G + X(38) : tr[i].G + X(i == 3 ? 12 : 22), fy = y2 + X(13); Trait(Texte, 1.4, fx - 3 * k, fy - 1.5 * k, fx, fy + 1.5 * k, fx, fy + 1.5 * k, fx + 3 * k, fy - 1.5 * k); } Ecrire(tt[i], tr[i], tri == i || SourisDans(tr[i]) ? Texte : Gris, 2, i == 0 ? 0u : 2u); zones.Add(new Zone { R = tr[i], N = zones.Count + 1, A = () => { tri = j; defile = 0; Trier(true); } }); }
      int pied = hauteur - X(58), lh = X(38); liste = new R4(m, y2 + X(28), dr, pied); Pave(liste, 10, c[5], c[5], c[7]); contenu = vues.Count * lh; defile = Math.Max(0, Math.Min(defile, contenu - liste.T + X(4))); IntersectClipRect(dessin, liste.G, liste.H + X(2), liste.D, liste.B - X(2)); GdipDeleteGraphics(graphe); GdipCreateFromHDC(dessin, out graphe); GdipSetSmoothingMode(graphe, 4);
      for (int i = defile / lh; i < vues.Count; i++) {
        int y = liste.H + X(2) + i * lh - defile; if (y > liste.B) break; var g = vues[i]; var r = new R4(liste.G + X(4), y + 1, liste.D - X(4), y + lh - 1); bool ici = g.Cle == choisi; if (ici) Pave(r, 7, Voile(Accent, .2), Voile(Accent, .2), Voile(Accent, .7)); else if (souris == i) Pave(r, 7, Voile(Texte, .07), Voile(Texte, .07));
        Connu v; lock (connus) connus.TryGetValue(g.Cle, out v); int ic = X(24), yi = y + (lh - ic) / 2; if (v != null && v.Icone != IntPtr.Zero) DrawIconEx(dessin, r.G + X(9), yi, v.Icone, ic, ic, 0, IntPtr.Zero, 3); else { var b = new R4(r.G + X(9), yi, r.G + X(9) + ic, yi + ic); Pave(b, 6, c[6], c[6], c[7]); Ecrire(g.Nom.Substring(0, 1).ToUpperInvariant(), b, Gris, 2, 1); }
        var et = g.Avis?.Louche == true ? g.Avis.Suspect ? "Suspect" : "À vérifier" : g.Fige ? "Ne répond pas" : EnPause(g) ? "En pause" : g.Protege ? "Windows" : g.Pids.Count > 1 ? g.Pids.Count + " programmes" : ""; int fin = c0 + X(20) - (et == "" ? 0 : X(108)); Ecrire(g.Nom, new R4(r.G + X(44), y, fin, y + lh), Texte, g.Fenetre != IntPtr.Zero ? 1 : 0); if (et != "") Ecrire(et, new R4(fin + X(4), y, c0 + X(20), y + lh), g.Fige || g.Avis?.Suspect == true ? ROUGE : g.Avis?.Louche == true ? Accent : Gris, 2, 2);
        void Case(int a, int b, double f, string t) { if (f > .02) Pave(new R4(a + X(30), y + X(5), b + X(6), y + lh - X(5)), 6, Voile(f > .5 ? ROUGE : Accent, .1 + f * .35), Voile(f > .5 ? ROUGE : Accent, .1 + f * .35)); Ecrire(t, new R4(a, y, b, y + lh), t == "0 %" || t == "" ? Gris : Texte, 0, 2); }
        Case(c0, c1, Math.Min(1, g.Cpu * 1.6), Pct(g.Cpu)); Case(c1, c2, ramTotale == 0 ? 0 : Math.Min(1, g.Memoire / (double)ramTotale * 2), Poids(g.Memoire)); Case(c2, c3, Math.Min(.5, g.Echange / 2e8), g.Echange < 1024 ? "" : Poids(g.Echange) + "/s");
      }
      if (vues.Count == 0) Ecrire(IntPtr.Size == 8 ? "Rien à ce nom." : "", liste, Gris, 0, 1); if (contenu > liste.T) { int t = Math.Max(X(30), (int)((long)liste.T * liste.T / contenu)), y = liste.H + X(4) + (int)((long)(liste.T - t - X(8)) * defile / Math.Max(1, contenu - liste.T + X(4))); Pave(new R4(liste.D - X(6), y, liste.D - X(3), y + t), 1.5, Voile(Gris, .6), Voile(Gris, .6)); }
      SelectClipRgn(dessin, IntPtr.Zero); GdipDeleteGraphics(graphe); GdipCreateFromHDC(dessin, out graphe); GdipSetSmoothingMode(graphe, 4);
      var s = Choisi; int yb = hauteur - X(46), hb = X(34), x2 = dr; bool louche = s?.Avis?.Louche == true, sur2 = s != null && confirme == (louche ? "x" : "") + s.Cle; if (sur2 && Environment.TickCount - confirmeFin > 0) { confirme = null; sur2 = false; }
      void Poser(string t, int l, bool ch2, bool act, Action a) { Bouton(new R4(x2 - X(l), yb, x2, yb + hb), t, ch2, act, a); x2 -= X(l + 8); }
      if (louche) { Poser(sur2 ? "Oui, supprimer" : "Supprimer", 148, sur2, occupe == null && Suspects.Supprimable(s.Exe), () => Supprimer(Choisi)); Poser("Vérifier", 104, false, occupe == null, () => Verifier(Choisi)); Poser("Confiance", 104, false, occupe == null, () => Croire(Choisi)); }
      else if (refuses != null) Poser("En administrateur", 168, true, true, EnAdmin); else Poser(sur2 ? "Oui, forcer" : "Forcer à quitter", 148, sur2, s != null && !s.Protege, () => Forcer(Choisi));
      if (!louche) { Poser(s != null && EnPause(s) ? "Reprendre" : "Pause", 104, false, Pausable(s), () => Pauser(Choisi)); Poser("Fermer", 90, false, s != null && !s.Protege && s.Fenetre != IntPtr.Zero && !s.Fige, () => Fermer(Choisi)); } if (dit != null && Environment.TickCount - ditFin > 0) dit = null;
      Ecrire(sur2 ? louche ? "Il ira dans la Corbeille." : "Ce qui n'est pas enregistré sera perdu." : occupe ?? dit ?? (s == null ? "Choisis un programme." : s.Protege ? "Windows en a besoin : on n'y touche pas." : s.Nom), new R4(m + X(2), yb, x2 - X(6), yb + hb), dit != null || sur2 ? Texte : Gris, 0);
      GdipDeleteGraphics(graphe); graphe = IntPtr.Zero; BitBlt(dc, 0, 0, largeur, hauteur, dessin, 0, 0, 0xCC0020);
    }

    static IntPtr Recevoir(IntPtr h, uint m, IntPtr w, IntPtr l) { try { if (!essai) return Traiter(h, m, w, l); int av = Environment.TickCount; var r = Traiter(h, m, w, l); if (Environment.TickCount - av > 200) Suivre("message lent : " + m.ToString("X") + ", " + (Environment.TickCount - av) + " ms"); return r; } catch (Exception e) { Noter(e); return DefWindowProcW(h, m, w, l); } }
    static void Refaire() => InvalidateRect(F, IntPtr.Zero, false);
    static void Bouger(int d) { if (vues.Count == 0) return; int i = vues.FindIndex(g => g.Cle == choisi); i = i < 0 ? 0 : Math.Max(0, Math.Min(vues.Count - 1, i + d)); choisi = vues[i].Cle; int y = i * X(38); if (y < defile) defile = y; else if (y + X(38) > defile + liste.T) defile = y + X(42) - liste.T; Refaire(); }
    static IntPtr Traiter(IntPtr h, uint m, IntPtr w, IntPtr l) {
      int x = (short)((long)l & 0xFFFF), y = (short)((long)l >> 16 & 0xFFFF);
      switch (m) {
        case 0x312: Montrer(); return IntPtr.Zero;
        case OUVRIR: Suivre("à ouvrir"); Montrer(); Suivre("montrée"); return IntPtr.Zero;
        case 0xFF: Brut(l); break;       // à rendre ensuite à Windows
        case REGLER: Raccourci(w != IntPtr.Zero); return IntPtr.Zero;
        case REDESSINER: if (montre) { foreach (var g in Tous) lock (connus) { if (connus.TryGetValue(g.Cle, out var v)) g.Nom = v.Nom; if (avis.TryGetValue(g.Cle, out g.Avis)) g.Nom = g.Image; } Trier(false); Refaire(); } return IntPtr.Zero;
        case 0x4A: var q = (COPIE)Marshal.PtrToStructure(l, typeof(COPIE)); if (q.n > 2 && q.n < 2000) { c = Lire(Marshal.PtrToStringUni(q.p, q.n / 2 - 1)); Refaire(); } return (IntPtr)1;
        case 0x113: if ((int)w == 4) { Clavier(); return IntPtr.Zero; } if ((int)w == 2) { KillTimer(h, w); if (!montre) Echauffer(); } else if ((int)w == 3) { GetCursorPos(out var p); GetWindowRect(h, out var r); if (!r.Dans(p.X, p.Y)) { KillTimer(h, w); suivie = false; souris = vieux = -1; Refaire(); } } else { SetTimer(h, w, 1000, IntPtr.Zero); Mesurer(); Trier(false); Demander(); Refaire(); } return IntPtr.Zero;
        case 0xF: { var d = BeginPaint(h, out var p); Peindre(d); EndPaint(h, ref p); if (debut != 0 && montre) { lock (aLire) { trace = (trace ?? "") + "ouvert en " + (System.Diagnostics.Stopwatch.GetTimestamp() - debut) * 1000 / System.Diagnostics.Stopwatch.Frequency + " ms\r\n"; Monitor.Pulse(aLire); } debut = 0; } return IntPtr.Zero; }
        case 0x14: return (IntPtr)1;
        case 0x83: if (w != IntPtr.Zero) return IntPtr.Zero; break;       // tout l'intérieur est à nous
        case 0x84: { var p = new P2 { X = x, Y = y }; ScreenToClient(h, ref p); int b = X(6); int v = p.Y < b ? 3 : p.Y >= hauteur - b ? 6 : 0, g = p.X < b ? 1 : p.X >= largeur - b ? 2 : 0; if (v + g > 0) return (IntPtr)(9 + v + g); foreach (var z in zones) if (z.R.Dans(p.X, p.Y)) return (IntPtr)1; return (IntPtr)(p.Y < X(50) ? 2 : 1); }
        case 0x24: Marshal.WriteInt32(l, 24, X(620)); Marshal.WriteInt32(l, 28, X(400)); return IntPtr.Zero;
        case 0x5: if ((int)w != 1) { Taille(); Refaire(); } return IntPtr.Zero;
        case 0x2E0: { k = ((long)w & 0xFFFF) / 96.0; Polices(); var r = (R4)Marshal.PtrToStructure(l, typeof(R4)); SetWindowPos(h, IntPtr.Zero, r.G, r.H, r.L, r.T, 0x14); return IntPtr.Zero; }
        case 0x200: { pos = new P2 { X = x, Y = y }; suivie = true; int s = liste.Dans(x, y) ? (y - liste.H - X(2) + defile) / X(38) : -1; souris = s < vues.Count ? s : -1; if (souris < 0 || souris != vieux) { vieux = souris; Refaire(); } SetTimer(h, (IntPtr)3, 250, IntPtr.Zero); return IntPtr.Zero; }
        case 0x201: SetForegroundWindow(h); pos = new P2 { X = x, Y = y }; suivie = true; appui = 0; foreach (var z in zones) if (z.R.Dans(x, y)) appui = z.N; if (appui == 0 && souris >= 0 && souris < vues.Count && liste.Dans(x, y)) { choisi = vues[souris].Cle; confirme = null; refuses = null; } Refaire(); return IntPtr.Zero;
        case 0x202: { var z = zones.FirstOrDefault(u => u.N == appui && u.R.Dans(x, y)); appui = 0; z?.A(); Refaire(); return IntPtr.Zero; }
        case 0x20A: defile -= (short)((long)w >> 16 & 0xFFFF) * X(38) * 3 / 120; Refaire(); return IntPtr.Zero;
        case 0x100: switch ((int)w) { case 0x26: Bouger(-1); break; case 0x28: Bouger(1); break; case 0x21: Bouger(-8); break; case 0x22: Bouger(8); break; case 0x2E: if (Choisi?.Avis?.Louche == true) Supprimer(Choisi); else Forcer(Choisi); Refaire(); break; case 0x1B: if (filtre != "") { filtre = ""; Trier(true); Refaire(); } else Cacher(); break; } return IntPtr.Zero;
        case 0x102: { char t = (char)(int)w; if (t == 8 && filtre != "") filtre = filtre.Substring(0, filtre.Length - 1); else if (t >= 32 && filtre.Length < 30) filtre += t; else return IntPtr.Zero; defile = 0; confirme = null; if (!vues.Any(g => g.Cle == choisi)) choisi = null; Trier(true); if (filtre != "") choisi = vues.FirstOrDefault()?.Cle; Refaire(); return IntPtr.Zero; }
        case 0x10: Cacher(); return IntPtr.Zero;
      }
      return DefWindowProcW(h, m, w, l);
    }
    static int vieux = -1;
  }
}
