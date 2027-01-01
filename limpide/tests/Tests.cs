using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Limpide;
using Microsoft.Win32;

/// <summary>Vérifie ce qui pourrait abîmer un PC : suppressions, registre, config. Sort avec 1 au moindre échec.</summary>
static class Tests {
  static int echecs, n;
  static void Ok(bool v, string quoi) { n++; if (!v) echecs++; Console.WriteLine((v ? "ok      " : "ECHEC   ") + quoi); }

  static int Main() {
    Config.Dossier = Path.Combine(Path.GetTempPath(), "limpide-tests-config"); if (Directory.Exists(Config.Dossier)) Directory.Delete(Config.Dossier, true); Config.Oublier();
    foreach (var t in new Action[] { Calculs, Suppressions, ReglagesReversibles, ReglagesAvances, Lancements, Icones, Consommation, Configuration, Recherches }) try { t(); } catch (Exception e) { Ok(false, t.Method.Name + " : " + e); }
    Console.WriteLine($"{n - echecs}/{n} réussis");
    return echecs == 0 ? 0 : 1;
  }

  static void Calculs() {
    foreach (var c in new[] { ("2+3*4", 14.0), ("(2+3)*4", 20), ("12,5 x 2", 25), ("20% de 80", 16), ("-3+5", 2), ("2^3^2", 512), ("-2^2", -4), ("10/4", 2.5), ("7 × 6 =", 42), ("200-10%", 199.9) }) Ok(Calcul.Essayer(c.Item1, out var r) && Math.Abs(r - c.Item2) < 1e-9, $"calcul {c.Item1} = {c.Item2}");
    foreach (var c in new[] { "chrome", "42", "", "1/0", "2+", "(2", "c++", "1.2.3+1", "excel 2+", "2()" }) Ok(!Calcul.Essayer(c, out _), $"pas un calcul : « {c} »");
  }

  static void Suppressions() {
    var d = Path.Combine(Path.GetTempPath(), "limpide-tests-" + Guid.NewGuid()); var dehors = d + "-dehors"; var vieux = DateTime.UtcNow.AddDays(-5);
    void F(string p, int t, bool v) { Directory.CreateDirectory(Path.GetDirectoryName(p)); File.WriteAllBytes(p, new byte[t]); if (v) { File.SetCreationTimeUtc(p, vieux); File.SetLastWriteTimeUtc(p, vieux); } }
    F(d + @"\vieux.tmp", 1000, true); F(d + @"\recent.tmp", 500, false); F(d + @"\sous\vieux.tmp", 2000, true); F(d + @"\ouvert.tmp", 300, true); F(d + @"\lecture.tmp", 50, true); F(dehors + @"\precieux.txt", 9000, true);
    File.SetAttributes(d + @"\lecture.tmp", FileAttributes.ReadOnly);
    foreach (var x in new[] { d + @"\sous" }) { Directory.SetCreationTimeUtc(x, vieux); Directory.SetLastWriteTimeUtc(x, vieux); }
    using (var p = Process.Start(new ProcessStartInfo("cmd.exe", $"/c mklink /J \"{d}\\lien\" \"{dehors}\"") { UseShellExecute = false, CreateNoWindow = true })) p.WaitForExit();
    bool lien = Directory.Exists(d + @"\lien") && (new DirectoryInfo(d + @"\lien").Attributes & FileAttributes.ReparsePoint) != 0;
    var jour = TimeSpan.FromDays(1);
    Ok(Nettoyage.Parcourir(d, jour, false) == 3350, "mesure : seuls les vieux fichiers comptent, sans suivre les liens");
    Ok(File.Exists(d + @"\vieux.tmp"), "mesurer ne supprime rien");
    using (File.Open(d + @"\ouvert.tmp", FileMode.Open, FileAccess.Read, FileShare.None)) Ok(Nettoyage.Parcourir(d, jour, true) == 3050, "le total ne compte que ce qui est vraiment supprimé");
    Ok(!File.Exists(d + @"\vieux.tmp") && !Directory.Exists(d + @"\sous") && !File.Exists(d + @"\lecture.tmp"), "vieux fichiers et dossiers vidés supprimés");
    Ok(File.Exists(d + @"\recent.tmp") && File.Exists(d + @"\ouvert.tmp"), "fichier récent et fichier ouvert gardés");
    Ok(File.Exists(dehors + @"\precieux.txt"), lien ? "fichier derrière un lien intact" : "fichier voisin intact (lien non créé ici)");
    Ok(Nettoyage.Parcourir(d + @"\absent", jour, true) == 0, "dossier absent : rien");
    if (lien) Directory.Delete(d + @"\lien"); Directory.Delete(d, true); Directory.Delete(dehors, true);
    var s = Nettoyage.Postes().Where(p => !p.Corbeille).SelectMany(p => p.Dossiers).ToList();
    Ok(s.All(x => x.Length > 12 && (x.IndexOf("Temp", StringComparison.OrdinalIgnoreCase) >= 0 || x.IndexOf("Cache", StringComparison.OrdinalIgnoreCase) >= 0 || x.Contains("CrashDumps") || x.Contains("WER"))), "on ne vise que Temp, caches et rapports : " + string.Join(" ; ", s));
    Ok(Nettoyage.Lisible(1536) == "1" + System.Globalization.CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator + "5 Ko" && Nettoyage.Lisible(0) == "0 o", "tailles lisibles");
  }

