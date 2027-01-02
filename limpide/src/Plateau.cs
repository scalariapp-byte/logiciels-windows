using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Limpide {
  /// <summary>Une petite icône : Discord, un VPN, l'antivirus…</summary>
  class PetiteIcone {
    public IntPtr H; public uint Id, Message, Version, Pid; public Guid G; public string Texte = "", Exe = ""; public ImageSource Image; public bool Cachee; public int X, Y, X2, Y2;
    public string Cle => System.IO.Path.GetFileNameWithoutExtension(Exe).ToLowerInvariant(); public string Nom => Exe == "" ? Texte : Applis.NomExe(Exe);
    public string Dit => string.IsNullOrWhiteSpace(Texte) ? Nom : Texte.Trim();
  }

  /// <summary>
  /// Les petites icônes des programmes. Chacun les confie à la fenêtre « Shell_TrayWnd » : on en met une, invisible, devant celle de Windows, on note ce qui passe et on lui transmet tout.
  /// Windows garde donc tout à jour : si Limpide s'arrête, rien ne manque dans sa barre. Un fil à part, pour qu'un programme n'attende jamais notre interface.
  /// </summary>
  static class Plateau {
    public const string TITRE = "Limpide, petites icônes"; const string CLASSE = "Shell_TrayWnd";
    /// <summary>La barre des tâches de Windows, jamais la nôtre.</summary>
    public static IntPtr DeWindows { get { for (var h = Natif.FindWindowEx(IntPtr.Zero, IntPtr.Zero, CLASSE, null); h != IntPtr.Zero; h = Natif.FindWindowEx(IntPtr.Zero, h, CLASSE, null)) if (Natif.Titre(h) != TITRE) return h; return IntPtr.Zero; } }

    // ---- Ce que Windows transmet ----
    /// <summary>Le message d'un programme : toujours des poignées sur 32 bits, même sous Windows 64 bits.</summary>
    public class Avis {
      public uint Quoi, Id, Drapeaux, Message, Etat, Masque, Version; public IntPtr H, Icone; public string Texte; public Guid G;
      public static Avis Lire(byte[] o) {
        if (o == null || o.Length < 300 || BitConverter.ToUInt32(o, 0) != 0x34753423) return null; uint U(int i) => i + 4 <= o.Length ? BitConverter.ToUInt32(o, i) : 0;
        var t = Encoding.Unicode.GetString(o, 32, 256); int z = t.IndexOf('\0'); var g = new byte[16]; if (o.Length >= 960) Array.Copy(o, 944, g, 0, 16);
        return new Avis { Quoi = U(4), H = (IntPtr)(int)U(12), Id = U(16), Drapeaux = U(20), Message = U(24), Icone = (IntPtr)(int)U(28), Texte = z < 0 ? t : t.Substring(0, z), Etat = U(288), Masque = U(292), Version = U(808), G = (U(20) & 0x20) != 0 ? new Guid(g) : Guid.Empty };
      }
    }
    /// <summary>Son, réseau, batterie et compagnie : Limpide a déjà les siens.</summary>
    public static bool DejaChezNous(Guid g) => g != Guid.Empty && (g.ToString().StartsWith("7820ae7") || g.ToString().StartsWith("7820ae8"));
    /// <summary>Met la liste à jour. Vrai si quelque chose change à l'écran.</summary>
    public static bool Noter(List<PetiteIcone> l, Avis a, Func<IntPtr, ImageSource> image) {
      if (DejaChezNous(a.G)) return false; var i = l.FirstOrDefault(x => a.G != Guid.Empty && x.G == a.G) ?? l.FirstOrDefault(x => x.H == a.H && x.Id == a.Id);
      if (a.Quoi == 2) return i != null && l.Remove(i); if (a.Quoi == 4) { if (i != null) i.Version = a.Version; return false; } if (a.Quoi > 1) return false;
      bool neuf = i == null; if (neuf) { Natif.GetWindowThreadProcessId(a.H, out var pid); l.Add(i = new PetiteIcone { Pid = pid, Exe = Natif.CheminProcessus(pid) }); } bool change = neuf; i.H = a.H; i.Id = a.Id; if (a.G != Guid.Empty) i.G = a.G;
      if ((a.Drapeaux & 1) != 0) i.Message = a.Message; if ((a.Drapeaux & 4) != 0 && i.Texte != a.Texte) { i.Texte = a.Texte; change = true; } if ((a.Drapeaux & 8) != 0 && (a.Masque & 1) != 0 && i.Cachee != ((a.Etat & 1) != 0)) { i.Cachee = !i.Cachee; change = true; }
      if ((a.Drapeaux & 2) != 0) { var n = a.Icone == IntPtr.Zero ? null : image(a.Icone); if (n != null || a.Icone == IntPtr.Zero) { i.Image = n; change = true; } } return change;
    }

    // ---- La fenêtre, dans son fil ----
    [StructLayout(LayoutKind.Sequential)] struct COPIE { public IntPtr Quoi; public int Taille; public IntPtr Ou; }
    delegate IntPtr Proc(IntPtr h, uint m, IntPtr w, IntPtr l);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct CLASSEW { public uint Style; public Proc F; public int a, b; public IntPtr Instance, Icone, Curseur, Fond; public string Menu, Nom; }
    [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr H; public uint M; public IntPtr W, L; public uint T; public Natif.POINT P; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "RegisterClassW")] static extern ushort Enregistrer(ref CLASSEW c);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "CreateWindowExW")] static extern IntPtr Creer(int ex, string c, string t, uint s, int x, int y, int l, int h, IntPtr p, IntPtr m, IntPtr i, IntPtr a);
    [DllImport("user32.dll", EntryPoint = "DefWindowProcW")] static extern IntPtr Defaut(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll", EntryPoint = "GetMessageW")] static extern int Recevoir(out MSG m, IntPtr h, uint a, uint b);
    [DllImport("user32.dll", EntryPoint = "DispatchMessageW")] static extern IntPtr Traiter(ref MSG m);
    [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr h); [DllImport("user32.dll")] static extern void PostQuitMessage(int c);
    [DllImport("user32.dll")] static extern IntPtr SetTimer(IntPtr h, IntPtr id, uint ms, IntPtr f);
    [DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW")] static extern IntPtr Envoyer(IntPtr h, uint m, IntPtr w, IntPtr l, uint f, uint t, out IntPtr r);
    [DllImport("user32.dll")] static extern bool ChangeWindowMessageFilterEx(IntPtr h, uint m, uint a, IntPtr r);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string n);

    static readonly Proc garde = Ecouter; static IntPtr fenetre, vraie; static Thread fil; static uint creee; static volatile bool voulu; static ushort classe;
    static readonly List<PetiteIcone> toutes = new List<PetiteIcone>(); static readonly HashSet<IntPtr> redemandees = new HashSet<IntPtr>(); static Dispatcher ici; static int prevu;
    public static event Action Change;
    /// <summary>Celles à montrer, dans l'ordre d'arrivée.</summary>
    public static List<PetiteIcone> Liste { get { lock (toutes) return toutes.Where(i => !i.Cachee && i.Image != null).ToList(); } }
    public static int Ecoute => fenetre == IntPtr.Zero ? 0 : 1;

    public static void Commencer() {
      voulu = true; if (fil != null) return; ici = Dispatcher.CurrentDispatcher; vraie = DeWindows; if (vraie == IntPtr.Zero) return;       // pas d'Explorateur : on réessaie quand il annonce sa barre
      fil = new Thread(Vivre) { IsBackground = true, Name = "petites icônes" }; fil.SetApartmentState(ApartmentState.STA); fil.Start();
    }
    public static void Finir() { voulu = false; var h = fenetre; if (h != IntPtr.Zero) Natif.PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero); fil?.Join(1500); lock (toutes) toutes.Clear(); }

    static void Vivre() {
      try {
        creee = Natif.RegisterWindowMessage("TaskbarCreated"); var m = GetModuleHandle(null); if (classe == 0) { var c = new CLASSEW { F = garde, Instance = m, Nom = CLASSE }; classe = Enregistrer(ref c); }
        fenetre = Creer(0x08000088, CLASSE, TITRE, 0x80000000, 0, 0, 0, 0, IntPtr.Zero, IntPtr.Zero, m, IntPtr.Zero); if (fenetre == IntPtr.Zero) { Aspiration.Noter("petites icônes : fenêtre refusée"); return; }
        ChangeWindowMessageFilterEx(fenetre, 0x4A, 1, IntPtr.Zero); Devant(); SetTimer(fenetre, (IntPtr)1, 3000, IntPtr.Zero);
        // L'Explorateur s'arrête : on s'efface tout de suite, sinon il croirait qu'une barre des tâches existe déjà
        Natif.GetWindowThreadProcessId(vraie, out var pid); var moi = fenetre; try { var p = Process.GetProcessById((int)pid); p.EnableRaisingEvents = true; p.Exited += (s, e) => { Natif.PostMessage(moi, 0x10, IntPtr.Zero, IntPtr.Zero); p.Dispose(); }; } catch (Exception e) { Aspiration.Noter("petites icônes : Explorateur non suivi, " + e.Message); }
        Redemander(pid); while (Recevoir(out var x, IntPtr.Zero, 0, 0) > 0) Traiter(ref x);
      } catch (Exception e) { Journal.Note("petites icônes", e); } finally { fenetre = IntPtr.Zero; fil = null; }
    }
    /// <summary>Chaque programme remet son icône quand une barre des tâches arrive. On le demande à chacun, sauf à l'Explorateur et à nous.</summary>
    static void Redemander(uint explorateur, bool manquees = false) {
      var connus = new HashSet<uint>(); if (manquees) lock (toutes) foreach (var i in toutes) connus.Add(i.Pid);       // ceux qu'on montre déjà n'ont rien perdu
      var vus = new Dictionary<uint, bool>(); int combien = 0; Natif.EnumWindows((h, l) => { Natif.GetWindowThreadProcessId(h, out var p); if (!vus.TryGetValue(p, out var non)) { var n = System.IO.Path.GetFileName(Natif.CheminProcessus(p)); vus[p] = non = p == explorateur || n.Equals("Limpide.exe", StringComparison.OrdinalIgnoreCase) || p == (uint)Process.GetCurrentProcess().Id || manquees && (connus.Contains(p) || !relances.Add(p)); if (!non) combien++; } if (!non) Natif.PostMessage(h, creee, IntPtr.Zero, IntPtr.Zero); return true; }, IntPtr.Zero);
      if (manquees && combien > 0) Aspiration.Noter("petites icônes : redemandées à " + combien + " programmes");
    }
    static readonly HashSet<uint> relances = new HashSet<uint>();       // une fois par programme, pas plus
    /// <summary>Vrai si la barre de Windows était repassée devant : une icône posée entre-temps nous a échappé.</summary>
    static bool Devant() { if (Natif.FindWindow(CLASSE, null) == fenetre) return false; Natif.SetWindowPos(fenetre, (IntPtr)(-1), 0, 0, 0, 0, 0x13 | 0x400); return true; }

    static IntPtr Ecouter(IntPtr h, uint m, IntPtr w, IntPtr l) {
      try {
        if (m == 0x10) { DestroyWindow(h); return IntPtr.Zero; } if (m == 2) { PostQuitMessage(0); return IntPtr.Zero; }
        if (m == 0x113) { if (Devant()) { Natif.GetWindowThreadProcessId(vraie, out var ex); Redemander(ex, true); } bool parti; lock (toutes) parti = toutes.RemoveAll(i => !Natif.IsWindow(i.H)) > 0; if (parti) Prevenir(); return IntPtr.Zero; }
        if (m != 0x4A) return m >= 0x400 && m != creee && Transmettre(m, w, l, out var autre) ? autre : Defaut(h, m, w, l);
        var c = (COPIE)Marshal.PtrToStructure(l, typeof(COPIE)); int quoi = (int)c.Quoi; var o = new byte[c.Taille > 0 && c.Taille < 4096 && quoi != 0 ? c.Taille : 0]; if (o.Length > 0) Marshal.Copy(c.Ou, o, 0, o.Length);
        if (quoi == 3 && Place(o) is int ou) return (IntPtr)ou;
        bool dit = Transmettre(m, w, l, out var r, quoi == 0); if (quoi != 1) return r; var a = Avis.Lire(o); if (a == null) return r;
        bool change, muette; lock (toutes) { change = Noter(toutes, a, Image); muette = a.Quoi == 1 && toutes.Any(i => i.H == a.H && i.Id == a.Id && i.Message == 0); } if (change) Prevenir();
        if (muette && redemandees.Add(a.H)) Natif.PostMessage(a.H, creee, IntPtr.Zero, IntPtr.Zero);       // son arrivée nous a échappé, on ne saurait pas lui rendre les clics : qu'il la refasse, une seule fois
        return a.Quoi == 0 || !dit ? (IntPtr)1 : r;       // déjà connue de Windows, qui répond non : pour le programme, c'est oui
      } catch (Exception e) { Journal.Note("petite icône", e); return IntPtr.Zero; }
    }
    static bool Transmettre(uint m, IntPtr w, IntPtr l, out IntPtr r, bool place = false) { r = IntPtr.Zero; if (!Natif.IsWindow(vraie)) vraie = DeWindows; return vraie != IntPtr.Zero && Envoyer(vraie, m, w, l, place ? 0u : 2u, place ? 15000u : 4000u, out r) != IntPtr.Zero; }
    /// <summary>« Où est mon icône ? » : là où on vient de cliquer, pour que le panneau du programme s'ouvre au bon endroit.</summary>
    static int? Place(byte[] o) {
      if (o.Length < 40) return null; uint U(int i) => BitConverter.ToUInt32(o, i); var g = new byte[16]; Array.Copy(o, 24, g, 0, 16); var id = new Guid(g); PetiteIcone i; lock (toutes) i = toutes.FirstOrDefault(x => id != Guid.Empty ? x.G == id : x.H == (IntPtr)(int)U(16) && x.Id == U(20)); if (i == null || i.X2 <= i.X) return null;
      return U(4) == 1 ? i.Y << 16 | i.X & 0xFFFF : U(4) == 2 ? i.Y2 << 16 | i.X2 & 0xFFFF : (int?)null;
    }
    static ImageSource Image(IntPtr h) { try { var b = Imaging.CreateBitmapSourceFromHIcon(h, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); if (b.PixelWidth > 48) b = new TransformedBitmap(b, new ScaleTransform(48.0 / b.PixelWidth, 48.0 / b.PixelWidth)); var c = new CachedBitmap(b, BitmapCreateOptions.None, BitmapCacheOption.OnLoad); c.Freeze(); return c; } catch { return null; } }
    static void Prevenir() { if (Interlocked.Exchange(ref prevu, 1) == 0) ici.BeginInvoke(DispatcherPriority.Background, new Action(() => { prevu = 0; if (voulu) Change?.Invoke(); })); }       // dix changements d'un coup : un seul dessin

    // ---- Les clics, rendus au programme ----
    public static void Cliquer(PetiteIcone i, uint msg, uint encore = 0) {
      if (i.Message == 0) return; Natif.AllowSetForegroundWindow((int)i.Pid); Natif.GetCursorPos(out var p);
      void Un(uint m) { if (i.Version >= 4) Natif.PostMessage(i.H, i.Message, (IntPtr)(p.Y << 16 | p.X & 0xFFFF), (IntPtr)(int)(i.Id << 16 | m & 0xFFFF)); else Natif.PostMessage(i.H, i.Message, (IntPtr)(int)i.Id, (IntPtr)(int)m); }
      if (msg == 0x202 || msg == 0x205) Aspiration.Noter("petites icônes : clic " + (msg == 0x202 ? "gauche" : "droit") + " rendu, version " + i.Version);
      Un(msg); if (encore != 0 && i.Version >= 3) Un(encore);
    }
    /// <summary>Le bouton d'une petite icône : clic, double clic et clic droit vont au programme, comme dans la barre de Windows.</summary>
    public static Button Bouton(PetiteIcone i, double taille, Action apres = null) {
      var im = new Image { Source = i.Image, Width = taille, Height = taille, Stretch = Stretch.Uniform }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality);
      var b = UI.Bouton(im, () => { }, "Plat"); b.Focusable = false; b.ToolTip = i.Dit; System.Windows.Automation.AutomationProperties.SetName(b, i.Dit);
      void Ou() { try { var a = b.PointToScreen(new Point(0, 0)); var z = b.PointToScreen(new Point(b.ActualWidth, b.ActualHeight)); i.X = (int)a.X; i.Y = (int)a.Y; i.X2 = (int)z.X; i.Y2 = (int)z.Y; } catch { } }
      b.MouseEnter += (s, e) => { Ou(); Cliquer(i, 0x200); };
      b.PreviewMouseDown += (s, e) => { Ou(); if (e.ChangedButton == System.Windows.Input.MouseButton.Left) Cliquer(i, e.ClickCount == 2 ? 0x203u : 0x201); else if (e.ChangedButton == System.Windows.Input.MouseButton.Right) Cliquer(i, 0x204); else if (e.ChangedButton == System.Windows.Input.MouseButton.Middle) Cliquer(i, 0x207); };
      b.PreviewMouseUp += (s, e) => { if (e.ChangedButton == System.Windows.Input.MouseButton.Left) Cliquer(i, 0x202, 0x400); else if (e.ChangedButton == System.Windows.Input.MouseButton.Right) { e.Handled = true; Cliquer(i, 0x205, 0x7B); } else if (e.ChangedButton == System.Windows.Input.MouseButton.Middle) Cliquer(i, 0x208); apres?.Invoke(); };
      return b;
    }

    /// <summary>La même icône en gris, éclaircie ou assombrie selon le thème : la barre reste calme.</summary>
    public static ImageSource Pale(ImageSource s) {
      if (!(s is BitmapSource b)) return s; try {
        var f = new FormatConvertedBitmap(b, PixelFormats.Pbgra32, null, 0); int l = f.PixelWidth, h = f.PixelHeight; var p = new byte[l * h * 4]; f.CopyPixels(p, l * 4, 0); double plus = Theme.Actuel.Clair ? 0 : .3;
        for (int i = 0; i < p.Length; i += 4) { var v = (byte)Math.Min(p[i + 3], p[i + 3] * plus + .7 * (.11 * p[i] + .59 * p[i + 1] + .3 * p[i + 2])); p[i] = p[i + 1] = p[i + 2] = v; }
        var r = BitmapSource.Create(l, h, f.DpiX, f.DpiY, PixelFormats.Pbgra32, null, p, l * 4); r.Freeze(); return r;
      } catch (Exception e) { Journal.Note("petite icône en gris", e); return s; }
    }

    // ---- Dans la barre, ou sous la flèche ----
    public const int PLACES = 6;
    public static bool DansLaBarre(PetiteIcone i) => !Config.I.SousFleche.Contains(i.Cle);
    public static (List<PetiteIcone> barre, List<PetiteIcone> fleche) Ranger(List<PetiteIcone> l) { var b = l.Where(DansLaBarre).Take(PLACES).ToList(); return (b, l.Where(i => !b.Contains(i)).ToList()); }
    /// <summary>Un interrupteur par programme, dans Réglages, Bureau.</summary>
    public static UIElement Reglages() {
      var l = Liste.GroupBy(i => i.Cle).Select(g => g.First()).ToList(); if (l.Count == 0) return UI.Groupe(new UIElement[] { UI.Ligne(null, "Aucune pour l'instant", "Discord, VPN, antivirus : chaque programme qui en a une apparaîtra ici.", null) });
      return UI.Groupe(l.Select(i => (UIElement)UI.Ligne(new Image { Source = i.Image, Width = 20, Height = 20 }, i.Nom, null, UI.Inter(DansLaBarre(i), v => { var c = Config.I; c.SousFleche.RemoveAll(x => x == i.Cle); if (!v) c.SousFleche.Add(i.Cle); c.Ecrire(); Change?.Invoke(); }, "Dans la barre : " + i.Nom))));
    }
  }

  /// <summary>Ce qui s'ouvre sous la flèche de la barre du haut.</summary>
  class Fleche {
    readonly Window F = UI.Calque(false); DateTime ferme;
    public Fleche() { F.Title = "Petites icônes"; UI.Ailleurs(F, Cacher); F.KeyDown += (s, e) => { if (e.Key == System.Windows.Input.Key.Escape) Cacher(); }; }
    void Cacher() { if (!F.IsVisible) return; ferme = DateTime.Now; F.Hide(); F.Content = null; }
    public void Fermer() => F.Close();
    public void Basculer(FrameworkElement sous) {
      if (F.IsVisible) { Cacher(); return; } if ((DateTime.Now - ferme).TotalMilliseconds < 250) return;
      var l = Plateau.Ranger(Plateau.Liste).fleche; var s = new StackPanel { Width = 236 };
      if (l.Count > 0) { var w = new WrapPanel(); foreach (var i in l) { var b = Plateau.Bouton(i, 20, Cacher); b.SetResourceReference(FrameworkElement.StyleProperty, "Touche"); b.Width = b.Height = 43; b.Padding = new Thickness(0); b.Margin = new Thickness(2); w.Children.Add(b); } s.Children.Add(w); }
      else { var t = UI.Texte(Plateau.Liste.Count == 0 ? "Aucun programme n'a de petite icône en ce moment." : "Toutes sont déjà dans la barre.", 12.5, "Gris"); t.Margin = new Thickness(8, 6, 8, 8); s.Children.Add(t); }
      var choisir = UI.Bouton("Choisir ce qui se voit…", () => { Cacher(); Programme.OuvrirPrincipal("Bureau"); }, "Nav"); var voir = UI.Bouton("Voir la barre de Windows", () => { Cacher(); Programme.ApercuWindows(); }, "Nav");
      foreach (var b in new[] { choisir, voir }) { b.Height = 32; b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Padding = new Thickness(10, 0, 8, 0); b.Margin = new Thickness(0, 3, 0, 0); s.Children.Add(b); }
      var fond = Volet.Fond(s); F.Content = fond; F.Show(); fond.Measure(new Size(280, double.PositiveInfinity)); var m = Moniteurs.De(UI.Poignee(Window.GetWindow(sous))); double x = sous.TranslatePoint(new Point(sous.ActualWidth / 2, 0), Window.GetWindow(sous)).X;
      UI.Placer(F, m, Math.Max(4, Math.Min(m.Taille.Width - 284, x - 140)), Barre.Hauteur + 2, 280, fond.DesiredSize.Height + 8); F.Activate();
    }
  }
}
