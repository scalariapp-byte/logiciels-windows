using System;
using System.Collections.Generic;
using System.Text;

namespace Limpide {
  /// <summary>Un QR code pour une adresse courte (134 caractères au plus) : versions 1 à 6, correction L.</summary>
  static class Qr {
    static readonly int[] Donnees = { 19, 34, 55, 80, 108, 136 }, Secours = { 7, 10, 15, 20, 26, 18 };
    public static bool[,] Faire(string texte) {
      var o = Encoding.UTF8.GetBytes(texte); int v = 0; while (v < 6 && o.Length + 2 > Donnees[v]) v++; if (v == 6) throw new ArgumentException("adresse trop longue");
      var bits = new List<bool>(); void B(int x, int n) { for (int i = n - 1; i >= 0; i--) bits.Add((x >> i & 1) == 1); } B(4, 4); B(o.Length, 8); foreach (var b in o) B(b, 8); int total = Donnees[v] * 8; for (int i = 0; i < 4 && bits.Count < total; i++) bits.Add(false); while (bits.Count % 8 != 0) bits.Add(false); for (int i = 0; bits.Count < total; i++) B(i % 2 == 0 ? 0xEC : 0x11, 8);
      var d = new byte[Donnees[v]]; for (int i = 0; i < bits.Count; i++) if (bits[i]) d[i / 8] |= (byte)(128 >> i % 8); int parts = v == 5 ? 2 : 1, dp = d.Length / parts, n0 = Secours[v]; var tout = new byte[d.Length + n0 * parts]; for (int q = 0; q < parts; q++) { var bloc = new byte[dp]; Array.Copy(d, q * dp, bloc, 0, dp); var r = Reste(bloc, n0); for (int i = 0; i < dp; i++) tout[i * parts + q] = bloc[i]; for (int i = 0; i < n0; i++) tout[d.Length + i * parts + q] = r[i]; }       // la version 6 a deux blocs entrelacés
      int t = 21 + 4 * v; var m = new bool[t, t]; var pris = new bool[t, t]; void P(int y, int x, bool n) { if (y < 0 || x < 0 || y >= t || x >= t) return; m[y, x] = n; pris[y, x] = true; }
      foreach (var (cy, cx) in new[] { (3, 3), (3, t - 4), (t - 4, 3) }) for (int y = -4; y <= 4; y++) for (int x = -4; x <= 4; x++) { int q = Math.Max(Math.Abs(x), Math.Abs(y)); P(cy + y, cx + x, q != 2 && q != 4); }
      for (int i = 8; i < t - 8; i++) { P(6, i, i % 2 == 0); P(i, 6, i % 2 == 0); } if (v > 0) { int c = t - 7; for (int y = -2; y <= 2; y++) for (int x = -2; x <= 2; x++) P(c + y, c + x, Math.Max(Math.Abs(x), Math.Abs(y)) != 1); }
      int f = 1 << 3, g = f << 10; for (int i = 14; i >= 10; i--) if ((g >> i & 1) == 1) g ^= 0x537 << (i - 10); int fo = ((f << 10) | g) ^ 0x5412;       // correction L, masque 0
      for (int i = 0; i < 15; i++) { bool n = (fo >> i & 1) == 1; if (i < 6) P(i, 8, n); else if (i < 8) P(i + 1, 8, n); else P(t - 15 + i, 8, n); if (i < 8) P(8, t - 1 - i, n); else if (i == 8) P(8, 7, n); else P(8, 14 - i, n); } P(t - 8, 8, true);
      int k = 0; bool haut = true; for (int x = t - 1; x > 0; x -= 2) { if (x == 6) x--; for (int a = 0; a < t; a++) { int y = haut ? t - 1 - a : a; for (int c = 0; c < 2; c++) if (!pris[y, x - c]) { bool b = k < tout.Length * 8 && (tout[k / 8] >> (7 - k % 8) & 1) == 1; k++; m[y, x - c] = b ^ (y + x - c) % 2 == 0; } } haut = !haut; }
      return m;
    }
    static byte[] Reste(byte[] d, int n) {
      var e = new int[512]; var l = new int[256]; for (int i = 0, x = 1; i < 255; i++) { e[i] = e[i + 255] = x; l[x] = i; x <<= 1; if (x > 255) x ^= 0x11D; } int M(int a, int b) => a == 0 || b == 0 ? 0 : e[l[a] + l[b]]; var g = new int[] { 1 };
      for (int i = 0; i < n; i++) { var h = new int[g.Length + 1]; for (int j = 0; j < g.Length; j++) { h[j] ^= g[j]; h[j + 1] ^= M(g[j], e[i]); } g = h; } var r = new int[d.Length + n]; d.CopyTo(r, 0); for (int i = 0; i < d.Length; i++) { int c = r[i]; if (c != 0) for (int j = 0; j < g.Length; j++) r[i + j] ^= M(g[j], c); } var s = new byte[n]; for (int i = 0; i < n; i++) s[i] = (byte)r[d.Length + i]; return s;
    }
  }
}
