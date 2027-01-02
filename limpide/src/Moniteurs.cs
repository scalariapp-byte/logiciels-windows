using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;

namespace Limpide {
  /// <summary>Un écran branché : sa place en pixels et son échelle (1 = 100 %).</summary>
  sealed class Moniteur {
    public string Nom; public IntPtr M; public Natif.RECT R; public double K = 1; public bool Principal;
    public Size Taille => new Size(R.L / K, R.H / K);
    public bool Contient(int x, int y) => x >= R.Left && x < R.Right && y >= R.Top && y < R.Bottom;
  }

  static class Moniteurs {
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct INFO { public int Taille; public Natif.RECT Tout, Utile; public uint Drapeaux; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Nom; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetMonitorInfoW")] static extern bool Lire(IntPtr m, ref INFO i);
    delegate bool Voir(IntPtr m, IntPtr dc, IntPtr zone, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr zone, Voir f, IntPtr l);

    static Moniteur Lire(IntPtr m) {
      var i = new INFO { Taille = Marshal.SizeOf(typeof(INFO)) }; if (!Lire(m, ref i)) return null;
      var r = new Moniteur { M = m, Nom = i.Nom, R = i.Tout, Principal = (i.Drapeaux & 1) != 0 }; try { if (Natif.GetDpiForMonitor(m, 0, out var x, out _) == 0 && x > 0) r.K = x / 96.0; } catch { }
      return r;
    }
    /// <summary>Le principal d'abord, puis de gauche à droite.</summary>
    public static List<Moniteur> Tous() {
      var l = new List<Moniteur>(); EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (m, d, z, p) => { var x = Lire(m); if (x != null) l.Add(x); return true; }, IntPtr.Zero);
      if (l.Count == 0) l.Add(Principal); return l.OrderByDescending(x => x.Principal).ThenBy(x => x.R.Left).ThenBy(x => x.R.Top).ToList();
    }
    public static Moniteur Principal => Lire(Natif.MonitorFromPoint(new Natif.POINT(), 1)) ?? new Moniteur { Nom = "", Principal = true, R = Natif.EcranPrincipal(out var k), K = k };
    /// <summary>L'écran d'une fenêtre, même réduite.</summary>
    public static Moniteur De(IntPtr h) => Lire(Fenetres.EcranDe(h)) ?? Principal;
    public static bool Existe(IntPtr m) => Lire(m) != null;
    /// <summary>Celui où est la souris : c'est là qu'on regarde.</summary>
    public static Moniteur Ici() => Natif.GetCursorPos(out var p) ? Lire(Natif.MonitorFromPoint(p, 2)) ?? Principal : Principal;
  }
}
