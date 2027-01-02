using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;

namespace Limpide {
  /// <summary>
  /// Les programmes qui ont une allure louche. Ce sont des indices, pas un antivirus : le verdict vient de celui de Windows, et la suppression passe par la Corbeille.
  /// Ne rien utiliser ici qui charge l'interface de Limpide : le gardien s'en sert.
  /// </summary>
  static class Suspects {
    /// <summary>Ce qu'on sait d'un programme. Signataire vide : pas de signature valable.</summary>
    public class Faits { public string Exe, Signataire; public bool DuWeb, Cache, Demarre, Travaille; }
    public class Avis { public int Points; public string Pourquoi = ""; public bool Suspect => Points >= 5; public bool Louche => Points >= 3; }

    // Ceux dont les virus prennent le nom, et qui ne vivent que dans le dossier de Windows
    static readonly string[] DeWindows = { "svchost", "csrss", "lsass", "winlogon", "services", "smss", "wininit", "explorer", "dwm", "taskhostw", "spoolsv", "conhost", "sihost", "ctfmon", "fontdrvhost", "runtimebroker", "dllhost", "audiodg", "searchindexer", "logonui", "userinit", "lsaiso" };
    static readonly string Win = Environment.GetFolderPath(Environment.SpecialFolder.Windows).TrimEnd('\\') + "\\";
    static bool Dans(string p, string d) => !string.IsNullOrEmpty(d) && p.StartsWith(d.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase);
    static bool DansWindows(string p) => Dans(p, Win) && !Dans(p, Win + "Temp") && !Dans(p, Win + "Tasks") && !Dans(p, Win + "Tracing");
    static bool Passager(string p) {
      var d = Path.GetDirectoryName(p) ?? ""; string F(Environment.SpecialFolder x) => Environment.GetFolderPath(x);
      return Dans(p, Path.GetTempPath()) || Dans(p, Path.Combine(F(Environment.SpecialFolder.LocalApplicationData), "Temp")) || Dans(p, Win + "Temp") || Dans(p, Win + "Tasks") || Dans(p, Win + "Tracing") || p.IndexOf("\\$Recycle.Bin\\", StringComparison.OrdinalIgnoreCase) >= 0 || Dans(p, Path.GetDirectoryName(F(Environment.SpecialFolder.CommonDocuments)))
        || new[] { F(Environment.SpecialFolder.ApplicationData), F(Environment.SpecialFolder.LocalApplicationData), F(Environment.SpecialFolder.CommonApplicationData) }.Any(x => d.TrimEnd('\\').Equals(x.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase));
    }
    /// <summary>Une lettre changée, en trop, en moins, ou deux lettres inversées.</summary>
    internal static bool Presque(string a, string b) {
      if (a == b || Math.Abs(a.Length - b.Length) > 1) return false; int i = 0; while (i < a.Length && i < b.Length && a[i] == b[i]) i++; int j = 0; while (j < a.Length - i && j < b.Length - i && a[a.Length - 1 - j] == b[b.Length - 1 - j]) j++;
      int x = a.Length - i - j, y = b.Length - i - j; return Math.Max(x, y) <= 1 || x == 2 && y == 2 && a[i] == b[i + 1] && a[i + 1] == b[i];
    }
    public static Avis Juger(Faits f) {
      var a = new Avis(); if (string.IsNullOrEmpty(f.Exe) || DansWindows(f.Exe)) return a; var l = new List<string>(); void P(int n, string t) { a.Points += n; if (t != null) l.Add(t); }
      var nom = Path.GetFileNameWithoutExtension(f.Exe).ToLowerInvariant(); bool signe = !string.IsNullOrEmpty(f.Signataire);
      if (DeWindows.Contains(nom) && !(signe && f.Signataire.StartsWith("Microsoft"))) P(5, "se fait passer pour un programme de Windows");
      if (Regex.IsMatch(f.Exe, @"\.(pdf|docx?|xlsx?|pptx?|jpe?g|png|gif|txt|mp[34]|avi|zip|rar)\s*\.(exe|scr|com|pif)$", RegexOptions.IgnoreCase)) P(5, "se déguise en document");
      if (!signe) {
        P(1, null); if (DeWindows.Any(x => x.Length > 4 && Presque(nom, x))) P(Passager(f.Exe) || f.Demarre ? 4 : 1, "a presque le nom d'un programme de Windows"); if (Passager(f.Exe)) P(2, "tourne depuis un dossier de passage"); if (f.Cache) P(2, "son fichier est caché");
        if (f.Travaille) P(Passager(f.Exe) || f.Cache || f.Demarre ? 2 : 1, "travaille beaucoup sans rien montrer"); if (f.Demarre) P(1, "s'ouvre avec Windows"); if (f.DuWeb) P(1, "vient d'Internet"); if (a.Louche && l.Count < 2) l.Add("n'est pas signé");
      }
      if (a.Louche) a.Pourquoi = string.Join(" et ", l.Take(2)); return a;       // les deux plus parlants, le plus grave d'abord
    }

    public static Faits Relever(string exe, bool travaille, ICollection<string> demarrage) {
      var f = new Faits { Exe = exe, Travaille = travaille, Demarre = demarrage.Contains(exe) }; if (DansWindows(exe)) return f; try { f.Cache = (File.GetAttributes(exe) & FileAttributes.Hidden) != 0; } catch { } f.DuWeb = GetFileAttributesW(exe + ":Zone.Identifier") != uint.MaxValue;
      if (Juger(f).Louche) f.Signataire = Signe(exe); return f;       // lire tout le fichier pour sa signature, seulement si le reste est déjà louche
    }
    public static HashSet<string> Demarrages() { var l = new HashSet<string>(StringComparer.OrdinalIgnoreCase); try { foreach (var x in Demarrage.Lister()) if (x.Actif) l.Add(x.Exe); } catch { } return l; }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern uint GetFileAttributesW(string p);

