using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Threading;

namespace Limpide {
  /// <summary>
  /// Espace pour l'aperçu, accents par appui long, coins de l'écran, Alt + glisser.
  /// L'écoute vit sur son propre fil : un ralentissement de l'interface ne retarde jamais la frappe. Rien n'est enregistré, et elle est coupée en plein écran.
  /// </summary>
  static class Gestes {
    delegate IntPtr Crochet(int n, IntPtr w, IntPtr l);
    [StructLayout(LayoutKind.Sequential)] struct TOUCHE { public uint vk, scan, drapeaux, temps; public UIntPtr extra; }
    [StructLayout(LayoutKind.Sequential)] struct SOURIS { public int x, y; public uint donnee, drapeaux, temps; public UIntPtr extra; }
    [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr h; public uint m; public IntPtr w, l; public uint t; public int x, y; }
    [StructLayout(LayoutKind.Sequential)] public struct FOCUS { public int cb, drapeaux; public IntPtr active, focus, capture, menu, deplace, curseur; public Natif.RECT rect; }
    [StructLayout(LayoutKind.Sequential)] struct ENTREE { public int type; public SAISIE s; }
    [StructLayout(LayoutKind.Explicit)] struct SAISIE { [FieldOffset(0)] public SOURIS souris; [FieldOffset(0)] public CLAVIER clavier; }
    [StructLayout(LayoutKind.Sequential)] struct CLAVIER { public ushort vk, scan; public uint drapeaux, temps; public UIntPtr extra; }
    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int id, Crochet f, IntPtr m, uint t);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int n, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern int GetMessage(out MSG m, IntPtr h, uint a, uint b);
    [DllImport("user32.dll")] static extern bool PeekMessage(out MSG m, IntPtr h, uint a, uint b, uint r);
    [DllImport("user32.dll")] static extern bool PostThreadMessage(uint t, uint m, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId(); [DllImport("kernel32.dll")] static extern IntPtr GetCurrentThread(); [DllImport("kernel32.dll")] static extern bool SetThreadPriority(IntPtr t, int p);       // sinon, quand le PC rame, chaque touche et chaque geste de la souris attendraient après nous
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string n);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int v);
    [DllImport("user32.dll")] static extern short GetKeyState(int v);
    [DllImport("user32.dll")] public static extern bool GetGUIThreadInfo(uint t, ref FOCUS f);
    [DllImport("user32.dll")] static extern uint SendInput(uint n, ENTREE[] e, int taille);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Natif.POINT p);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint q);

    static readonly UIntPtr Marque = (UIntPtr)0x4C494D50;      // nos propres touches, à ne pas réécouter
    static Thread fil; static uint numero; static volatile bool lettres, souris;
    static List<Moniteur> ecrans = new List<Moniteur>(); static readonly uint Nous = (uint)Process.GetCurrentProcess().Id;
    static Dispatcher Interface => Application.Current?.Dispatcher;
    static void Dire(Action a) => Interface?.BeginInvoke(new Action(() => { try { a(); } catch (Exception e) { Journal.Note("gestes", e); } }));
    public static bool Bas(int v) => GetAsyncKeyState(v) < 0;

    static string signature = "";
    /// <summary>Met l'écoute en accord avec les réglages. Appelé à chaque relevé des fenêtres : ne fait rien si rien n'a changé.</summary>
    public static void Regler() {
      var c = Config.I; bool actif = Programme.Dock != null && !Fenetres.PleinEcran; ecrans = Moniteurs.Tous();
      lettres = actif && (c.Apercu || c.Accents || c.NosFichiers); souris = actif && (c.AltGlisser || c.LesCoins.Any(x => x != "rien"));
      var s = lettres + "|" + souris; if (s == signature) return; signature = s;
      if (fil != null) { PostThreadMessage(numero, 0x12, IntPtr.Zero, IntPtr.Zero); fil.Join(1000); fil = null; }
      if (!lettres && !souris) return;
      using (var pret = new ManualResetEvent(false)) { bool k = lettres, m = souris; fil = new Thread(() => Ecouter(k, m, pret)) { IsBackground = true, Priority = ThreadPriority.AboveNormal, Name = "gestes" }; fil.Start(); pret.WaitOne(2000); }
    }
    static void Ecouter(bool k, bool m, ManualResetEvent pret) {
      Crochet a = Clavier, b = Souris; var ici = GetModuleHandle(null); numero = GetCurrentThreadId(); SetThreadPriority(GetCurrentThread(), 15); PeekMessage(out _, IntPtr.Zero, 0, 0, 0);
      majuscules = (GetKeyState(0x14) & 1) != 0; tenu = 0; prise = IntPtr.Zero; coin = -1;
      var h1 = k ? SetWindowsHookEx(13, a, ici, 0) : IntPtr.Zero; var h2 = m ? SetWindowsHookEx(14, b, ici, 0) : IntPtr.Zero;
      if (k && h1 == IntPtr.Zero || m && h2 == IntPtr.Zero) Journal.Note("gestes", new System.ComponentModel.Win32Exception());
      pret.Set();
      // PC lent, Windows nous débranche sans le dire : on se rebranche de temps en temps, jamais au milieu d'un geste
      SetTimer(IntPtr.Zero, IntPtr.Zero, 10000, IntPtr.Zero);
      while (GetMessage(out var x, IntPtr.Zero, 0, 0) > 0) if ((x.m == REBRANCHER || x.m == 0x113) && (tenu == 0 || Ms - vu > 1500) && prise == IntPtr.Zero && !Accents.Ouvert) {
        tenu = 0; if (k) { UnhookWindowsHookEx(h1); h1 = SetWindowsHookEx(13, a, ici, 0); } if (m) { UnhookWindowsHookEx(h2); h2 = SetWindowsHookEx(14, b, ici, 0); }
      }
      if (h1 != IntPtr.Zero) UnhookWindowsHookEx(h1); if (h2 != IntPtr.Zero) UnhookWindowsHookEx(h2);
      GC.KeepAlive(a); GC.KeepAlive(b);
    }

    const uint REBRANCHER = 0x8005; [DllImport("user32.dll")] static extern IntPtr SetTimer(IntPtr h, IntPtr id, uint ms, IntPtr f);
    /// <summary>Après un travail qui a pu nous faire débrancher, comme ouvrir un gros fichier.</summary>
    static Timer bientot; static void Rebrancher() { bientot?.Dispose(); bientot = new Timer(_ => PostThreadMessage(numero, REBRANCHER, IntPtr.Zero, IntPtr.Zero), null, 400, -1); }       // le temps de relâcher la touche
    /// <summary>Le contrôle qui reçoit la frappe.</summary>
    public static FOCUS Curseur() { var f = new FOCUS { cb = Marshal.SizeOf(typeof(FOCUS)) }; GetGUIThreadInfo(0, ref f); return f; }
    /// <summary>Vrai dans la liste de fichiers de l'Explorateur ou sur le bureau ; faux en renommant ou dans la barre d'adresse.</summary>
    static bool DansFichiers() {
      var c = Natif.Classe(Natif.GetForegroundWindow()); if (c != "CabinetWClass" && c != "Progman" && c != "WorkerW") return false;
      var f = Natif.Classe(Curseur().focus); return f == "DirectUIHWND" || f == "SysListView32";
    }

    // ---- Clavier ----
    static uint tenu; static long depuis, derniereLettre, vu; static int etat; static bool majuscules; static int tour;       // etat : 0 rien, 1 on regarde si c'est du texte, 2 ce n'en est pas
    static long Ms => Environment.TickCount & 0x7fffffff;

    static IntPtr Clavier(int n, IntPtr w, IntPtr l) {
      if (n >= 0 && Touche((TOUCHE)Marshal.PtrToStructure(l, typeof(TOUCHE)), (int)w == 0x100 || (int)w == 0x104)) return (IntPtr)1;
      return CallNextHookEx(IntPtr.Zero, n, w, l);
    }
    /// <summary>Renvoie vrai pour avaler la touche.</summary>
    static bool Touche(TOUCHE t, bool bas) {
      if (t.extra == Marque) return false; vu = Ms;
      if (!bas) { if (t.vk == tenu) tenu = 0; return false; }
      bool repete = t.vk == tenu; if (t.vk == 0x14 && !repete) majuscules = !majuscules;
      if (t.vk >= 0xA0 && t.vk <= 0xA5 || t.vk >= 0x10 && t.vk <= 0x12) return false;      // Maj, Ctrl, Alt seules
      bool seule = !Bas(0x11) && !Bas(0x12) && !Bas(0x5B) && !Bas(0x5C);

      if (t.vk == 0x53 && Config.I.BureauActif && Fonctions.Active("Captures") && (Bas(0x5B) || Bas(0x5C)) && Bas(0x10) && !Bas(0x11) && !Bas(0x12)) { if (!repete) { Neutre(); Dire(() => Captures.Viser()); } tenu = t.vk; return true; }       // Win + Maj + S : notre capture
      if (t.vk == 0x49 && Config.I.BureauActif && (Bas(0x5B) || Bas(0x5C)) && !Bas(0x11) && !Bas(0x12) && !Bas(0x10)) { if (!repete) { Neutre(); Dire(() => Programme.OuvrirParametres()); } tenu = t.vk; return true; }       // Win + I
      if (t.vk == 0x45 && Config.I.NosFichiers && (Bas(0x5B) || Bas(0x5C)) && !Bas(0x11) && !Bas(0x12) && !Bas(0x10)) { if (!repete) { Neutre(); Dire(() => Programme.OuvrirFichiers(null, true)); } tenu = t.vk; return true; }       // Win + E
      if (Accents.Ouvert) {
        if (repete) return true;
        int rang = t.vk >= 0x31 && t.vk <= 0x39 ? (int)t.vk - 0x31 : t.vk >= 0x61 && t.vk <= 0x69 ? (int)t.vk - 0x61 : -1;
        if (seule && (rang >= 0 && rang < Accents.Combien || t.vk == 0x25 || t.vk == 0x27 || t.vk == 0x0D || t.vk == 0x1B)) { uint v = t.vk; tenu = v; Dire(() => Accents.Taper(rang, v)); return true; }
        Accents.Ouvert = false; Dire(Accents.Fermer);
      }
      if (Apercu.Ouvert && DansFichiers()) {
        if (t.vk == 0x20 && seule || t.vk == 0x1B) { if (!repete) Dire(Apercu.Fermer); tenu = t.vk; return true; }
        if (t.vk == 0x0D) Dire(Apercu.Fermer); else Dire(() => { Apercu.Suivre(); Rebrancher(); });        // les flèches changent la sélection de l'Explorateur, l'aperçu suit
        tenu = t.vk; return false;
      }
      if (t.vk == 0x20 && !repete && seule && !Bas(0x10) && Config.I.Apercu && Ms - derniereLettre > 900 && DansFichiers()) { tenu = t.vk; Dire(() => { Apercu.Ouvrir(); Rebrancher(); }); return false; }   // « mon fichier » tapé vite reste une recherche de l'Explorateur
      if (t.vk >= 0x30 && t.vk <= 0x5A) derniereLettre = Ms;

      if (!repete) { tenu = t.vk; etat = 0; depuis = Ms; tour++; return false; }
      if (!Config.I.Accents || !seule || t.vk < 0x41 || t.vk > 0x5A || !Accents.Table.ContainsKey((char)t.vk) || etat == 2) return false;
      if (etat == 1 || Ms - depuis < 350) return true;
      etat = 1; int ce = tour; char lettre = (char)t.vk; bool grande = Bas(0x10) ^ majuscules;
      ThreadPool.QueueUserWorkItem(_ => {
        Rect? ou = null; try { ou = Accents.Chercher(); } catch (Exception e) { Journal.Note("accents", e); }
        if (ce != tour) return;
        if (ou == null) { etat = 2; return; }                  // pas un champ de texte (un jeu en fenêtre, par exemple) : la touche répète comme d'habitude
        Accents.Combien = Accents.Table[lettre].Length; Accents.Ouvert = true; Dire(() => { if (Accents.Ouvert) Accents.Montrer(lettre, grande, ou.Value); });
      });
      return true;
    }
    /// <summary>Remplace la lettre déjà tapée par sa version accentuée.</summary>
    public static void Remplacer(char c) {
      ENTREE K(ushort vk, ushort scan, uint d) => new ENTREE { type = 1, s = new SAISIE { clavier = new CLAVIER { vk = vk, scan = scan, drapeaux = d, extra = Marque } } };
      var e = new[] { K(8, 0x0E, 0), K(8, 0x0E, 2), K(0, c, 4), K(0, c, 4 | 2) }; SendInput((uint)e.Length, e, Marshal.SizeOf(typeof(ENTREE)));
    }

    // ---- Souris ----
    static int coin = -1; static Timer patience; static IntPtr prise; static int px, py, ox, oy, lx, ly; static bool glisse, agrandie; static long pose;
    // Dans ces logiciels, Alt + glisser est un outil de travail : on n'y touche pas.
    static readonly HashSet<string> Laisser = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "photoshop", "illustrator", "indesign", "afterfx", "adobe premiere pro", "animate", "blender", "maya", "3dsmax", "cinema 4d", "zbrush", "krita", "inkscape", "affinity", "designer", "photo", "publisher", "figma", "unity", "unrealeditor", "clipstudiopaint", "sai2", "resolve", "houdini", "substance 3d painter" };
    static bool EstGimp(string n) => n.StartsWith("gimp", StringComparison.OrdinalIgnoreCase) || n.StartsWith("houdini", StringComparison.OrdinalIgnoreCase);

    static IntPtr Souris(int n, IntPtr w, IntPtr l) {
      if (n >= 0) { var s = (SOURIS)Marshal.PtrToStructure(l, typeof(SOURIS)); try { if (s.extra != Marque && Souris((int)w, s)) return (IntPtr)1; } catch (Exception e) { Journal.Note("souris", e); } }
      return CallNextHookEx(IntPtr.Zero, n, w, l);
    }
    static bool Souris(int m, SOURIS s) {
      if (m == 0x200) { if (prise != IntPtr.Zero) Glisser(s.x, s.y, false); else Coin(s.x, s.y); return false; }
      if (m == 0x201 && Config.I.AltGlisser && Bas(0x12) && !Bas(0x11) && !Bas(0x10) && !Bas(0x5B)) return Prendre(s.x, s.y);
      if (m == 0x202 && prise != IntPtr.Zero) {
        if (glisse) Glisser(s.x, s.y, true);
        else { var e = new[] { Clic(2), Clic(4) }; SendInput(2, e, Marshal.SizeOf(typeof(ENTREE))); }      // un simple Alt + clic : rendu à l'appli
        prise = IntPtr.Zero; return true;
      }
      return false;
    }
    /// <summary>Touche sans effet : sinon, relâcher Alt ouvrirait le menu de la fenêtre, et relâcher Win le menu Démarrer.</summary>
    static void Neutre() { ENTREE K(uint d) => new ENTREE { type = 1, s = new SAISIE { clavier = new CLAVIER { vk = 0xE8, drapeaux = d, extra = Marque } } }; SendInput(2, new[] { K(0), K(2) }, Marshal.SizeOf(typeof(ENTREE))); }
    static ENTREE Clic(uint d) => new ENTREE { type = 0, s = new SAISIE { souris = new SOURIS { drapeaux = d, extra = Marque } } };
    static bool Prendre(int x, int y) {
      var h = GetAncestor(WindowFromPoint(new Natif.POINT { X = x, Y = y }), 2); if (h == IntPtr.Zero) return false;
      var c = Natif.Classe(h); if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "#32768" || c == "Windows.UI.Core.CoreWindow") return false;
      Natif.GetWindowThreadProcessId(h, out var pid); if (pid == Nous && (Natif.GetWindowLong(h, -20) & 0x80) != 0) return false;        // le Dock et la barre ne se déplacent pas
      var nom = System.IO.Path.GetFileNameWithoutExtension(Natif.CheminProcessus(pid)); if (Laisser.Contains(nom) || EstGimp(nom)) return false;
      if (!Natif.GetWindowRect(h, out var r) || !Natif.SetWindowPos(h, IntPtr.Zero, 0, 0, 0, 0, 0x4000 | 0x1 | 0x2 | 0x4 | 0x10)) return false;       // fenêtre d'administrateur : Windows refuse, on rend le clic
      prise = h; px = x; py = y; ox = r.Left; oy = r.Top; lx = r.Right - r.Left; ly = r.Bottom - r.Top; glisse = false; agrandie = Natif.IsZoomed(h); pose = 0; return true;
    }
    static void Glisser(int x, int y, bool fin) {
      if (!glisse) {
        if (Math.Abs(x - px) < 5 && Math.Abs(y - py) < 5) return;
        glisse = true; Neutre();
        Natif.SetForegroundWindow(prise);
        if (agrandie) {       // elle reprend sa taille normale, sous la souris
          double part = (double)(px - ox) / Math.Max(1, lx); int dy = py - oy; Natif.ShowWindow(prise, 9);
          if (Natif.GetWindowRect(prise, out var r)) { ox = px - (int)((r.Right - r.Left) * part); oy = py - Math.Min(dy, (r.Bottom - r.Top) / 2); }
        }
      }
      long t = Ms; if (!fin && t - pose < 8) return; pose = t;
      Natif.SetWindowPos(prise, IntPtr.Zero, ox + x - px, oy + y - py, 0, 0, 0x4000 | 0x1 | 0x4 | 0x10);
    }

    static int Lequel(int x, int y) {
      var l = ecrans; return Lequel(x, y, l, m => m.R);
    }
    /// <summary>Un coin où l'on passe d'un écran à l'autre ne compte pas : on le traverserait sans arrêt.</summary>
    internal static int Lequel<T>(int x, int y, List<T> l, Func<T, Natif.RECT> rect) {
      bool Dans(int a, int b) { foreach (var o in l) { var q = rect(o); if (a >= q.Left && a < q.Right && b >= q.Top && b < q.Bottom) return true; } return false; }
      const int m = 2; bool sur = Dans(x, y);
      foreach (var o in l) {
        var e = rect(o); if (sur ? x < e.Left || x >= e.Right || y < e.Top || y >= e.Bottom : x < e.Left - 40 || x > e.Right + 40 || y < e.Top - 40 || y > e.Bottom + 40) continue;       // Windows annonce parfois un point un peu au-delà du bord
        bool g = x <= e.Left + m, d = x >= e.Right - 1 - m, h = y <= e.Top + m, b = y >= e.Bottom - 1 - m; if (!(g || d) || !(h || b)) continue;
        int dx = g ? e.Left : e.Right - 1, dy = h ? e.Top : e.Bottom - 1; if (Dans(g ? dx - 6 : dx + 6, h ? dy + 6 : dy - 6) || Dans(g ? dx + 6 : dx - 6, h ? dy - 6 : dy + 6)) return -1;
        return h ? g ? 0 : 1 : g ? 2 : 3;
      }
      return -1;
    }
    static void Coin(int x, int y) {
      int c = Lequel(x, y); if (c == coin) return; coin = c; patience?.Dispose(); patience = null;
      if (c < 0 || Bas(1) || Bas(2)) return; var quoi = Config.I.LesCoins[c]; if (quoi == "rien") return;
      patience = new Timer(_ => { if (Natif.GetCursorPos(out var p) && Lequel(p.X, p.Y) == c && !Bas(1)) Dire(() => Faire(quoi)); }, null, 220, Timeout.Infinite);       // un passage éclair ne compte pas
    }
    public static readonly (string id, string nom)[] Actions = { ("rien", "Rien"), ("fenetres", "Toutes les fenêtres"), ("bureau", "Voir le bureau"), ("applis", "Toutes les applis"), ("recherche", "Recherche"), ("verrou", "Verrouiller le PC"), ("ecran", "Éteindre l'écran") };
    static void Faire(string quoi) {
      if (Programme.Dock == null || Fenetres.PleinEcran) return;
      if (quoi == "fenetres") Natif.Touches(0x5B, 0x09); else if (quoi == "bureau") Natif.Touches(0x5B, 0x44); else if (quoi == "applis") Programme.OuvrirLanceur(); else if (quoi == "recherche") Programme.OuvrirRecherche();
      else if (quoi == "verrou") Natif.LockWorkStation(); else if (quoi == "ecran") Natif.PostMessage((IntPtr)0xffff, 0x112, (IntPtr)0xF170, (IntPtr)2);
    }
  }

  /// <summary>Empêche la mise en veille, jusqu'à l'arrêt de Limpide ou une batterie basse.</summary>
  static class Eveil {
    [DllImport("kernel32.dll")] static extern uint SetThreadExecutionState(uint e);
    public static bool Actif { get; private set; }
    public static event Action Change;
    public static void Mettre(bool oui) { Actif = oui; SetThreadExecutionState(oui ? 0x80000003 : 0x80000000); Change?.Invoke(); }       // toujours depuis le fil de l'interface : la demande lui est attachée
    public static void Surveiller(bool secteur, int pourcent) { if (Actif && !secteur && pourcent <= 15) Mettre(false); }
  }
}
