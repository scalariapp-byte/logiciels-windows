using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace Limpide {
  /// <summary>Décode la vidéo H.264 du téléphone avec le décodeur de Windows (Media Foundation), et la donne en images prêtes à afficher. Si l'affichage est en retard, seule la dernière image compte.</summary>
  sealed class Video : IDisposable {
    [DllImport("mfplat.dll")] static extern int MFStartup(int v, int f); [DllImport("mfplat.dll")] static extern int MFCreateMediaType(out IntPtr t); [DllImport("mfplat.dll")] static extern int MFCreateSample(out IntPtr s); [DllImport("mfplat.dll")] static extern int MFCreateMemoryBuffer(int n, out IntPtr b);
    [DllImport("ole32.dll")] static extern int CoCreateInstance(ref Guid c, IntPtr o, int ctx, ref Guid i, out IntPtr p);
    [DllImport("ole32.dll")] static extern int CoInitializeEx(IntPtr a, int b);
    static Guid DECODEUR = new Guid("62CE7E72-4C71-4d20-B15D-452831A87D9D"), ITRANSFORM = new Guid("bf94c121-5b05-4e6f-8000-ba598961414d"), GENRE = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f"), SORTE = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5"), TAILLE = new Guid("1652c33d-d6b2-4012-b834-72030849a37d"), BALAYAGE = new Guid("e2724bb8-e676-4806-b4b2-a8d6efb44ccd"), COULEURS = new Guid("3e23d450-2c75-4d25-a00e-b91670d12327"), PRESSE = new Guid("9c27891a-ed7a-40e1-88e8-b22727a024ee"),
      VIDEO = new Guid("73646976-0000-0010-8000-00AA00389B71"), H264 = new Guid("34363248-0000-0010-8000-00AA00389B71"), NV12 = new Guid("3231564E-0000-0010-8000-00AA00389B71");

    // Les objets de Windows s'appellent ici par le rang de leurs fonctions : trois interfaces de trente fonctions, dont quinze servent.
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int A0(IntPtr o); [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int A1(IntPtr o, IntPtr a); [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int AI(IntPtr o, int a); [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int AL(IntPtr o, long a); [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int AS(IntPtr o, out IntPtr a); [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int AE(IntPtr o, out int a);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int IIP(IntPtr o, int a, IntPtr b, int c); [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int IIS(IntPtr o, int a, int b, out IntPtr c); [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int IP(IntPtr o, int a, out IntPtr b); [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int IInfo(IntPtr o, int a, out INFO b);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int GI(IntPtr o, ref Guid g, int v); [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int GL(IntPtr o, ref Guid g, long v); [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int GG(IntPtr o, ref Guid g, ref Guid v); [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int LI(IntPtr o, ref Guid g, out int v); [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int LL(IntPtr o, ref Guid g, out long v); [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int LG(IntPtr o, ref Guid g, out Guid v);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Ver(IntPtr o, out IntPtr p, out int max, out int n); [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int MSG(IntPtr o, int m, IntPtr p); [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int SOR(IntPtr o, int f, int n, ref TAMPON t, out int e);
    [StructLayout(LayoutKind.Sequential)] struct INFO { public int drapeaux, taille, alignement; } [StructLayout(LayoutKind.Sequential)] struct TAMPON { public int flux; public IntPtr echantillon; public int etat; public IntPtr evenements; }
    readonly Dictionary<(IntPtr, Type), Delegate> connues = new Dictionary<(IntPtr, Type), Delegate>();
    T F<T>(IntPtr o, int rang) where T : Delegate { var p = Marshal.ReadIntPtr(Marshal.ReadIntPtr(o), rang * IntPtr.Size); if (connues.TryGetValue((p, typeof(T)), out var d)) return (T)d; var x = Marshal.GetDelegateForFunctionPointer<T>(p); connues[(p, typeof(T))] = x; return x; }
    static void Lacher(ref IntPtr p) { if (p != IntPtr.Zero) Marshal.Release(p); p = IntPtr.Zero; } static void Bien(int r) => Marshal.ThrowExceptionForHR(r);

    [DllImport("kernel32.dll")] static extern bool GetThreadTimes(IntPtr t, out long a, out long b, out long c, out long d); [DllImport("kernel32.dll")] static extern IntPtr GetCurrentThread(); public static long Cpu() { GetThreadTimes(GetCurrentThread(), out _, out _, out var c, out var d); return (c + d) / 10000; }
    public Action<int[], int, int> Image; IntPtr dec; int voulueL, voulueH, pas, lignes, couleurs; byte[] reglages = new byte[0]; bool attend = true; long temps;
    public Video() { CoInitializeEx(IntPtr.Zero, 0); Bien(MFStartup(0x20070, 0)); Creer(); atelier = new Thread(Peindre) { IsBackground = true, Name = "image du téléphone" }; atelier.Start(); }

    void Creer() {
      Lacher(ref dec); Bien(CoCreateInstance(ref DECODEUR, IntPtr.Zero, 1, ref ITRANSFORM, out dec));
      if (F<AS>(dec, 8)(dec, out var a) >= 0 && a != IntPtr.Zero) { F<GI>(a, 21)(a, ref PRESSE, 1); Lacher(ref a); }       // une image entre, une image sort : pas d'attente
      Bien(MFCreateMediaType(out var t)); try { Bien(F<GG>(t, 24)(t, ref GENRE, ref VIDEO)); Bien(F<GG>(t, 24)(t, ref SORTE, ref H264)); Bien(F<GI>(t, 21)(t, ref BALAYAGE, 2)); if (voulueL > 0) Bien(F<GL>(t, 22)(t, ref TAILLE, (long)voulueL << 32 | (uint)voulueH)); Bien(F<IIP>(dec, 15)(dec, 0, t, 0)); } finally { Lacher(ref t); }
      Sortie(); F<MSG>(dec, 23)(dec, 0x10000000, IntPtr.Zero); F<MSG>(dec, 23)(dec, 0x10000003, IntPtr.Zero); attend = true;
    }
    void Sortie() {
      for (int i = 0; F<IIS>(dec, 14)(dec, 0, i, out var t) >= 0; i++) try {
        if (F<LG>(t, 10)(t, ref SORTE, out var g) < 0 || g != NV12) continue; Bien(F<IIP>(dec, 16)(dec, 0, t, 0)); if (F<LL>(t, 8)(t, ref TAILLE, out var v) >= 0) { pas = (int)(v >> 32); lignes = (int)v; } if (F<LI>(t, 7)(t, ref COULEURS, out couleurs) < 0) couleurs = 0; return;
      } finally { Lacher(ref t); }
      throw new NotSupportedException("aucune sortie NV12");
    }

    public void Taille(int l, int h) { voulueL = l; voulueH = h; reglages = new byte[0]; Creer(); }
    public void Regler(byte[] d, int n) { reglages = new byte[n]; Buffer.BlockCopy(d, 0, reglages, 0, n); }
    /// <summary>Faux si l'image n'a pas pu être lue : il en faut une complète.</summary>
    public bool Lire(byte[] d, int debut, int n, bool complete) {
      if (attend && !complete) return false;
      try {
        // Les réglages vont avec chaque image complète : après une coupure, le décodeur repart de là
        int r = complete ? reglages.Length : 0; var b = IntPtr.Zero; var e = IntPtr.Zero; try {
          Bien(MFCreateMemoryBuffer(r + n, out b)); Bien(F<Ver>(b, 3)(b, out var p, out _, out _)); if (r > 0) Marshal.Copy(reglages, 0, p, r); Marshal.Copy(d, debut, p + r, n); F<A0>(b, 4)(b); Bien(F<AI>(b, 6)(b, r + n));
          Bien(MFCreateSample(out e)); Bien(F<A1>(e, 42)(e, b)); temps += 166667; F<AL>(e, 36)(e, temps); F<AL>(e, 38)(e, 166667);
          int x = F<IIP>(dec, 24)(dec, 0, e, 0); if (x == unchecked((int)0xC00D36B5)) { Vider(); x = F<IIP>(dec, 24)(dec, 0, e, 0); } Bien(x);
        } finally { Lacher(ref e); Lacher(ref b); }
        attend = false; Vider(); return true;
      } catch (Exception e) when (!(e is OutOfMemoryException)) { Aspiration.Noter("téléphone : image illisible, " + e.Message); Creer(); return false; }
    }
    void Vider() {
      for (int tours = 0; tours < 40; tours++) {
        Bien(F<IInfo>(dec, 7)(dec, 0, out var info)); var t = new TAMPON(); var b = IntPtr.Zero;
        try {
          if ((info.drapeaux & 0x100) == 0) { Bien(MFCreateSample(out t.echantillon)); Bien(MFCreateMemoryBuffer(Math.Max(info.taille, 1), out b)); Bien(F<A1>(t.echantillon, 42)(t.echantillon, b)); }
          int r = F<SOR>(dec, 25)(dec, 0, 1, ref t, out _); if (r == unchecked((int)0xC00D6D72)) return; if (r == unchecked((int)0xC00D6D61)) { Sortie(); continue; } Bien(r); Prendre(t.echantillon);
        } finally { Lacher(ref t.evenements); Lacher(ref b); Lacher(ref t.echantillon); }
      }
    }

    // ---- De l'image du décodeur à l'image affichée ----
    readonly object verrou = new object(); byte[] brute, prete; int bP, bL, bI, bJ, bC; bool neuve, fini; readonly Thread atelier;
    void Prendre(IntPtr e) {
      Bien(F<AS>(e, 41)(e, out var b)); try {
        Bien(F<Ver>(b, 3)(b, out var p, out _, out var n)); try {
          if (pas <= 0 || lignes <= 0 || n < pas * lignes * 3 / 2) return;
          lock (verrou) { if (brute == null || brute.Length != n) brute = new byte[n]; Marshal.Copy(p, brute, 0, n); bP = pas; bL = lignes; bI = Math.Min(voulueL, pas); bJ = Math.Min(voulueH, lignes); bC = couleurs; neuve = true; Monitor.Pulse(verrou); }
        } finally { F<A0>(b, 4)(b); }
      } finally { Lacher(ref b); }
    }
    void Peindre() {
      double conv = 0; int nb = 0; int[][] sorties = new int[2][]; int tour = 0;
      while (true) {
        int P, L, l, h, c; byte[] s; lock (verrou) { while (!neuve && !fini) Monitor.Wait(verrou); if (fini) return; neuve = false; s = brute; brute = prete; prete = s; P = bP; L = bL; l = bI; h = bJ; c = bC; }
        tour ^= 1; if (sorties[tour] == null || sorties[tour].Length != l * h) sorties[tour] = new int[l * h]; var q = System.Diagnostics.Stopwatch.StartNew(); Convertir(s, P, L, l, h, c == 1, sorties[tour]); conv += q.Elapsed.TotalMilliseconds; if (++nb % 100 == 0) { Aspiration.Noter("téléphone mesure : convertir " + (conv / 100).ToString("0.0") + " ms, fil image " + Cpu() + " ms cpu, tout " + System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds); conv = 0; } try { Image?.Invoke(sorties[tour], l, h); } catch (Exception e) { if (!fini) Journal.Note("image du téléphone", e); }
      }
    }
    /// <summary>NV12 (luminosité, puis couleurs à moitié taille) vers des points de 32 bits.</summary>
    internal static void Convertir(byte[] s, int pas, int lignes, int l, int h, bool hd, int[] o) {
      int rv = hd ? 1836 : 1634, gu = hd ? 218 : 401, gv = hd ? 546 : 832, bu = hd ? 2163 : 2066; int U(int x) => x < 0 ? 0 : x > 255 ? 255 : x;
      Parallel.For(0, h, y => {
        int a = y * pas, u = (lignes + y / 2) * pas, d = y * l;
        for (int x = 0; x < l; x += 2) {
          int cu = s[u + x] - 128, cv = s[u + x + 1] - 128, r = rv * cv + 512, g = -gu * cu - gv * cv + 512, b = bu * cu + 512, t = 1192 * (s[a + x] - 16);
          o[d + x] = unchecked((int)0xFF000000) | U(t + r >> 10) << 16 | U(t + g >> 10) << 8 | U(t + b >> 10);
          if (x + 1 < l) { t = 1192 * (s[a + x + 1] - 16); o[d + x + 1] = unchecked((int)0xFF000000) | U(t + r >> 10) << 16 | U(t + g >> 10) << 8 | U(t + b >> 10); }
        }
      });
    }
    public void Dispose() { lock (verrou) { fini = true; Monitor.Pulse(verrou); } Lacher(ref dec); connues.Clear(); }
  }

  /// <summary>Joue le son du téléphone. En avance, il attend ; en retard, il en saute un bout plutôt que de prendre du retard.</summary>
  sealed class Haut : IDisposable {
    [StructLayout(LayoutKind.Sequential, Pack = 2)] struct FORMAT { public short sorte, voies; public int parSeconde, octets; public short bloc, bits, plus; }
    [StructLayout(LayoutKind.Sequential)] struct TETE { public IntPtr donnees; public int taille, enregistres; public IntPtr a; public int etat, b; public IntPtr c, d; }
    [DllImport("winmm.dll")] static extern int waveOutOpen(out IntPtr h, int i, ref FORMAT f, IntPtr a, IntPtr b, int d); [DllImport("winmm.dll")] static extern int waveOutPrepareHeader(IntPtr h, IntPtr t, int n); [DllImport("winmm.dll")] static extern int waveOutUnprepareHeader(IntPtr h, IntPtr t, int n); [DllImport("winmm.dll")] static extern int waveOutWrite(IntPtr h, IntPtr t, int n); [DllImport("winmm.dll")] static extern int waveOutReset(IntPtr h); [DllImport("winmm.dll")] static extern int waveOutClose(IntPtr h);
    static readonly int T = Marshal.SizeOf(typeof(TETE)), ETAT = (int)Marshal.OffsetOf(typeof(TETE), "etat"); readonly Queue<(IntPtr t, int n)> file = new Queue<(IntPtr, int)>(); IntPtr h; int attente;
    public Haut() { var f = new FORMAT { sorte = 1, voies = 2, parSeconde = 48000, octets = 192000, bloc = 4, bits = 16 }; if (waveOutOpen(out h, -1, ref f, IntPtr.Zero, IntPtr.Zero, 0) != 0) h = IntPtr.Zero; }
    public void Jouer(byte[] d, int n) {
      n &= ~3; if (h == IntPtr.Zero || n == 0) return; while (file.Count > 0 && (Marshal.ReadInt32(file.Peek().t, ETAT) & 1) != 0) Rendre(); if (attente > 48000) return;       // un quart de seconde d'avance, c'est assez
      if (file.Count == 0) Poser(new byte[9600], 9600); Poser(d, n);
    }
    void Poser(byte[] d, int n) { var t = Marshal.AllocHGlobal(T + n); Marshal.Copy(d, 0, t + T, n); Marshal.StructureToPtr(new TETE { donnees = t + T, taille = n }, t, false); waveOutPrepareHeader(h, t, T); waveOutWrite(h, t, T); file.Enqueue((t, n)); attente += n; }
    void Rendre() { var x = file.Dequeue(); waveOutUnprepareHeader(h, x.t, T); Marshal.FreeHGlobal(x.t); attente -= x.n; }
    public void Dispose() { if (h == IntPtr.Zero) return; waveOutReset(h); while (file.Count > 0) Rendre(); waveOutClose(h); h = IntPtr.Zero; }
  }
}
