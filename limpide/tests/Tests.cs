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
    foreach (var t in new Action[] { Calculs, Suppressions, ReglagesReversibles, ReglagesAvances, Lancements, Icones, Consommation, Configuration, Recherches, LesMisesAJour, LesApercus, LExplorateur, LaMeteo, LeNavigateur, LesParametres, LaMaj, LesProblemes }) try { t(); } catch (Exception e) { Ok(false, t.Method.Name + " : " + e); }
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
    var c = Config.I; c.Dock = new List<string> { "a", "é!b" }; c.EtatBarre = 2; c.Origines["k|v"] = "-"; c.Ecrire(true); c.Ecrire();
    var r = Config.Lire(); Ok(r.Dock.SequenceEqual(c.Dock) && r.EtatBarre == 2 && r.Origines["k|v"] == "-", "config relue à l'identique");
    File.WriteAllText(Path.Combine(Config.Dossier, "config.json"), "{\"Boug"); Ok(Config.Lire().EtatBarre == 2, "config abîmée : la copie précédente prend le relais");
    File.WriteAllText(Path.Combine(Config.Dossier, "config.json"), "{}", new System.Text.UTF8Encoding(true)); r = Config.Lire(); Ok(r.EtatBarre == -1 && r.Loupe && r.Leger && r.TailleDock == 58 && r.Theme == "toile" && r.Origines != null, "config incomplète : valeurs par défaut");
    Directory.Delete(Config.Dossier, true); Config.Oublier();
    Ok(Theme.ParId("inconnu").Id == "toile" && Theme.ParId(null).Id == "toile", "thème inconnu : retour à Toile");
    Ok(Theme.Tous.Select(t => t.Id).Distinct().Count() == Theme.Tous.Length && Theme.Tous.All(t => t.Couleurs.Count == Theme.Tous[0].Couleurs.Count && t.Normale.Length == 6 && t.Choisie.Length == 6), "thèmes complets");
  }

  static void LesMisesAJour() {
    var t = "\r   - \r   \\ \rNom                       ID                     Version   Disponible Source\r\n" + new string('-', 80) + "\r\n" +
      "Mozilla Firefox (x64 fr)  Mozilla.Firefox        131.0     132.0.1    winget\r\n7-Zip 23.01 (x64)         7zip.7zip              23.01     24.08      winget\r\nUn nom très très long et… Editeur.Identifiant.T… < 1.0     2.0        winget\r\n3 mises à niveau disponibles.\r\n\r\nautre tableau\r\n";
    var l = MisesAJour.Analyser(t); Ok(l.Count == 3 && l[0].Id == "Mozilla.Firefox" && l[0].Nouvelle == "132.0.1" && l[1].Nom == "7-Zip 23.01 (x64)" && l[2].Id.EndsWith("…") && l[2].Version == "< 1.0", "mises à jour : tableau de winget lu");
    Ok(MisesAJour.Analyser("Aucun package installé ne correspond.").Count == 0 && MisesAJour.Analyser("").Count == 0 && MisesAJour.Analyser(null).Count == 0, "mises à jour : rien à lire");
    Ok(!MisesAJour.Installer(new MiseAJour { Id = "x\" --all", Nom = "" }).Result, "mises à jour : identifiant douteux refusé");
  }

  static void LesApercus() {
    var f = Path.GetTempFileName();
    try {
      File.WriteAllText(f, "été", new System.Text.UTF8Encoding(false)); Ok(Apercu.LireTexte(f) == "été", "aperçu : texte UTF-8");
      File.WriteAllText(f, "été", System.Text.Encoding.Unicode); Ok(Apercu.LireTexte(f) == "été", "aperçu : texte UTF-16");
      File.WriteAllBytes(f, new byte[] { 0xE9, 0x74, 0xE9 }); Ok(!Apercu.LireTexte(f).Contains('\uFFFD'), "aperçu : vieux texte Windows");
      File.WriteAllText(f, new string('a', 300000)); Ok(Apercu.LireTexte(f).Length < 201000, "aperçu : gros texte coupé");
      Ok(Apercu.LireImage(f, 100, 100) == null, "aperçu : fausse image sans plantage");
      using (var b = new System.Drawing.Bitmap(800, 400)) b.Save(f, System.Drawing.Imaging.ImageFormat.Png); var i = Apercu.LireImage(f, 200, 200); Ok(i.Item2 == 800 && i.Item3 == 400 && i.Item1.PixelWidth == 200, "aperçu : image réduite, dimensions d'origine");
    } finally { File.Delete(f); }
    Ok(Config.I.LesCoins.Length == 4 && new Config { Coins = "n'importe quoi" }.LesCoins.Length == 4, "coins : toujours quatre");
  }

  static void LeNavigateur() {
    string C(string t) => Toiles.Comprendre(t, null); const string D = "https://duckduckgo.com/?q=";
    foreach (var x in new[] { ("youtube.com", "https://youtube.com/"), (" https://a.fr/b?c=1 ", "https://a.fr/b?c=1"), ("localhost:8080/x", "http://localhost:8080/x"), ("192.168.1.1", "http://192.168.1.1/"), ("meteo lyon", D + "meteo%20lyon"), ("3.5", D + "3.5"), ("c'est quoi a.fr ?", D + "c%27est%20quoi%20a.fr%20%3F"), ("javascript:alert(1)", D + "javascript%3Aalert%281%29"), ("bonjour", D + "bonjour"), ("sous.site.co.uk/a", "https://sous.site.co.uk/a") }) Ok(C(x.Item1) == x.Item2, "navigateur : « " + x.Item1 + " » > " + C(x.Item1));
    Ok(C("  ") == null && Toiles.Comprendre("a b", "https://www.google.com/search?q=") == "https://www.google.com/search?q=a%20b" && Toiles.Comprendre("a b", "https://pirate.example/?q=").StartsWith(D), "navigateur : vide, et moteurs connus seulement"); Ok(Toiles.Comprendre("a b", "https://www.google.com/search?q=", true).EndsWith("?q=a%20b&udm=14") && Toiles.Comprendre("a b", null, true) == D + "a%20b" && Toiles.Cherche("https://www.google.com/search?q=a%20b&udm=14") == "a b", "navigateur : Google simplifié"); Ok(Toiles.Court("https://www.lemonde.fr/") == "lemonde.fr" && Toiles.Court("http://a.fr/b?c") == "a.fr/b?c", "navigateur : adresse courte");
    Ok(Toiles.Bloque("https://stats.g.doubleclick.net/x", "https://lemonde.fr/") && !Toiles.Bloque("https://criteo.com/a.js", "https://www.criteo.com/") && !Toiles.Bloque("https://lemonde.fr/?u=doubleclick.net/", "https://lemonde.fr/") && !Toiles.Bloque("https://pasdoubleclick.net/", "https://a.fr/") && !Toiles.Bloque("https://www.google.com/", "https://a.fr/"), "navigateur : pubs coupées, le reste non"); Ok(Toiles.Pubs.Distinct().Count() == Toiles.Pubs.Length, "navigateur : pas de doublon");
    var c = new Carnet(); for (int i = 0; i < 2100; i++) c.Visiter("https://s" + i + ".fr/", "Site " + i); c.Visiter("https://fete.fr/", "La fête"); c.Visiter("https://fete.fr/", "La fête"); c.Visiter("file:///c:/x", "non"); Ok(c.Visites.Count < 2001 && c.Visites.Single(x => x.Url == "https://fete.fr/").Fois == 2 && !c.Visites.Any(x => x.Titre == "non"), "navigateur : historique limité"); Ok(c.Proposer("fete")[0].Url == "https://fete.fr/" && c.Proposer("").Count == 8, "navigateur : propositions sans accents");
    c = new Carnet(); foreach (var u in new[] { "https://duckduckgo.com/?q=recette+cr%C3%AApes&ia=web", "https://www.google.fr/search?hl=fr&q=m%C3%A9t%C3%A9o", "https://www.youtube.com/results?search_query=chat+dr%C3%B4le", "https://www.google.com/search?q=Météo", "https://www.google.com/maps", "https://a.fr/page#haut", "https://a.fr/page#bas", "https://b.fr/#/compte" }) c.Visiter(u, u);
    Ok(string.Join("|", c.Recherches.Select(x => x.Titre)) == "Météo|chat drôle|recette crêpes", "navigateur : recherches retenues, sans doublon : " + string.Join("|", c.Recherches.Select(x => x.Titre))); Ok(c.Visites.Count == 3 && c.Visites.Any(x => x.Url == "https://b.fr/#/compte"), "navigateur : pages retenues"); Ok(c.Proposer("").Count == 6 && c.Proposer("")[0].Titre == "Météo" && c.Proposer("crepe").Single().Mots, "navigateur : le plus récent, et les recherches en tapant");
    Ok(Toiles.Propre("https://a.fr/x?utm_source=b&id=3&fbclid=z#haut") == "https://a.fr/x?id=3#haut" && Toiles.Propre("https://a.fr/?gclid=1") == "https://a.fr/" && Toiles.Propre("https://a.fr/?id=3&q=utm_source") == null && Toiles.Propre("https://a.fr/#?utm_source=1") == null && Toiles.Propre("file:///c:/a?gclid=1") == null, "navigateur : adresses nettoyées"); Ok(Toiles.Bloque("https://www.facebook.com/tr?id=1", "https://a.fr/") && Toiles.Bloque("https://www.facebook.com/tr/?id=1", "https://a.fr/") && !Toiles.Bloque("https://www.facebook.com/travail", "https://a.fr/"), "navigateur : mouchard de Facebook coupé, pas Facebook");
    var dc = Path.Combine(Path.GetTempPath(), "limpide-coffre-" + Guid.NewGuid().ToString("N")); try {
      var k = new Coffre(dc); k.Garder("https://www.a.fr/login", "moi", "secret-été"); k.Garder("https://a.fr/", "moi", "nouveau"); Ok(k.Cles.Count == 1 && k.Pour("https://a.fr/x").Single().Mot == "nouveau", "coffre : un seul par compte"); Ok(k.Pour("https://b.a.fr/").Count == 0 && k.Pour("https://a.fr.pirate.com/").Count == 0 && k.Pour("http://a.fr/").Count == 0, "coffre : ni site voisin, ni connexion non chiffrée"); Ok(!k.Neuve("https://a.fr/", "moi", "nouveau") && k.Neuve("https://a.fr/", "moi", "autre") && !k.Neuve("http://a.fr/", "moi", "autre"), "coffre : ne propose que du nouveau");
      Ok(!System.Text.Encoding.UTF8.GetString(File.ReadAllBytes(Path.Combine(dc, "coffre.dat"))).Contains("nouveau") && new Coffre(dc).Cles.Single().Mot == "nouveau", "coffre : chiffré, et relu");
      var im = k.Importer("name,url,username,password,note,cardholdername\r\nB,https://www.b.fr/in,\"julie, x\",\"m\"\"o,t\",\"deux\nlignes\",\r\nCarte,,,,,JULIE\r\n"); Ok(im.pris == 1 && im.laisses == 1 && k.Pour("https://b.fr/").Single().Mot == "m\"o,t" && k.Pour("https://b.fr/").Single().Nom == "julie, x", "coffre : fichier de NordPass lu"); Ok(k.Importer("a,b\n1,2").pris == -1, "coffre : mauvais fichier refusé");
      File.WriteAllText(Path.Combine(dc, "coffre.dat"), "abîmé"); File.Delete(Path.Combine(dc, "coffre.dat.avant")); k = new Coffre(dc); Ok(k.Illisible, "coffre : abîmé, signalé"); k.Garder("https://c.fr/", "x", "y"); Ok(Directory.GetFiles(dc, "*.illisible").Length == 1, "coffre : abîmé, mis de côté et pas écrasé"); var g = Enumerable.Range(0, 50).Select(_ => Coffre.Inventer()).ToList(); Ok(g.Distinct().Count() == 50 && g.All(x => x.Length == 20 && x.Any(char.IsDigit) && x.Any(char.IsUpper)), "coffre : mots de passe inventés");
    } finally { try { Directory.Delete(dc, true); } catch { } }
    dc = Path.Combine(Path.GetTempPath(), "limpide-sauve-" + Guid.NewGuid().ToString("N")); try { var k = new Coffre(Path.Combine(dc, "a")); k.Garder("https://a.fr/", "moi", "été"); var b = k.Sauver("mon code 1"); var z = new Coffre(Path.Combine(dc, "b")); Ok(z.Reprendre(b, "mauvais code") == -1 && z.Cles.Count == 0, "sauvegarde : mauvais code refusé"); Ok(z.Reprendre(b, "mon code 1") == 1 && z.Cles.Single().Mot == "été" && Coffre.EstSauvegarde(b), "sauvegarde : reprise"); b[b.Length - 3] ^= 1; Ok(z.Reprendre(b, "mon code 1") == -1, "sauvegarde : fichier modifié refusé"); z.Garder("https://a.fr/", "moi", "plus récent"); b[b.Length - 3] ^= 1; z.Reprendre(b, "mon code 1"); Ok(z.Cles.Single().Mot == "plus récent", "sauvegarde : n'écrase pas un mot plus récent"); } finally { try { Directory.Delete(dc, true); } catch { } }
    var fv = Navigateur.LireFavoris("{\"checksum\":\"x\",\"roots\":{\"bookmark_bar\":{\"children\":[{\"name\":\"A\",\"type\":\"url\",\"url\":\"https://a.fr/\"},{\"name\":\"D\",\"type\":\"folder\",\"children\":[{\"name\":\"\",\"type\":\"url\",\"url\":\"https://b.fr/x\"},{\"name\":\"js\",\"type\":\"url\",\"url\":\"javascript:alert(1)\"}]}],\"type\":\"folder\"},\"other\":{\"children\":[{\"name\":\"bis\",\"type\":\"url\",\"url\":\"https://a.fr/\"}]}},\"version\":1}"); Ok(string.Join("|", fv.Select(x => x.Titre)) == "A|b.fr/x", "favoris de Chrome lus : " + string.Join("|", fv.Select(x => x.Titre)));
    Ok(Traducteur.Deviner("fr", "The teacher explained that the lesson would be longer than usual because of the rain and you have to wait for it") == "en" && Traducteur.Deviner("en-US", "Le chat est dans la maison et il ne veut pas sortir pour jouer avec les enfants qui sont dans la rue") == "fr" && Traducteur.Deviner("", "昨日、友達と一緒に映画を見ました") == "ja" && Traducteur.Deviner("pl-PL", "ok") == "pl" && Traducteur.Deviner("", "") == "", "traduction : langue reconnue"); Ok(Traducteur.Liste("{\"models\":{\"en-fr\":[{\"a\":[1,\"]\"]}],\"x\":[]}}", "en-fr") == "[{\"a\":[1,\"]\"]}]" && Traducteur.Liste("{}", "en-fr") == null, "traduction : liste des langues"); c = new Carnet { Protection = 0 }; Ok(c.PasDeFiltre && !c.Refuser && c.Protection == 0 && new Carnet().Protection == 2, "navigateur : protection en un choix");
    Ok(Extensions.IdBoutique("https://chromewebstore.google.com/detail/ublock-origin-lite/ddkjiahejlhfcafbddmgiahcphecmpfh?hl=fr") == "ddkjiahejlhfcafbddmgiahcphecmpfh" && Extensions.IdBoutique("https://chromewebstore.google.com.faux.fr/detail/x/ddkjiahejlhfcafbddmgiahcphecmpfh") == null && Extensions.IdBoutique("https://chromewebstore.google.com/search/x") == null, "extensions : page de la boutique reconnue");
    using (var rsa = new System.Security.Cryptography.RSACryptoServiceProvider(2048, new System.Security.Cryptography.CspParameters(24))) using (var sha = System.Security.Cryptography.SHA256.Create()) {
      byte[] H(string s) => Enumerable.Range(0, s.Length / 2).Select(i => Convert.ToByte(s.Substring(i * 2, 2), 16)).ToArray(); byte[] J(params byte[][] l) => l.SelectMany(x => x).ToArray(); byte[] V(int n) { var l = new List<byte>(); do { l.Add((byte)(n & 127 | (n > 127 ? 128 : 0))); n >>= 7; } while (n > 0); return l.ToArray(); } byte[] F(int champ, byte[] b) => J(V(champ << 3 | 2), V(b.Length), b); byte[] U(string s) => System.Text.Encoding.UTF8.GetBytes(s);
      var spki = J(H("30820122300d06092a864886f70d01010105000382010f003082010a0282010100"), rsa.ExportParameters(false).Modulus, H("0203010001")); var em = sha.ComputeHash(spki); var id = Extensions.Nommer(em); byte[] Zip(params (string, string)[] l) { var m = new MemoryStream(); using (var z = new System.IO.Compression.ZipArchive(m, System.IO.Compression.ZipArchiveMode.Create, true)) foreach (var (n, c1) in l) using (var s = z.CreateEntry(n).Open()) { var b = U(c1); s.Write(b, 0, b.Length); } return m.ToArray(); }
      byte[] Crx(byte[] z) { var sd = F(1, em.Take(16).ToArray()); var sg = rsa.SignData(J(U("CRX3 SignedData\0"), BitConverter.GetBytes(sd.Length), sd, z), System.Security.Cryptography.HashAlgorithmName.SHA256, System.Security.Cryptography.RSASignaturePadding.Pkcs1); var h = J(F(2, J(F(1, spki), F(2, sg))), F(10000, sd)); return J(U("Cr24"), BitConverter.GetBytes(3), BitConverter.GetBytes(h.Length), h, z); } bool Refuse(Action x) { try { x(); return false; } catch (InvalidDataException) { return true; } }
      var bon = Crx(Zip(("manifest.json", "{\"manifest_version\":3,\"name\":\"__MSG_nom__\",\"version\":\"1.2\",\"default_locale\":\"en\",\"action\":{\"default_popup\":\"fen/a.html\"},\"permissions\":[\"storage\",\"history\"],\"host_permissions\":[\"*://*.a.fr/*\"]}"), ("_locales/en/messages.json", "{\"nom\":{\"message\":\"Essai \\u00e9\"}}"), ("fen/a.html", "x"), ("_metadata/v.json", "[]"))); var e1 = Extensions.Poser(bon, id); var mf = File.ReadAllText(Path.Combine(e1.Ou, "manifest.json"));
      Ok(e1.Nom == "Essai é" && e1.Version == "1.2" && e1.Page == "fen/a.html" && string.Join("|", e1.Droits) == "Voir et changer a.fr|Lire ton historique", "extensions : lue, droits en clair : " + string.Join("|", e1.Droits)); Ok(mf.Contains(Convert.ToBase64String(spki)) && File.Exists(Path.Combine(e1.Ou, @"fen\a.html")) && !Directory.Exists(Path.Combine(e1.Ou, "_metadata")), "extensions : rangée avec sa clé");
      var faux = (byte[])bon.Clone(); faux[faux.Length - 30] ^= 1; Ok(Refuse(() => Extensions.Poser(faux, id)), "extensions : fichier modifié refusé"); Ok(Refuse(() => Extensions.Poser(bon, new string('a', 32))), "extensions : une autre à la place refusée"); Ok(Refuse(() => Extensions.Poser(Crx(Zip(("manifest.json", "{\"version\":\"1\"}"), ("../../sorti.txt", "x"))), id)), "extensions : fichier qui sort du dossier refusé"); Directory.Delete(Path.GetDirectoryName(e1.Ou), true);
      Ok(Extensions.Droits("{\"content_scripts\":[{\"matches\":[\"<all_urls>\"]}]}").Single().Contains("tous les sites"), "extensions : accès à tous les sites annoncé"); }
    Ok(Profils.Bonne("") && Profils.Bonne("p0123abcd") && !Profils.Bonne("../..") && !Profils.Bonne(null) && !Profils.Bonne("p0123ABCD"), "profils : clé sûre"); Ok(new Profil { Mail = "a.b@gmail.com" }.Connexion == "https://accounts.google.com/AccountChooser?Email=a.b%40gmail.com" && new Profil { Mail = "x" }.Connexion == null, "profils : bonne page de connexion");
    try { Ok(Moteur.Present(), "navigateur : moteur de Windows trouvé"); } catch (Exception e) { Ok(false, "navigateur : " + e.Message); }
  }

  static void LaMeteo() {
    var t = Meteo.Decoder<Temps>("{\"latitude\":45.76,\"current\":{\"time\":\"2027-01-01T14:15\",\"interval\":900,\"temperature_2m\":-0.4,\"weather_code\":71,\"is_day\":1,\"wind_speed_10m\":12},\"hourly\":{\"time\":[\"2027-01-01T13:00\",\"2027-01-01T14:00\"],\"temperature_2m\":[1.5,null],\"weather_code\":[3,71]},\"daily\":{\"time\":[\"2027-01-01\",\"2027-01-02\",\"2027-01-03\"],\"sunrise\":[\"2027-01-01T08:22\"]}}");
    Ok(Meteo.Depart(t) == 1 && t.Maintenant.Ressenti == null && Meteo.A(t.ParHeure.Degres, 1) == null && Meteo.A(t.ParJour.Max, 0) == null, "météo : réponse lue, même avec des trous"); Ok(Meteo.Degres(t.Maintenant.Degres) == "0°" && Meteo.Degres(-3.6) == "−4°" && Meteo.Degres(null) == "–", "météo : degrés");
    Ok(Meteo.Dire(71).mot == "Neige faible" && Meteo.Dire(0, false).icone == "lune" && Meteo.Dire(null).mot == "", "météo : mots"); Ok(Meteo.Jour(t.ParJour.Jour[2], 2) == "Dimanche" && Meteo.Heure(t.ParJour.Lever[0]) == "08:22", "météo : jours et heures");
    var a = Meteo.Adresse(new Ville { Lat = 45.74846, Lon = -4.84671 }); Ok(a.Contains("latitude=45.75&longitude=-4.85&"), "météo : position arrondie, avec des points"); Ok(Meteo.Decoder<Villes>("{\"generationtime_ms\":0.5}").Trouvees == null, "météo : ville inconnue");
    var v = Meteo.Decoder<Villes>("{\"results\":[{\"id\":1,\"name\":\"Lyon\",\"latitude\":45.7,\"longitude\":4.8,\"country\":\"France\",\"admin1\":\"Auvergne-Rhône-Alpes\"}]}").Trouvees[0]; Ok(v.Ou == "Auvergne-Rhône-Alpes, France", "météo : ville");
  }

  static void LExplorateur() {
    var d = Path.Combine(Path.GetTempPath(), "limpide-fichiers-" + Guid.NewGuid()); Directory.CreateDirectory(d + @"\sous\profond"); Directory.CreateDirectory(d + @"\vers");
    bool F(Disque.Acte a, string q, string v) => Disque.Faire(a, new[] { q }, v, IntPtr.Zero, true).Result;
    try {
      foreach (var n in new[] { "photo 10.txt", "photo 2.txt", "été.txt", @"sous\profond\Été caché.txt" }) File.WriteAllText(Path.Combine(d, n), n); File.WriteAllText(d + @"\secret.txt", "x"); File.SetAttributes(d + @"\secret.txt", FileAttributes.Hidden);
      var l = Disque.Lister(d, false); Disque.Trier(l, 0, false); Ok(string.Join(",", l.Select(e => e.Nom)) == "sous,vers,été.txt,photo 2.txt,photo 10.txt", "fichiers : dossiers d'abord, 2 avant 10 : " + string.Join(",", l.Select(e => e.Nom)));
      Ok(Disque.Lister(d, true).Count == 6 && l.Single(e => e.Nom == "photo 2.txt").Taille == 11 && Math.Abs((DateTime.FromFileTime(l[2].Date) - DateTime.Now).TotalMinutes) < 2, "fichiers : cachés sur demande, taille et date justes");
      Ok(Disque.Lister(d + @"\vers", false).Count == 0, "fichiers : dossier vide"); var r = Disque.Chercher(d, "ete", false, default); Ok(r.Count == 2 && r.Any(e => e.Nom == @"sous\profond\Été caché.txt"), "fichiers : recherche dans les sous-dossiers, sans accents");
      Ok(F(Disque.Acte.Copier, d + @"\été.txt", d + @"\vers") && File.ReadAllText(d + @"\vers\été.txt") == "été.txt" && File.Exists(d + @"\été.txt"), "fichiers : copier"); Ok(F(Disque.Acte.Copier, d + @"\été.txt", d) && Directory.GetFiles(d, "été*").Length == 2, "fichiers : copier sur place garde les deux");
      Ok(F(Disque.Acte.Deplacer, d + @"\photo 2.txt", d + @"\vers") && File.Exists(d + @"\vers\photo 2.txt") && !File.Exists(d + @"\photo 2.txt"), "fichiers : déplacer"); Ok(F(Disque.Acte.Renommer, d + @"\photo 10.txt", "nouveau.txt") && File.ReadAllText(d + @"\nouveau.txt") == "photo 10.txt", "fichiers : renommer");
      Ok(F(Disque.Acte.Jeter, d + @"\nouveau.txt", null) && !File.Exists(d + @"\nouveau.txt"), "fichiers : jeter"); bool bac = false; for (int essai = 0; essai < 20 && !bac; essai++) { if (essai > 0) System.Threading.Thread.Sleep(250); try { bac = Directory.EnumerateFiles(@"C:\$Recycle.Bin\" + System.Security.Principal.WindowsIdentity.GetCurrent().User.Value, "$I*").Any(f => System.Text.Encoding.Unicode.GetString(File.ReadAllBytes(f)).Contains(Path.GetFileName(d))); } catch (IOException) { } catch (Exception e) { Console.WriteLine(e.Message); break; } }       // Windows tient parfois le fichier un instant
      Ok(bac, "fichiers : et il est bien dans la corbeille");
      Ok(!F(Disque.Acte.Copier, d + @"\absent.txt", d + @"\vers"), "fichiers : un fichier absent ne passe pas pour copié"); Ok(Disque.Libre(d, "vers") == d + @"\vers 2", "fichiers : nom libre");
      var g = d + @"\gros"; Directory.CreateDirectory(g); for (int i = 0; i < 20000; i++) File.Create(g + @"\f" + i + ".txt").Dispose(); long m = GC.GetTotalMemory(true); var t = Stopwatch.StartNew(); var q = Disque.Lister(g, false); var lu = t.ElapsedMilliseconds; Disque.Trier(q, 0, false); Console.WriteLine($"info    20 000 fichiers : lus en {lu} ms, triés en {t.ElapsedMilliseconds - lu} ms, {(GC.GetTotalMemory(true) - m) / 1024} Ko"); Ok(q.Count == 20000 && q[10].Nom == "f10.txt" && t.ElapsedMilliseconds < 3000, "fichiers : grand dossier");
    } finally { Directory.Delete(d, true); }
  }

  static void LesParametres() {
    var t = Annuaire.Tout; Ok(t.Count > 110 && t.All(p => p.Nom != "" && p.Cible != "" && p.Groupe != ""), "paramètres : " + t.Count + " pages de Windows réunies"); Ok(t.GroupBy(p => p.Nom).All(g => g.Count() == 1), "paramètres : aucun doublon");
    Ok(Annuaire.Va("ecran res", "Écran", "resolution luminosite") && Annuaire.Va("veille", "Alimentation", "veille") && !Annuaire.Va("zebre", "Écran", "resolution"), "paramètres : recherche sans accents, par début de mot");
    var a = Installe.Decouper("\"C:\\Mes Programmes\\enlever.exe\" /S"); var b = Installe.Decouper("MsiExec.exe /I{ABC-1}"); var c = Installe.Decouper(@"C:\Un dossier\uninst.exe -x"); Ok(a.exe == @"C:\Mes Programmes\enlever.exe" && a.options == "/S" && b.options == "/X{ABC-1}" && c.exe == @"C:\Un dossier\uninst.exe" && c.options == "-x", "paramètres : désinstalleurs bien lus (" + b.options + ")");
    var l = Installe.Lister(); Ok(l.Count > 0 && l.All(x => x.Nom != "" && x.Ordre != ""), "paramètres : " + l.Count + " programmes installés trouvés");
    int v = Gestuelle.Vitesse; Gestuelle.Vitesse = v == 7 ? 8 : 7; Ok(Gestuelle.Vitesse == (v == 7 ? 8 : 7), "paramètres : vitesse de la souris"); Gestuelle.Vitesse = v; int m = Gestuelle.Molette; Gestuelle.Molette = 6; Ok(Gestuelle.Molette == 6, "paramètres : molette"); Gestuelle.Molette = m; bool p0 = Gestuelle.Precision; Gestuelle.Precision = !p0; Ok(Gestuelle.Precision != p0, "paramètres : accélération"); Gestuelle.Precision = p0; int r = Gestuelle.Repetition; Gestuelle.Repetition = 12; Ok(Gestuelle.Repetition == 12, "paramètres : répétition du clavier"); Gestuelle.Repetition = r;
    int e = Veille.Lire(true, true); Ok(Veille.Mettre(true, true, 45) && Veille.Lire(true, true) == 45, "paramètres : extinction de l'écran"); if (e >= 0) Veille.Mettre(true, true, e);
    var s = Ecrans.Lister(); Ok(s.Count > 0 && Ecrans.Actuel(s[0].ecran) is Ecrans.Mode o && o.L >= 640 && o.H >= 480 && Ecrans.Modes(s[0].ecran).Count > 0, "paramètres : écran lu, " + string.Join(", ", s.Select(x => x.nom + " " + Ecrans.Actuel(x.ecran)?.L + " × " + Ecrans.Actuel(x.ecran)?.H + " à " + Ecrans.Actuel(x.ecran)?.Hz)));
    bool ca = Acces.Lire("webcam"); Acces.Mettre("webcam", !ca); Ok(Acces.Lire("webcam") != ca, "paramètres : accès à la caméra"); Acces.Mettre("webcam", ca); Console.WriteLine("info    son : " + string.Join(", ", Appareils.Lister(true).Select(x => x.nom)) + " ; micros : " + Appareils.Lister(false).Count);
  }

  static void LesProblemes() {
    var t = Stopwatch.StartNew(); var r = Problemes.Chercher().Result; foreach (var x in r.trouves) Console.WriteLine("info    problème " + x.Gravite + " : " + x.Titre + " | " + x.Detail + " | " + x.Bouton);
    Ok(r.rates.Count == 0, "problèmes : tous les examens passent, " + r.trouves.Count + " trouvés en " + (t.ElapsedMilliseconds / 1000.0).ToString("0.0") + " s " + Problemes.pourquoi); Ok(r.trouves.Where(x => x.Auto).All(x => Problemes.Rapide(x.Admin) || Problemes.Long(x.Admin) != null), "problèmes : chaque réparation existe"); Ok(Problemes.Pannes.Select(o => o.Id).Distinct().Count() == Problemes.Pannes.Count && new[] { "fichiers", "maj", "disque" }.All(i => Problemes.Long(i) != null), "problèmes : les réparations longues existent");
    Ok(!Avance.Executer("reparer:inconnu") && !Avance.Executer("reparer:") && !Avance.Executer("reparer:dns&calc"), "problèmes : une réparation inconnue est refusée");
    if (!new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent()).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator)) return;
    void C(string exe, string a) { using (var p = Process.Start(new ProcessStartInfo(exe, a) { UseShellExecute = false, CreateNoWindow = true })) p.WaitForExit(30000); } bool Vu(string q) => Problemes.Chercher().Result.trouves.Any(x => x.Admin == q);
    C("netsh.exe", "advfirewall set publicprofile state off"); Ok(Vu("parefeu"), "problèmes : pare-feu coupé, vu"); Ok(Avance.Executer("reparer:parefeu") && !Vu("parefeu"), "problèmes : pare-feu rallumé");
    C("fsutil.exe", "behavior set DisableDeleteNotify 1"); Ok(Vu("trim"), "problèmes : entretien du SSD coupé, vu"); Ok(Avance.Executer("reparer:trim") && !Vu("trim"), "problèmes : entretien du SSD remis");
    C("sc.exe", "config Audiosrv start= auto"); C("net.exe", "stop Audiosrv /y"); Ok(Vu("services"), "problèmes : son arrêté, vu"); Ok(Avance.Executer("reparer:services"), "problèmes : services relancés"); System.Threading.Thread.Sleep(1500); Ok(!Vu("services"), "problèmes : et ils tournent");
  }

  static void LaMaj() {
    var d = Path.Combine(Path.GetTempPath(), "limpide-maj-" + Guid.NewGuid()); Directory.CreateDirectory(d); var cible = d + @"\Appli.exe"; byte[] B(byte n) { var x = new byte[200000]; x[0] = (byte)'M'; x[1] = (byte)'Z'; x[9] = n; return x; } string S(byte[] x) { using (var h = System.Security.Cryptography.SHA256.Create()) return string.Concat(h.ComputeHash(x).Select(y => y.ToString("x2"))); } bool Refuse(Action q) { try { q(); return false; } catch (InvalidDataException) { return true; } }
    try {
      File.Copy(Path.Combine(Environment.SystemDirectory, "ping.exe"), cible); using (var p = Process.Start(new ProcessStartInfo(cible, "-n 20 127.0.0.1") { UseShellExecute = false, CreateNoWindow = true })) { System.Threading.Thread.Sleep(500); Maj.Poser(Maj.Ouvrir(B(1), S(B(1)), false), cible); Ok(!p.HasExited && File.ReadAllBytes(cible)[9] == 1 && File.Exists(cible + ".ancien"), "mise à jour : remplace un programme ouvert sans le couper"); p.Kill(); p.WaitForExit(); }
      Ok(Refuse(() => Maj.Ouvrir(B(2), S(B(1)), false)) && Refuse(() => { var x = B(1); x[0] = 0; Maj.Ouvrir(x, S(x), false); }), "mise à jour : un fichier abîmé ou qui n'est pas un programme est refusé");
      using (var m = new MemoryStream()) { using (var z = new System.IO.Compression.ZipArchive(m, System.IO.Compression.ZipArchiveMode.Create, true)) using (var w = z.CreateEntry("Limpide.exe").Open()) w.Write(B(3), 0, 200000); var o = m.ToArray(); Ok(Maj.Ouvrir(o, S(o), true)[9] == 3, "mise à jour : lue dans le zip"); }
      Ok(ParDefaut.Lien("https://exemple.fr/a?b=1") == "https://exemple.fr/a?b=1" && ParDefaut.Lien("") == null && !ParDefaut.Lien("javascript:alert(1)").StartsWith("javascript") && !ParDefaut.Lien("ms-settings:about").StartsWith("ms-"), "liens venus d'ailleurs : le web, rien d'autre"); File.WriteAllText(d + @"\page été.html", "x"); Ok(ParDefaut.Lien(d + @"\page été.html").StartsWith("file:///"), "liens venus d'ailleurs : une page du PC");
    } finally { try { Directory.Delete(d, true); } catch { } }
  }

  static void Recherches() {
    Ok(Applis.Simplifier("Éditeur d'Été") == "editeur d'ete", "accents ignorés");
    Ok(Applis.Note("visual studio code", "vsc") > 0 && Applis.Note("visual studio code", "code") > Applis.Note("decodeur", "code") && Applis.Note("chrome", "zz") == 0, "pertinence");
  }
}