  static string Etat(Valeur v) { var x = v.Lire(); return x == null ? "absent" : x.GetType().Name + ":" + x; }
  static void ReglagesReversibles() {
    foreach (var r in Reglage.Tous) {
      var avant = r.Valeurs.Select(Etat).ToList(); bool actif = r.Actif;
      if (!actif) {
        r.Mettre(true); Ok(r.Actif, r.Titre + " : activé");
        r.Mettre(false); Ok(!r.Actif && r.Valeurs.Select(Etat).SequenceEqual(avant), r.Titre + " : valeurs d'origine remises");
      }
      r.Mettre(true); r.Mettre(true); Reglage.ToutRendre();
      Ok(r.Valeurs.Select(Etat).SequenceEqual(avant), r.Titre + " : « tout remettre » rend l'origine, même activé deux fois");
      if (!actif && r.CleCreee != null) using (var k = Registry.CurrentUser.OpenSubKey(r.CleCreee)) Ok(k == null, r.Titre + " : clé créée retirée");
    }
    Ok(Config.I.Origines.Count == 0, "aucune valeur d'origine oubliée");
  }

  static void ReglagesAvances() {
    Ok(!Avance.Executer("inconnu=1") && !Avance.Executer("") && !Avance.Executer("edge"), "avancé : une demande inconnue est refusée");
    if (!new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent()).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator)) { Console.WriteLine("info    réglages avancés non essayés : il faut être administrateur"); return; }
    foreach (var r in Avance.Tous) {
      var avant = r.Valeurs.Select(Etat).ToList(); bool actif = r.Actif;
      if (r.Commande != null) { Ok(Avance.Executer(r.Id + "=1") && r.Actif, r.Titre + " : activé"); Avance.ToutRendre(); Console.WriteLine("info    " + r.Titre + " : " + string.Join(",", avant) + " > " + string.Join(",", r.Valeurs.Select(Etat))); continue; }   // une machine virtuelle ne sait pas toujours la rallumer
      if (!actif) {
        Ok(Avance.Executer(r.Id + "=1") && Avance.Touche, r.Titre + " : activé");
        Ok(Avance.Executer(r.Id + "=0") && r.Valeurs.Select(Etat).SequenceEqual(avant), r.Titre + " : valeurs d'origine remises");
      }
      Avance.Mettre(r, true); Avance.Mettre(r, true); Ok(Avance.Executer("rendre") && r.Valeurs.Select(Etat).SequenceEqual(avant), r.Titre + " : « tout remettre » rend l'origine, même activé deux fois");
    }
    Ok(!Avance.Touche, "avancé : aucune valeur d'origine oubliée");
  }

  static void Icones() {
    List<(string nom, System.Windows.Media.Imaging.BitmapSource i)> l = null;
    var t = new System.Threading.Thread(() => l = Applis.DuSysteme().Select(a => (a.Nom, Applis.ImageDe(a.Id) as System.Windows.Media.Imaging.BitmapSource)).ToList()); t.SetApartmentState(System.Threading.ApartmentState.STA); t.Start(); t.Join();
    Ok(l.Count > 0 && l.All(x => x.i != null), $"chaque appli a une image ({l.Count} applis)");
    var vraies = l.Where(x => !ReferenceEquals(x.i, Applis.DeRechange)).ToList(); Console.WriteLine($"info    icônes : {vraies.Count} propres à l'appli sur {l.Count}, dont {vraies.Count(x => x.i.PixelWidth >= 128)} en 128 points ou plus ; sans : {string.Join(", ", l.Except(vraies).Select(x => x.nom))} ; petites : {string.Join(", ", vraies.Where(x => x.i.PixelWidth < 128).Select(x => x.nom + " " + x.i.PixelWidth))}");
    Ok(vraies.Count >= l.Count * .9, "au moins 9 applis sur 10 ont leur propre icône");
  }

  static void Consommation() {
    var c = new Conso(); var fin = DateTime.Now.AddSeconds(2); var brule = new System.Threading.Thread(() => { while (DateTime.Now < fin) { } }); brule.Start();
    var l = c.Lire(true, 500); var image = Path.GetFileName(typeof(Tests).Assembly.Location); var moi = l.SingleOrDefault(x => x.Image == image); brule.Join();
    Ok(moi != null && moi.Octets > 1000000 && moi.Cpu > 1 && moi.Cpu <= 101, $"consommation : ce programme est vu ({moi?.Octets / 1048576} Mo, {moi?.Cpu:0} %)");
    using (var ping = Process.Start(new ProcessStartInfo("ping.exe", "-n 60 127.0.0.1") { UseShellExecute = false, CreateNoWindow = true })) { System.Threading.Thread.Sleep(500); var g = c.Lire(false, 1000).Single(x => x.Pids.Contains(ping.Id)); g.Pids = new List<long> { ping.Id }; var faux = new Gourmand { Image = "autre.exe", Pids = g.Pids }; Conso.Arreter(faux); Ok(!ping.HasExited, "arrêter : un numéro repris par un autre programme est épargné"); Ok(Conso.Arreter(g) && ping.WaitForExit(3000), "arrêter : un programme caché s'arrête"); }
    var m = c.Lire(false, 6); Ok(m.Count == 6 && m.SequenceEqual(m.OrderByDescending(x => x.Octets)) && m.All(x => !string.IsNullOrEmpty(x.Nom)), "consommation : " + string.Join(" ; ", m.Select(x => x.Nom + " " + Nettoyage.Lisible(x.Octets))));
    Ok(l.Any(x => x.Image == "System") && l.Any(x => x.Image == "svchost.exe" && x.Nombre > 3), "consommation : les processus de Windows sont comptés aussi"); Ok(l.Sum(x => x.Cpu) <= 110, "consommation : le total du processeur tient dans 100 %");
  }

  static void Lancements() {
    const string RUN = @"Software\Microsoft\Windows\CurrentVersion\Run", OK = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run", NOM = "LimpideEssai é";
    using (var k = Registry.CurrentUser.CreateSubKey(RUN)) k.SetValue(NOM, "\"C:\\Program Files\\x\\y.exe\" -a");
    try {
      Lancement L() => Demarrage.Lister().Single(x => x.Nom == NOM);
      Ok(L().Actif && L().Exe == @"C:\Program Files\x\y.exe", "démarrage : programme vu, actif");
      Ok(Demarrage.Changer(L(), false).Result && !L().Actif, "démarrage : coupé");
      using (var k = Registry.CurrentUser.OpenSubKey(RUN)) Ok(k.GetValue(NOM) != null, "démarrage : la commande n'est pas effacée");
      Ok(Demarrage.Changer(L(), true).Result && L().Actif, "démarrage : remis");
      Ok(Demarrage.Executable(@"C:\a b\c.exe /x") == @"C:\a b\c.exe", "démarrage : chemin sans guillemets");
    } finally { using (var k = Registry.CurrentUser.OpenSubKey(RUN, true)) k.DeleteValue(NOM, false); using (var k = Registry.CurrentUser.OpenSubKey(OK, true)) k?.DeleteValue(NOM, false); }
  }

  static void Configuration() {
    var c = Config.I; c.Dock = new List<string> { "a", "é!b" }; c.EtatBarre = 2; c.Origines["k|v"] = "-"; c.Ecrire(); c.Ecrire();
    var r = Config.Lire(); Ok(r.Dock.SequenceEqual(c.Dock) && r.EtatBarre == 2 && r.Origines["k|v"] == "-", "config relue à l'identique");
    File.WriteAllText(Path.Combine(Config.Dossier, "config.json"), "{\"Boug"); Ok(Config.Lire().EtatBarre == 2, "config abîmée : la copie précédente prend le relais");
    File.WriteAllText(Path.Combine(Config.Dossier, "config.json"), "{}", new System.Text.UTF8Encoding(true)); r = Config.Lire(); Ok(r.EtatBarre == -1 && r.Loupe && r.Leger && r.TailleDock == 58 && r.Theme == "toile" && r.Origines != null, "config incomplète : valeurs par défaut");
    Directory.Delete(Config.Dossier, true); Config.Oublier();
    Ok(Theme.ParId("inconnu").Id == "toile" && Theme.ParId(null).Id == "toile", "thème inconnu : retour à Toile");
    Ok(Theme.Tous.Select(t => t.Id).Distinct().Count() == Theme.Tous.Length && Theme.Tous.All(t => t.Couleurs.Count == Theme.Tous[0].Couleurs.Count && t.Normale.Length == 6 && t.Choisie.Length == 6), "thèmes complets");
  }

  static void Recherches() {
    Ok(Applis.Simplifier("Éditeur d'Été") == "editeur d'ete", "accents ignorés");
    Ok(Applis.Note("visual studio code", "vsc") > 0 && Applis.Note("visual studio code", "code") > Applis.Note("decodeur", "code") && Applis.Note("chrome", "zz") == 0, "pertinence");
  }
}