    // ---- Signature ----
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct FICHIER { public int taille; public string chemin; public IntPtr h, sujet; }
    [StructLayout(LayoutKind.Sequential)] struct CONFIANCE { public int taille; public IntPtr a, b; public int ui, revocation, genre; public IntPtr fichier; public int action; public IntPtr etat, url; public int drapeaux, contexte; public IntPtr reglages; }
    [DllImport("wintrust.dll")] static extern int WinVerifyTrust(IntPtr h, ref Guid action, ref CONFIANCE d);
    /// <summary>Le nom du signataire, seulement si Windows confirme la signature.</summary>
    internal static string Signe(string c) {
      var f = new FICHIER { chemin = c }; f.taille = Marshal.SizeOf(f); var p = Marshal.AllocHGlobal(f.taille); Marshal.StructureToPtr(f, p, false); try { var g = new Guid("00AAC56B-CD44-11D0-8CC2-00C04FC295EE"); var d = new CONFIANCE { ui = 2, genre = 1, fichier = p, action = 1, drapeaux = 0x10 }; d.taille = Marshal.SizeOf(d); int r = WinVerifyTrust(new IntPtr(-1), ref g, ref d); d.action = 2; WinVerifyTrust(new IntPtr(-1), ref g, ref d); if (r != 0) return null; using (var x = new X509Certificate2(X509Certificate.CreateFromSignedFile(c))) return x.GetNameInfo(X509NameType.SimpleName, false); } catch { return null; } finally { Marshal.DestroyStructure(p, typeof(FICHIER)); Marshal.FreeHGlobal(p); }
    }

    // ---- L'antivirus de Windows ----
    static string Antivirus() {
      try { var d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Microsoft\Windows Defender\Platform"); var v = Directory.Exists(d) ? Directory.GetDirectories(d).Select(x => Path.Combine(x, "MpCmdRun.exe")).Where(File.Exists).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).LastOrDefault() : null; if (v != null) return v; } catch { }
      var p = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Windows Defender\MpCmdRun.exe"); return File.Exists(p) ? p : null;
    }
    internal static bool? Lire(int code, string dit) => Regex.IsMatch(dit ?? "", @"found [1-9]\d* threat", RegexOptions.IgnoreCase) ? true : code == 0 ? false : (bool?)null;
    /// <summary>Vrai : un virus. Faux : rien trouvé. Null : l'antivirus n'a pas répondu, ou ce n'est pas celui de Windows. Il regarde seulement, et ne touche à rien.</summary>
    public static bool? Verifier(string exe) {
      var m = Antivirus(); if (m == null || exe.Contains("\"")) return null;
      using (var p = Process.Start(new ProcessStartInfo(m, "-Scan -ScanType 3 -File \"" + exe + "\" -DisableRemediation") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true })) { var t = p.StandardOutput.ReadToEndAsync(); if (!p.WaitForExit(120000)) { try { p.Kill(); } catch { } return null; } return Lire(p.ExitCode, t.Result); }
    }

    // ---- Ceux à qui l'utilisateur fait confiance, tant que leur fichier ne change pas ----
    static string Liste => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Limpide", "confiance.txt");
    static string Empreinte(string exe) { var f = new FileInfo(exe); return exe.ToLowerInvariant() + "|" + f.Length + "|" + f.LastWriteTimeUtc.Ticks; }
    public static bool Sur(string exe) { try { return File.Exists(Liste) && File.ReadAllLines(Liste).Contains(Empreinte(exe)); } catch { return false; } }
    public static void Croire(string exe) { Directory.CreateDirectory(Path.GetDirectoryName(Liste)); File.AppendAllText(Liste, Empreinte(exe) + "\r\n"); }

    // ---- Supprimer ----
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct OPERATION { public IntPtr h; public uint quoi; public string de, vers; public ushort drapeaux; public int annule; public IntPtr noms; public string titre; }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHFileOperationW(ref OPERATION o);
    /// <summary>Jamais rien dans le dossier de Windows, quel que soit l'avis.</summary>
    public static bool Supprimable(string exe) => !string.IsNullOrEmpty(exe) && Path.IsPathRooted(exe) && !DansWindows(exe);
    /// <summary>Une fois le programme arrêté : il ne s'ouvre plus avec Windows, et son fichier va dans la Corbeille.</summary>
    public static bool Jeter(string exe) {
      if (!Supprimable(exe)) return false; try { foreach (var x in Demarrage.Lister()) if (!x.Machine && x.Actif && string.Equals(x.Exe, exe, StringComparison.OrdinalIgnoreCase)) Demarrage.Ecrire(false, x.Genre, x.Nom, false); } catch { }
      for (int i = 0; i < 6 && File.Exists(exe); i++) { var o = new OPERATION { quoi = 3, de = exe + "\0", drapeaux = 0x40 | 0x10 | 4 | 0x400 | 0x4000 }; SHFileOperationW(ref o); if (File.Exists(exe)) System.Threading.Thread.Sleep(400); }       // Windows met un instant à lâcher le fichier d'un programme arrêté
      return !File.Exists(exe);
    }
  }
}
