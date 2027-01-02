using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;

namespace Limpide {
  /// <summary>
  /// La fenêtre réduite est aspirée par sa touche du Dock, et en ressort quand on la rappelle.
  /// Elle est montrée en fines tranches par le compositeur de Windows (DWM) : aucune image n'est copiée dans Limpide.
  /// </summary>
  static class Aspiration {
    [StructLayout(LayoutKind.Sequential)] struct R { public int L, T, Ri, B; public R(double l, double t, double r, double b) { L = (int)Math.Round(l); T = (int)Math.Round(t); Ri = (int)Math.Round(r); B = (int)Math.Round(b); } }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] struct Proprietes { public int Drapeaux; public R Dest, Source; public byte Opacite; public int Visible, ClientSeul; }
    [StructLayout(LayoutKind.Sequential)] struct Taille { public int L, H; }
    [DllImport("dwmapi.dll")] static extern int DwmRegisterThumbnail(IntPtr dest, IntPtr source, out IntPtr t);
    [DllImport("dwmapi.dll")] static extern int DwmUnregisterThumbnail(IntPtr t);
    [DllImport("dwmapi.dll")] static extern int DwmUpdateThumbnailProperties(IntPtr t, ref Proprietes p);
    [DllImport("dwmapi.dll")] static extern int DwmQueryThumbnailSourceSize(IntPtr t, out Taille s);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out R v, int t);
    [DllImport("dwmapi.dll")] static extern int DwmFlush();
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CreateWindowEx(int ex, string classe, string nom, int style, int x, int y, int l, int h, IntPtr parent, IntPtr menu, IntPtr module, IntPtr p);
    [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr h);

    static readonly Dictionary<IntPtr, R> Places = new Dictionary<IntPtr, R>();      // où était chaque fenêtre avant d'être réduite
    static readonly HashSet<IntPtr> Reglees = new HashSet<IntPtr>();                 // celles dont on a coupé l'animation d'origine
    static readonly List<Vol> Vols = new List<Vol>();
    static bool Voulue => Config.I.Aspirer && (Essai || SystemParameters.ClientAreaAnimation);
    internal static readonly bool Essai = Environment.GetEnvironmentVariable("LIMPIDE_ESSAI") != null;
    internal static void Noter(string t) { if (Essai) try { System.IO.File.AppendAllText(System.IO.Path.Combine(Config.Dossier, "aspiration.txt"), t + "\r\n"); } catch { } }

    /// <summary>Retient la place des fenêtres ouvertes. Appelé à chaque relevé : réduite, une fenêtre ne dit plus où elle était.</summary>
    public static void Suivre(IEnumerable<IntPtr> fenetres) {
      if (!Voulue) { if (Reglees.Count > 0) Rendre(); return; }
      var l = fenetres.ToList();
      foreach (var h in l) {
        if (!Natif.IsIconic(h) && DwmGetWindowAttribute(h, 9, out var r, 16) == 0) Places[h] = r;       // 9 : le cadre visible, sans les bords transparents
        if (Reglees.Add(h)) { int x = Transitions(h, false); if (x != 0) Noter("transitions refusées " + x.ToString("x")); }
      }
      foreach (var h in Places.Keys.Except(l).Where(h => !Natif.IsWindow(h)).ToList()) { Places.Remove(h); Reglees.Remove(h); }
    }
    static int Transitions(IntPtr h, bool oui) { int v = oui ? 0 : 1; try { return Natif.DwmSetWindowAttribute(h, 3, ref v, 4); } catch { return -1; } }
    /// <summary>Remet les animations de Windows.</summary>
    public static void Rendre() { foreach (var v in Vols.ToList()) v.Finir(); foreach (var h in Reglees) Transitions(h, true); Reglees.Clear(); Places.Clear(); }
    /// <summary>Après un plantage, le gardien ne sait plus lesquelles : il les remet toutes.</summary>
    public static void ToutRendre() => Natif.EnumWindows((h, p) => { if (Natif.IsWindowVisible(h)) Transitions(h, true); return true; }, IntPtr.Zero);

    public static void Entrer(IntPtr h) {
      Noter($"réduite, connue : {Places.ContainsKey(h)}, animations de Windows : {SystemParameters.ClientAreaAnimation}");
      if (!Voulue || Programme.Dock == null || !Places.TryGetValue(h, out var r)) return;
      Partir(h, r, false, null);
    }
    /// <summary>Fait ressortir la fenêtre, puis appelle « apres », qui la rétablit vraiment. Sans effet possible, « apres » est appelé tout de suite.</summary>
    public static void Sortir(IntPtr h, Action apres) {
      if (!Voulue || Programme.Dock == null || !Places.TryGetValue(h, out var r) || !Partir(h, r, true, apres)) apres();
    }
    static bool Partir(IntPtr h, R r, bool sens, Action apres) {
      try {
        foreach (var v in Vols.Where(v => v.Source == h).ToList()) v.Finir();
        var mo = Moniteurs.De(h); var e = mo.R; var dock = Programme.DockDe(h); if (dock.E.M != mo.M) return false;
        if (Vols.Count > 2 || r.Ri - r.L < 80 || r.B - r.T < 60 || (r.L + r.Ri) / 2 < e.Left || (r.L + r.Ri) / 2 > e.Right || r.T < e.Top - 40 || r.T > e.Bottom - 80) return false;       // plusieurs à la fois, minuscule ou hors de l'écran
        var vol = new Vol(h, r, dock, sens, apres); if (!vol.Pret) { vol.Finir(false); return false; }
        Vols.Add(vol); return true;
      } catch (Exception x) { Journal.Note("aspiration", x); return false; }
    }

    public static bool EnVol(IntPtr h) => Vols.Any(v => v.Source == h);

    /// <summary>Petite vue d'une fenêtre réduite, posée sur le Dock par le compositeur de Windows : aucune image en mémoire chez nous.</summary>
    internal class Mini {
      readonly IntPtr f, t; readonly int sl, sh; R place; bool vue; public readonly bool Prete;
      public Mini(IntPtr h) {
        f = CreateWindowEx(0x08000000 | 0x80 | 0x8 | 0x20 | 0x00200000, "Static", "", unchecked((int)0x80000000), 0, 0, 1, 1, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);       // « Static » laisse passer les clics vers le Dock
        if (f != IntPtr.Zero && DwmRegisterThumbnail(f, h, out t) == 0 && DwmQueryThumbnailSourceSize(t, out var s) == 0 && s.L >= 200 && s.H >= 80) { sl = s.L; sh = s.H; Prete = true; }       // lancée déjà réduite, une fenêtre n'a pas encore d'image
      }
      /// <summary>La plus grande vue possible dans la zone donnée (en pixels), sans la déformer.</summary>
      public void Placer(Rect z, bool visible) {
        if (!Prete) return;
        if (!visible) { if (vue) { vue = false; Natif.ShowWindow(f, 0); } return; }
        double e = Math.Min(z.Width / sl, z.Height / sh), l = sl * e, h = sh * e, x = z.X + (z.Width - l) / 2, y = z.Y + (z.Height - h) / 2; var r = new R(x, y, x + l, y + h);
        if (vue && r.Equals(place)) return;
        var q = new Proprietes { Drapeaux = 1 | 4 | 8, Opacite = 255, Visible = 1, Dest = new R(0, 0, r.Ri - r.L, r.B - r.T) }; DwmUpdateThumbnailProperties(t, ref q);
        Natif.SetWindowPos(f, (IntPtr)(-1), r.L, r.T, r.Ri - r.L, r.B - r.T, vue ? 0x14u : 0x50u); vue = true; place = r;
      }
      public void Fermer() { if (t != IntPtr.Zero) DwmUnregisterThumbnail(t); if (f != IntPtr.Zero) DestroyWindow(f); }
    }

    class Vol {
      public readonly IntPtr Source; public readonly bool Pret; readonly IntPtr f; readonly List<IntPtr> tranches = new List<IntPtr>(); readonly R r, cible; readonly bool sortie; readonly Action apres;
      readonly int ox, oy, sl, sh; readonly System.Diagnostics.Stopwatch t = System.Diagnostics.Stopwatch.StartNew(); bool fini, rendu; int images; double lent;

      public Vol(IntPtr h, R r, DockBas dock, bool sortie, Action apres) {
        var vers = dock.Cible(h, !sortie); Source = h; this.r = r; this.sortie = sortie; this.apres = apres; cible = new R(vers.Left, vers.Top, vers.Right, vers.Bottom);
        var e = dock.E.R; ox = e.Left; oy = e.Top;
        // Fenêtre vide et invisible aux clics du clavier ; NOREDIRECTIONBITMAP : elle n'a pas d'image à elle, seules les tranches se voient.
        f = CreateWindowEx(0x08000000 | 0x80 | 0x8 | 0x20 | 0x00200000, "Static", "", unchecked((int)0x80000000), ox, oy, e.Right - e.Left, e.Bottom - e.Top, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        if (f == IntPtr.Zero) return;
        int n = Math.Max(24, Math.Min(140, (r.B - r.T) / 5));
        for (int i = 0; i < n; i++) { int x = DwmRegisterThumbnail(f, h, out var v); if (x != 0) { Noter("tranche refusée " + x.ToString("x")); return; } tranches.Add(v); }
        if (DwmQueryThumbnailSourceSize(tranches[0], out var s) != 0 || s.L < 80 || s.H < 60) { Noter($"source {s.L}x{s.H}"); return; }
        sl = s.L; sh = s.H; Noter($"{(sortie ? "sortie" : "entrée")}, source {sl}x{sh}, place {r.L},{r.T},{r.Ri},{r.B}, cible {cible.L},{cible.T},{cible.Ri},{cible.B}, {n} tranches, prêt en {t.ElapsedMilliseconds} ms");
        Dessiner(sortie ? 1 : 0); Natif.SetWindowPos(f, dock.Poignee, 0, 0, 0, 0, 0x1 | 0x2 | 0x10 | 0x40);      // juste sous le Dock
        t.Restart(); CompositionTarget.Rendering += Image; Pret = true;
      }
      static double Doux(double x) { x = Math.Max(0, Math.Min(1, x)); return x * x * (3 - 2 * x); }
      static double Entre(double a, double b, double x) => a + (b - a) * x;

      /// <summary>p = 0 : la fenêtre à sa place ; 1 : disparue dans la touche. Le bas plonge d'abord, les bords se courbent, puis le haut suit.</summary>
      void Dessiner(double p) {
        double fond = cible.T, courbe = Doux(p / .45), bas = Entre(r.B, fond, Doux(p / .5)), haut = Entre(r.T, fond, Doux((p - .28) / .72)), portee = Math.Max(1, fond - r.T); int n = tranches.Count;
        double Y(int i) => haut + (bas - haut) * i / n;
        for (int i = 0; i < n; i++) {
          double y = Y(i), y2 = Y(i + 1), u = Doux(((y + y2) / 2 - r.T) / portee) * courbe;
          var q = new Proprietes { Drapeaux = 1 | 2 | 4 | 8, Opacite = 255, Visible = y2 - y > .2 ? 1 : 0,
            Dest = new R(Entre(r.L, cible.L, u) - ox, y - oy, Entre(r.Ri, cible.Ri, u) - ox, Math.Max(Math.Round(y) + 1, y2) - oy), Source = new R(0, (double)sh * i / n, sl, (double)sh * (i + 1) / n) };
          DwmUpdateThumbnailProperties(tranches[i], ref q);
        }
      }
      void Image(object o, EventArgs e) {
        if (fini) return;
        double ms = t.Elapsed.TotalMilliseconds, p = ms / (sortie ? 330 : 430); images++;
        if (p < 1) { DwmFlush(); var d = t.Elapsed.TotalMilliseconds; Dessiner(sortie ? 1 - p : p); lent = Math.Max(lent, t.Elapsed.TotalMilliseconds - d); return; }      // juste après une image de l'écran : toutes les tranches bougent dans la même
        if (!sortie) { Finir(); return; }
        if (!rendu) { Dessiner(0); rendu = true; apres?.Invoke(); }
        if (ms > 330 + 110) Finir();             // le temps que la vraie fenêtre se redessine dessous
      }
      public void Finir(bool suite = true) {
        if (fini) return; fini = true; CompositionTarget.Rendering -= Image; Vols.Remove(this);
        foreach (var v in tranches) DwmUnregisterThumbnail(v); if (f != IntPtr.Zero) DestroyWindow(f);
        Noter($"fini : {images} images, le dessin le plus lent {lent:0.0} ms");
        if (suite && sortie && !rendu) { rendu = true; apres?.Invoke(); }
        Programme.ChaqueDock(d => d.Reveiller());             // la miniature prend la suite
      }
    }
  }
}
