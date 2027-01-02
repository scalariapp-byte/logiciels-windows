using System; using System.Collections.Concurrent; using System.Collections.Generic; using System.IO; using System.Linq; using System.Runtime.InteropServices; using System.Runtime.Serialization; using System.Threading; using System.Threading.Tasks; using System.Windows; using System.Windows.Controls; using System.Windows.Input; using System.Windows.Interop; using System.Windows.Media; using Microsoft.Win32.SafeHandles;

namespace Limpide {
  /// <summary>Le tuyau vers le clavier : une demande part, sa réponse revient. Les essais en branchent un faux.</summary>
  interface ITuyau : IDisposable { int Taille { get; } byte[] Echanger(byte[] demande); }

  /// <summary>Le clavier magnétique, par USB. Il porte lui-même ses réglages : ils restent quand on ferme Limpide, et même sur un autre PC.</summary>
  sealed class Usb : ITuyau {
    [StructLayout(LayoutKind.Sequential)] struct Interface { public int Taille; public Guid Genre; public int Etat; public IntPtr Reserve; }
    [StructLayout(LayoutKind.Sequential)] struct Identite { public int Taille; public ushort Marque, Modele, Version; }
    [StructLayout(LayoutKind.Sequential)] struct Capacites { public ushort Usage, Page, Recu, Envoye, Special; [MarshalAs(UnmanagedType.ByValArray, SizeConst = 27)] public ushort[] Reste; }
    [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid g);
    [DllImport("hid.dll")] static extern bool HidD_GetAttributes(SafeFileHandle h, ref Identite i);
    [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr p);
    [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr p);
    [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr p, out Capacites c);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] static extern IntPtr SetupDiGetClassDevs(ref Guid g, string e, IntPtr h, int f);
    [DllImport("setupapi.dll")] static extern bool SetupDiEnumDeviceInterfaces(IntPtr l, IntPtr d, ref Guid g, int n, ref Interface i);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr l, ref Interface i, IntPtr b, int t, out int voulu, IntPtr d);
    [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr l);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern SafeFileHandle CreateFile(string n, uint acces, uint partage, IntPtr s, uint comment, uint options, IntPtr m);

    /// <summary>Les chemins des appareils HID branchés qui portent cette marque et ce modèle.</summary>
    static List<string> Chemins(int marque, int modele) {
      var r = new List<string>(); HidD_GetHidGuid(out var g); var l = SetupDiGetClassDevs(ref g, null, IntPtr.Zero, 0x12); if (l == new IntPtr(-1)) return r; var cle = $"vid_{marque:x4}&pid_{modele:x4}";
      try {
        for (int n = 0; ; n++) {
          var i = new Interface { Taille = Marshal.SizeOf(typeof(Interface)) }; if (!SetupDiEnumDeviceInterfaces(l, IntPtr.Zero, ref g, n, ref i)) break;
          SetupDiGetDeviceInterfaceDetail(l, ref i, IntPtr.Zero, 0, out int t, IntPtr.Zero); if (t <= 0) continue; var b = Marshal.AllocHGlobal(t);
          try { Marshal.WriteInt32(b, IntPtr.Size == 8 ? 8 : 6); if (SetupDiGetDeviceInterfaceDetail(l, ref i, b, t, out _, IntPtr.Zero)) { var c = Marshal.PtrToStringUni(b + 4); if (c.IndexOf(cle, StringComparison.OrdinalIgnoreCase) >= 0) r.Add(c); } } finally { Marshal.FreeHGlobal(b); }
        }
      } finally { SetupDiDestroyDeviceInfoList(l); }
      return r;
    }
    public static bool Branche(int marque, int modele) { try { return Chemins(marque, modele).Count > 0; } catch { return false; } }
    /// <summary>Parmi les appareils du clavier (touches, multimédia, réglages), celui qui répond aux réglages.</summary>
    public static Usb Ouvrir(int marque, int modele) {
      foreach (var c in Chemins(marque, modele)) {
        var h = CreateFile(c, 0xC0000000, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero); if (h.IsInvalid) { h.Dispose(); continue; }       // les touches elles-mêmes sont réservées à Windows : on passe
        var a = new Identite { Taille = Marshal.SizeOf(typeof(Identite)) }; Capacites k = default; bool bon = HidD_GetAttributes(h, ref a) && a.Marque == marque && a.Modele == modele && HidD_GetPreparsedData(h, out var p) && Lire(p, out k);
        if (!bon || k.Page < 0xFF00 || k.Envoye < 33 || k.Recu < 33) { h.Dispose(); continue; }
        var u = new Usb(h, k.Envoye, k.Recu); try { var info = new Magnetique(u).Infos(); if (info.marque == marque && info.modele == modele) return u; } catch (IOException) { } catch (TimeoutException) { } u.Dispose();
      }
      return null;
    }
    static bool Lire(IntPtr p, out Capacites c) { try { return HidP_GetCaps(p, out c) == 0x110000; } finally { HidD_FreePreparsedData(p); } }

    readonly FileStream f; readonly int envoye; readonly BlockingCollection<byte[]> recus = new BlockingCollection<byte[]>(); volatile bool fini;
    Usb(SafeFileHandle h, int envoye, int recu) {
      this.envoye = envoye; f = new FileStream(h, FileAccess.ReadWrite, recu, true);
      Task.Run(async () => { try { while (!fini) { var b = new byte[recu]; int n = await f.ReadAsync(b, 0, b.Length).ConfigureAwait(false); if (n > 1) recus.Add(b.Skip(1).Take(n - 1).ToArray()); } } catch { } });
    }
    public int Taille => envoye - 1;
    public byte[] Echanger(byte[] d) {
      for (int essai = 0; essai < 3; essai++) {
        while (recus.TryTake(out _)) { } var b = new byte[envoye]; Array.Copy(d, 0, b, 1, d.Length); f.Write(b, 0, b.Length); f.Flush(); var q = System.Diagnostics.Stopwatch.StartNew();
        while (q.ElapsedMilliseconds < 1500) if (recus.TryTake(out var r, 200) && r.Length >= 8 && r[0] == 0x55 && r[1] == d[1]) return r;
      }
      throw new TimeoutException("Le clavier ne répond pas.");
    }
    public void Dispose() { fini = true; try { f.Dispose(); } catch { } }
  }

  /// <summary>Ce que fait une touche. Codes : ceux de la norme USB (HID) ; 0 veut dire « rien ».</summary>
  sealed class Profondeur { public double Un = 1.6, Deux = 3.0; public int Leger, Fond, Relache; public bool Tenu = true; }

  /// <summary>Lit et écrit les réglages du clavier. Chaque table est relue entière, changée à un seul endroit, renvoyée, puis relue pour vérifier.</summary>
  sealed class Magnetique {
    public const int MARQUE = 0x0C45, MODELE = 0x80DA; public const double Course = 3.3;
    const byte INFOS = 16, TOUCHES = 18, AXES = 23, ETAGES = 24, VERS = 16; const int T_TOUCHES = 512, T_AXES = 1024, T_ETAGES = 1024;       // écrire une table = le numéro de sa lecture + 16
    readonly ITuyau t; public Magnetique(ITuyau t) { this.t = t; }

    byte[] Lire(byte quoi, int taille) {
      var r = new byte[taille]; int pas = t.Taille - 8; for (int i = 0; i < taille; i += pas) { int n = Math.Min(pas, taille - i); var x = t.Echanger(Paquet(quoi, n, i, null, i + pas >= taille)); Array.Copy(x, 8, r, i, Math.Min(n, x.Length - 8)); } return r;
    }
    void Envoyer(byte quoi, byte[] v) { int pas = t.Taille - 8; for (int i = 0; i < v.Length; i += pas) { int n = Math.Min(pas, v.Length - i); t.Echanger(Paquet((byte)(quoi + VERS), n, i, v.Skip(i).Take(n).ToArray(), i + pas >= v.Length)); } }
    byte[] Paquet(byte quoi, int n, int ou, byte[] v, bool dernier) { var b = new byte[t.Taille]; b[0] = 0xAA; b[1] = quoi; b[2] = (byte)n; b[3] = (byte)ou; b[4] = (byte)(ou >> 8); b[6] = (byte)(dernier ? 1 : 0); v?.CopyTo(b, 8); return b; }
    /// <summary>Écrit, puis relit. Si le clavier n'a pas tout gardé, on lui rend ce qu'il avait.</summary>
    void Ecrire(byte quoi, byte[] avant, byte[] apres) {
      if (avant.SequenceEqual(apres)) return; Envoyer(quoi, apres); if (Lire(quoi, apres.Length).SequenceEqual(apres)) return; Envoyer(quoi, avant); throw new IOException("Le clavier a refusé ce réglage. Il garde l'ancien.");
    }
    public (int marque, int modele, double version, int precision) Infos() { var b = Lire(INFOS, 48); return (b[4] | b[5] << 8, b[6] | b[7] << 8, (b[8] & 15) / 100.0 + (b[8] >> 4) / 10.0 + b[9], b[29]); }

    // ---- Tout, d'un bloc : pour mettre de côté et remettre ----
    public byte[] Copie() => Lire(TOUCHES, T_TOUCHES).Concat(Lire(AXES, T_AXES)).Concat(Lire(ETAGES, T_ETAGES)).ToArray();
    public void Remettre(byte[] c) {
      if (c.Length != T_TOUCHES + T_AXES + T_ETAGES) throw new IOException("Cette copie est abîmée."); Ecrire(ETAGES, Lire(ETAGES, T_ETAGES), c.Skip(T_TOUCHES + T_AXES).ToArray()); Ecrire(TOUCHES, Lire(TOUCHES, T_TOUCHES), c.Take(T_TOUCHES).ToArray()); Ecrire(AXES, Lire(AXES, T_AXES), c.Skip(T_TOUCHES).Take(T_AXES).ToArray());
    }

    // ---- Une touche ----
    public sealed class Etat { public readonly Dictionary<int, int> Simples = new Dictionary<int, int>(); public readonly Dictionary<int, Profondeur> Etages = new Dictionary<int, Profondeur>(); public readonly HashSet<int> Autres = new HashSet<int>(); public readonly Dictionary<int, double> Axes = new Dictionary<int, double>(); }
    public Etat Tout() {
      var e = new Etat(); var k = Lire(TOUCHES, T_TOUCHES); var d = Lire(ETAGES, T_ETAGES); var a = Lire(AXES, T_AXES); double u = Infos().precision == 2 ? 1000 : 100;
      for (int i = 0; i < 128; i++) { int b = i * 4; if (k[b] == 2 && k[b + 2] != 0) e.Simples[i] = k[b + 2]; else if (k[b] == 8 && k[b + 1] < 64) e.Etages[i] = Decoder(d, k[b + 1]); else if (k[b] != 0) e.Autres.Add(i); int v = a[i * 8 + 2] | a[i * 8 + 3] << 8; if (v > 0) e.Axes[i] = v / u; }
      return e;
    }
    static Profondeur Decoder(byte[] d, int n) { int b = n * 16; return new Profondeur { Un = d[b] / 10.0, Deux = d[b + 1] / 10.0, Leger = d[b + 5], Fond = d[b + 7], Relache = d[b + 9], Tenu = (d[b + 12] & 0x10) != 0 || d[b + 5] == 0 && ((d[b + 13] & 0x20) != 0 || d[b + 7] == 0) }; }
    /// <summary>Quatre moments : on passe « léger », on passe « à fond », on remonte du fond, on remonte tout. Pour chacun, qui tape (bits bas) et qui reste enfoncé jusqu'au moment suivant (bits hauts).</summary>
    internal static byte[] Coder(Profondeur p) {
      int un = Math.Max(1, Math.Min((int)Math.Round(Course * 10) - 2, (int)Math.Round(p.Un * 10))), deux = Math.Max(un + 1, Math.Min((int)Math.Round(Course * 10) - 1, (int)Math.Round(p.Deux * 10))); var r = new byte[16]; r[0] = (byte)un; r[1] = (byte)deux; r[2] = (byte)deux; r[3] = (byte)un; r[5] = (byte)p.Leger; r[7] = (byte)p.Fond; r[9] = (byte)p.Relache;
      if (p.Leger != 0) if (p.Tenu) { r[12] |= 0x10; r[13] |= 0x10; r[14] |= 0x10; } else r[12] |= 0x01;
      if (p.Fond != 0) r[13] |= (byte)(p.Tenu ? 0x20 : 0x02); if (p.Relache != 0) r[15] |= 0x04; return r;
    }
    public void Regler(int touche, Profondeur p) {
      var k = Lire(TOUCHES, T_TOUCHES); var d = Lire(ETAGES, T_ETAGES); int b = touche * 4, n = k[b] == 8 && k[b + 1] < 64 ? k[b + 1] : -1;
      if (n < 0) { var pris = new HashSet<int>(Enumerable.Range(0, 128).Where(i => k[i * 4] == 8).Select(i => (int)k[i * 4 + 1])); n = Enumerable.Range(0, 64).FirstOrDefault(i => !pris.Contains(i) && d.Skip(i * 16).Take(4).All(x => x == 0)); if (pris.Contains(n) || d.Skip(n * 16).Take(4).Any(x => x != 0)) throw new IOException("Le clavier n'a plus de place : il garde 64 touches à plusieurs actions."); }
      var d2 = (byte[])d.Clone(); Coder(p).CopyTo(d2, n * 16); Ecrire(ETAGES, d, d2); var k2 = (byte[])k.Clone(); k2[b] = 8; k2[b + 1] = (byte)n; k2[b + 2] = k2[b + 3] = 0; Ecrire(TOUCHES, k, k2);
    }
    /// <summary>Une seule action ; 0 rend à la touche son rôle normal.</summary>
    public void Simple(int touche, int code) {
      var k = Lire(TOUCHES, T_TOUCHES); int b = touche * 4, n = k[b] == 8 && k[b + 1] < 64 ? k[b + 1] : -1; var k2 = (byte[])k.Clone(); k2[b] = (byte)(code == 0 ? 0 : 2); k2[b + 1] = 0; k2[b + 2] = (byte)code; k2[b + 3] = 0; Ecrire(TOUCHES, k, k2);
      if (n >= 0 && !Enumerable.Range(0, 128).Any(i => k2[i * 4] == 8 && k2[i * 4 + 1] == n)) { var d = Lire(ETAGES, T_ETAGES); var d2 = (byte[])d.Clone(); Array.Clear(d2, n * 16, 16); Ecrire(ETAGES, d, d2); }
    }
    public void Axe(IEnumerable<int> touches, double mm) { double u = Infos().precision == 2 ? 1000 : 100; int v = (int)Math.Round(Math.Max(.1, Math.Min(Course, mm)) * u); var a = Lire(AXES, T_AXES); var a2 = (byte[])a.Clone(); foreach (var i in touches) { a2[i * 8 + 2] = (byte)v; a2[i * 8 + 3] = (byte)(v >> 8); } Ecrire(AXES, a, a2); }
  }

  /// <summary>Un faux clavier, pour les essais : il garde ses tables en mémoire et répond comme le vrai.</summary>
  sealed class FauxClavier : ITuyau {
    public readonly Dictionary<int, byte[]> Tables = new Dictionary<int, byte[]> { { 16, new byte[48] }, { 18, new byte[512] }, { 23, new byte[1024] }, { 24, new byte[1024] } }; public int Taille { get; } public int Refuse = -1, Ecrits;
    public FauxClavier(int taille = 64) { Taille = taille; var i = Tables[16]; i[4] = 0x45; i[5] = 0x0C; i[6] = 0xDA; i[7] = 0x80; i[8] = 0x12; i[9] = 1; for (int n = 0; n < 128; n++) { Tables[23][n * 8] = 1; Tables[23][n * 8 + 2] = 120; Tables[23][n * 8 + 4] = 10; Tables[23][n * 8 + 6] = 10; } }
    public byte[] Echanger(byte[] d) {
      if (d.Length != Taille || d[0] != 0xAA) throw new IOException("demande mal formée"); var r = new byte[Taille]; Array.Copy(d, r, 8); r[0] = 0x55; int ou = d[3] | d[4] << 8;
      if (Tables.TryGetValue(d[1], out var t)) Array.Copy(t, ou, r, 8, d[2]); else if (Tables.TryGetValue(d[1] - 16, out t)) { Ecrits++; if (Refuse != d[1] - 16) Array.Copy(d, 8, t, ou, d[2]); } else throw new TimeoutException(); return r;
    }
    public void Dispose() { }
  }
}
