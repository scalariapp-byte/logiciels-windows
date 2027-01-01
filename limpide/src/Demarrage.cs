using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace Limpide {
  /// <summary>Un programme lancé à l'ouverture de Windows. Même interrupteur que le Gestionnaire des tâches : rien n'est effacé.</summary>
  class Lancement {
    public string Nom, Commande, Genre; public bool Machine, Actif;   // Genre : Run, Run32 ou StartupFolder
    public string Exe => Demarrage.Executable(Commande);
  }

  static class Demarrage {
    const string RUN = @"Software\Microsoft\Windows\CurrentVersion\Run", RUN32 = @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run",
                 OK = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\";
    static RegistryKey Ruche(bool machine) => RegistryKey.OpenBaseKey(machine ? RegistryHive.LocalMachine : RegistryHive.CurrentUser, Environment.Is64BitOperatingSystem ? RegistryView.Registry64 : RegistryView.Default);

    public static List<Lancement> Lister() {
      var l = new List<Lancement>();
      Registre(l, false, RUN, "Run"); Registre(l, true, RUN, "Run"); Registre(l, true, RUN32, "Run32");
      Dossier(l, false, Environment.SpecialFolder.Startup); Dossier(l, true, Environment.SpecialFolder.CommonStartup);
      return l.Where(x => x.Nom != "Limpide").OrderBy(x => x.Nom, StringComparer.CurrentCultureIgnoreCase).ToList();
    }
    static void Registre(List<Lancement> l, bool machine, string cle, string genre) {
      try { using (var r = Ruche(machine)) using (var k = r.OpenSubKey(cle)) if (k != null) foreach (var n in k.GetValueNames()) if (n != "")
        l.Add(new Lancement { Nom = n, Commande = k.GetValue(n)?.ToString() ?? "", Genre = genre, Machine = machine, Actif = EstActif(machine, genre, n) }); } catch { }
    }
    static void Dossier(List<Lancement> l, bool machine, Environment.SpecialFolder d) {
      try { foreach (var f in Directory.GetFiles(Environment.GetFolderPath(d))) if (!f.EndsWith("desktop.ini", StringComparison.OrdinalIgnoreCase))
        l.Add(new Lancement { Nom = Path.GetFileName(f), Commande = "\"" + f + "\"", Genre = "StartupFolder", Machine = machine, Actif = EstActif(machine, "StartupFolder", Path.GetFileName(f)) }); } catch { }
    }
    static bool EstActif(bool machine, string genre, string nom) {
      using (var r = Ruche(machine)) using (var k = r.OpenSubKey(OK + genre)) return !(k?.GetValue(nom) is byte[] b) || b.Length == 0 || (b[0] & 1) == 0;
    }

    public static void Ecrire(bool machine, string genre, string nom, bool actif) {
      if (genre != "Run" && genre != "Run32" && genre != "StartupFolder") throw new ArgumentException("genre");
      var b = new byte[12]; b[0] = (byte)(actif ? 2 : 3);
      if (!actif) BitConverter.GetBytes(DateTime.UtcNow.ToFileTimeUtc()).CopyTo(b, 4);
      using (var r = Ruche(machine)) using (var k = r.CreateSubKey(OK + genre)) k.SetValue(nom, b, RegistryValueKind.Binary);
    }

    /// <summary>Renvoie false si Windows a refusé (demande d'autorisation annulée).</summary>
    public static async Task<bool> Changer(Lancement x, bool actif) {
      try {
        if (!x.Machine) Ecrire(false, x.Genre, x.Nom, actif);
        else {   // réglage commun à tous les comptes : Windows demande l'autorisation
          var a = $"--demarrage {x.Genre} {(actif ? 1 : 0)} {Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(x.Nom))}";
          using (var p = Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, a) { Verb = "runas", UseShellExecute = true })) await Task.Run(() => p.WaitForExit());
        }
      } catch (Exception e) { Journal.Note("démarrage", e); }
      x.Actif = EstActif(x.Machine, x.Genre, x.Nom);
      return x.Actif == actif;
    }

    public static string Executable(string c) {
      c = Environment.ExpandEnvironmentVariables(c ?? "").Trim();
      if (c.StartsWith("\"")) { int f = c.IndexOf('"', 1); return f > 0 ? c.Substring(1, f - 1) : c.Trim('"'); }
      int i = c.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
      return i > 0 ? c.Substring(0, i + 4) : c;
    }

    // ---- Limpide lui-même ----
    public static bool Limpide {
      get { using (var k = Registry.CurrentUser.OpenSubKey(RUN)) return k?.GetValue("Limpide") != null && EstActif(false, "Run", "Limpide"); }
      set {
        using (var k = Registry.CurrentUser.CreateSubKey(RUN)) if (value) k.SetValue("Limpide", "\"" + Installation.Exe + "\" --discret"); else k.DeleteValue("Limpide", false);
        using (var k = Registry.CurrentUser.OpenSubKey(OK + "Run", true)) k?.DeleteValue("Limpide", false);
      }
    }
  }
}
