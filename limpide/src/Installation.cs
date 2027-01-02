using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using Microsoft.Win32;

namespace Limpide {
  /// <summary>Installation pour le compte courant, sans droits administrateur.</summary>
  static class Installation {
    const string DESINST = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Limpide";
    public static string Ici => Assembly.GetExecutingAssembly().Location;
    public static readonly string Cible = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Limpide\Limpide.exe");
    public static bool Portable;                     // --portable : tourne où il est, n'installe rien
    public static bool Installe => string.Equals(Ici, Cible, StringComparison.OrdinalIgnoreCase);
    public static string Exe => Portable || !File.Exists(Cible) ? Ici : Cible;
    static string Raccourci => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Limpide.lnk");

    public static bool Pareil() { try { return File.ReadAllBytes(Ici).SequenceEqual(File.ReadAllBytes(Cible)); } catch { return false; } }

    /// <summary>Celui qui est installé a pu se mettre à jour entre-temps : un vieux téléchargement ne doit pas le faire reculer.</summary>
    public static bool PlusVieux() { try { return Depasse(Version.Parse(FileVersionInfo.GetVersionInfo(Cible).FileVersion), Assembly.GetExecutingAssembly().GetName().Version); } catch { return false; } }
    /// <summary>Les versions d'avant la 1.0 portaient des numéros plus grands : elles finissent par 0, et ne comptent pas.</summary>
    public static bool Depasse(Version posee, Version moi) => posee.Revision > 0 && posee > moi;

    public static void Copier() {
      Directory.CreateDirectory(Path.GetDirectoryName(Cible));
      var octets = File.ReadAllBytes(Ici);
      for (int i = 0; ; i++) try { File.WriteAllBytes(Cible, octets); break; } catch (IOException) when (i < 25) { Thread.Sleep(200); }   // l'ancienne version finit de se fermer
      try {
        var l = Com.Creer("WScript.Shell").Appel("CreateShortcut", Raccourci);
        l.Poser("TargetPath", Cible); l.Poser("Description", "Un bureau Windows plus simple"); l.Appel("Save");
      } catch (Exception e) { Journal.Note("raccourci", e); }
      using (var k = Registry.CurrentUser.CreateSubKey(DESINST)) {
        k.SetValue("DisplayName", "Limpide"); k.SetValue("DisplayIcon", Cible); k.SetValue("Publisher", "MyBlackWhite"); k.SetValue("DisplayVersion", Maj.Nom);
        k.SetValue("UninstallString", "\"" + Cible + "\" --desinstaller"); k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1); k.SetValue("EstimatedSize", octets.Length / 1024);
      }
    }

    public static bool Confirmer() => MessageBox.Show("Désinstaller Limpide ?\nLa barre des tâches et les réglages d'origine de Windows seront remis.", "Limpide", MessageBoxButton.OKCancel, MessageBoxImage.Question, MessageBoxResult.Cancel) == MessageBoxResult.OK;

    public static void Desinstaller(bool oui) {
      if (!oui && !Confirmer()) return;
      if (Avance.Touche && !Avance.Demander("rendre").Result && !oui &&
        MessageBox.Show("Les réglages avancés n'ont pas été remis : il faut accepter la demande de Windows.\nDésinstaller quand même, en les laissant ?", "Limpide", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
      Programme.Achever();
      BarreWindows.Rendre(); Reglage.ToutRendre(); Fonds.Rendre(); Demarrage.Limpide = false;
      try { File.Delete(Raccourci); } catch { } ParDefaut.Oublier();
      Registry.CurrentUser.DeleteSubKeyTree(DESINST, false);
      try { Directory.Delete(Config.Dossier, true); } catch { }
      if (Installe)     // un programme ne peut pas s'effacer lui-même : cmd attend puis le fait
        Process.Start(new ProcessStartInfo("cmd.exe", $"/c ping -n 4 127.0.0.1 >nul & del /q \"{Cible}\" \"{Cible}.ancien\" & rmdir \"{Path.GetDirectoryName(Cible)}\"") { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetTempPath() });
    }
  }
}
