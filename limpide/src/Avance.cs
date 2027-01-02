using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace Limpide {
  /// <summary>Un réglage commun à tout le PC. Il faut les droits administrateur pour l'écrire, pas pour le lire.</summary>
  class ReglagePC {
    public string Id, Titre, Detail; public Valeur[] Valeurs;
    public Action<bool> Commande;         // remplace l'écriture des valeurs quand Windows a son propre outil
    public Action<bool> Apres;
    public bool Actif => Valeurs.All(v => Equals(v.Lire()?.ToString(), v.Active.ToString()));
  }
  /// <summary>Un outil de Windows, lancé en administrateur dans sa propre fenêtre.</summary>
  class Outil { public string Id, Titre, Detail, Bouton, Ordre, Programme, Options = ""; public bool Simple; }       // Simple : sans droits administrateur

  /// <summary>
  /// Les réglages avancés. Limpide reste un programme ordinaire, sinon tout ce qu'on ouvre depuis le Dock deviendrait administrateur :
  /// seul un second Limpide, sans fenêtre, reçoit les droits, fait les changements demandés et se ferme.
  /// Les valeurs d'origine sont gardées dans HKLM, où seul un administrateur peut les modifier.
  /// </summary>
  static class Avance {
    const string ORIGINES = @"SOFTWARE\Limpide", PAINT = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint", POL = @"SOFTWARE\Policies\Microsoft\", CTL = @"SYSTEM\CurrentControlSet\Control\";
    static Valeur V(string cle, string nom, int active, int? defaut = null) => new Valeur(cle, nom, active, defaut) { Machine = true };
    static Valeur P(string cle, string nom, int active) => new Valeur(cle, nom, active, null) { Protegee = true };
    static string Systeme(string exe) => Path.Combine(Environment.SystemDirectory, exe);

    public static readonly List<ReglagePC> Tous = Creer();
    static List<ReglagePC> Creer() {
      var l = new List<ReglagePC> {
        new ReglagePC { Id = "bing", Titre = "Retirer Bing du menu Démarrer", Detail = "La recherche ne montre plus que tes applis, tes fichiers et tes réglages. Ce que tu tapes ne part plus sur internet.",
          Valeurs = new[] { P(@"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", 1), P(@"Software\Microsoft\Windows\CurrentVersion\Search", "BingSearchEnabled", 0) } },
        new ReglagePC { Id = "ia", Titre = "Retirer Copilot et les boutons IA", Detail = "Dans Windows, Edge, le Bloc-notes et Paint. L'appli Copilot, si tu l'as, se désinstalle comme les autres. Edge affichera « géré par votre organisation ».",
          Valeurs = new[] { P(@"Software\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", 1), P(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowCopilotButton", 0), V(POL + @"Windows\WindowsCopilot", "TurnOffWindowsCopilot", 1), V(POL + @"Windows\WindowsAI", "DisableClickToDo", 1),
            V(@"SOFTWARE\Policies\WindowsNotepad", "DisableAIFeatures", 1), V(PAINT, "DisableCocreator", 1), V(PAINT, "DisableGenerativeFill", 1), V(PAINT, "DisableImageCreator", 1), V(PAINT, "DisableGenerativeErase", 1), V(PAINT, "DisableRemoveBackground", 1), V(POL + "Edge", "HubsSidebarEnabled", 0) } },
        new ReglagePC { Id = "edge", Titre = "Empêcher Edge de rester ouvert", Detail = "Edge se précharge au démarrage et continue après sa fermeture. Libère de la mémoire si tu utilises un autre navigateur. Edge affichera « géré par votre organisation ».",
          Valeurs = new[] { V(POL + "Edge", "StartupBoostEnabled", 0), V(POL + "Edge", "BackgroundModeEnabled", 0) } },
        new ReglagePC { Id = "fond", Titre = "Endormir les applis du Store fermées", Detail = "Elles ne tournent plus en arrière-plan. Leurs notifications (courrier, messages, réveils) peuvent ne plus arriver quand elles sont fermées.",
          Valeurs = new[] { V(POL + @"Windows\AppPrivacy", "LetAppsRunInBackground", 2) } },
        new ReglagePC { Id = "widgets", Titre = "Couper les widgets et les actualités", Detail = "Leur processus ne se lance plus.",
          Valeurs = new[] { Reglage.Windows11 ? V(@"SOFTWARE\Policies\Microsoft\Dsh", "AllowNewsAndInterests", 0) : V(POL + @"Windows\Windows Feeds", "EnableFeeds", 0) } },
        new ReglagePC { Id = "veille", Titre = "Récupérer la place de la veille prolongée", Detail = "Supprime hiberfil.sys, souvent plusieurs Go. Coupe aussi le démarrage rapide. À éviter sur un portable : batterie vide, le travail ouvert serait perdu.",
          Valeurs = new[] { V(CTL + "Power", "HibernateEnabled", 0, 1) }, Commande = oui => Lancer("powercfg.exe", "/hibernate " + (oui ? "off" : "on")) },
        new ReglagePC { Id = "bridage", Titre = "Ne plus ralentir les programmes en arrière-plan", Detail = "Windows baisse la vitesse du processeur pour eux. Utile sur un PC fixe (rendu, export, serveur de jeu) ; sur un portable, la batterie dure moins.",
          Valeurs = new[] { V(CTL + @"Power\PowerThrottling", "PowerThrottlingOff", 1) } },
        new ReglagePC { Id = "partage", Titre = "Ne plus envoyer les mises à jour à d'autres PC", Detail = "Windows peut utiliser ta connexion pour distribuer ses mises à jour. Tu continues à recevoir les tiennes.",
          Valeurs = new[] { V(POL + @"Windows\DeliveryOptimization", "DODownloadMode", 0) } },
        new ReglagePC { Id = "donnees", Titre = "Réduire les données envoyées à Microsoft", Detail = "Niveau le plus bas permis par ton édition de Windows, et service de télémétrie arrêté.",
          Valeurs = new[] { V(POL + @"Windows\DataCollection", "AllowTelemetry", 0), V(@"SYSTEM\CurrentControlSet\Services\DiagTrack", "Start", 4, 2) }, Apres = oui => Lancer("sc.exe", (oui ? "stop" : "start") + " DiagTrack") },
        new ReglagePC { Id = "inventaire", Titre = "Ne plus inspecter tes programmes", Detail = "Windows en fait régulièrement la liste pour Microsoft (CompatTelRunner) : le disque et le processeur travaillent pour rien.",
          Valeurs = new[] { V(POL + @"Windows\AppCompat", "AITEnable", 0), V(POL + @"Windows\AppCompat", "DisableInventory", 1) } },
        new ReglagePC { Id = "services", Titre = "Arrêter les services dont presque personne ne se sert", Detail = "Cartes hors connexion, mode démonstration des magasins, partage Windows Media et fax. À laisser si tu utilises l'un d'eux.",
          Valeurs = new[] { ("MapsBroker", 2), ("RetailDemo", 3), ("WMPNetworkSvc", 3), ("Fax", 3) }.Where(x => { using (var pc = Pc()) using (var k = pc.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + x.Item1)) return k != null; }).Select(x => V(@"SYSTEM\CurrentControlSet\Services\" + x.Item1, "Start", 4, x.Item2)).ToArray() },
        new ReglagePC { Id = "chemins", Titre = "Autoriser les chemins de fichiers longs", Detail = "Lève la limite de 260 caractères pour les programmes qui le permettent.",
          Valeurs = new[] { V(CTL + "FileSystem", "LongPathsEnabled", 1, 0) } },
      };
      if (Environment.OSVersion.Version.Build >= 26100) l.Insert(3, new ReglagePC { Id = "recall", Titre = "Bloquer les captures d'écran de Recall", Detail = "Sur les PC Copilot+, Windows ne peut plus photographier ton écran pour s'en souvenir.",
        Valeurs = new[] { V(POL + @"Windows\WindowsAI", "DisableAIDataAnalysis", 1) } });
      return l.Where(r => r.Valeurs.Length > 0).Where(r => r.Id != "donnees" || r.Valeurs[1].Lire() != null).ToList();      // pas de service DiagTrack : ne pas en créer un bout
    }

    public static readonly List<Outil> Outils = new List<Outil> {
      new Outil { Titre = "Point de restauration", Detail = "Une photo des réglages du PC, à faire avant de gros changements. Windows en accepte un par jour.", Bouton = "Créer",
        Ordre = "powershell -NoProfile -Command \"Checkpoint-Computer -Description 'Avant Limpide' -RestorePointType MODIFY_SETTINGS -ErrorAction Stop; Get-ComputerRestorePoint | Select-Object -Last 1\"" },
      new Outil { Titre = "Supprimer les anciennes mises à jour", Detail = "Peut libérer plusieurs Go. Les mises à jour déjà installées ne pourront plus être toutes retirées.", Bouton = "Nettoyer", Ordre = "DISM /Online /Cleanup-Image /StartComponentCleanup" },
      new Outil { Titre = "Nettoyage de disque, version complète", Detail = "L'outil de Windows avec les fichiers système : ancienne version de Windows, journaux, pilotes inutilisés. C'est toi qui coches.", Bouton = "Ouvrir", Programme = "cleanmgr.exe" },
      new Outil { Titre = "Optimiser les disques", Detail = "Le bon traitement pour chaque disque : TRIM pour un SSD, défragmentation pour un disque dur.", Bouton = "Optimiser", Ordre = "defrag /C /O /U" },
    }.Where(o => o.Programme == null || File.Exists(Systeme(o.Programme))).ToList();

    // ---- Côté administrateur ----
    static RegistryKey Pc() => RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
    static void Lancer(string exe, string a) {
      using (var p = Process.Start(new ProcessStartInfo(Systeme(exe), a) { UseShellExecute = false, CreateNoWindow = true })) p.WaitForExit(30000);
    }
    static void Ecrire(ReglagePC r, Func<Valeur, object> voulu) {
      if (r.Commande != null) r.Commande(Equals(voulu(r.Valeurs[0])?.ToString(), r.Valeurs[0].Active.ToString()));
      else foreach (var v in r.Valeurs) v.Ecrire(voulu(v));
    }
    public static void Mettre(ReglagePC r, bool oui) {
      using (var pc = Pc()) using (var o = pc.CreateSubKey(ORIGINES)) {
        if (oui) {
          foreach (var v in r.Valeurs) if (o.GetValue(v.Repere) == null) o.SetValue(v.Repere, Reglage.Coder(v.Lire()));
          o.Flush();                           // l'original est à l'abri avant la modification
          Ecrire(r, v => v.Active);
        } else {
          bool deja = r.Valeurs.All(v => o.GetValue(v.Repere) is string s && Equals(Reglage.Decoder(s)?.ToString(), v.Active.ToString()));      // entièrement activé avant Limpide : l'origine ne couperait rien
          Ecrire(r, v => !deja && o.GetValue(v.Repere) is string s ? Reglage.Decoder(s) : v.Defaut);
          foreach (var v in r.Valeurs) o.DeleteValue(v.Repere, false);
        }
      }
      r.Apres?.Invoke(oui); Ranger();
    }
    /// <summary>Remet exactement les valeurs d'avant Limpide.</summary>
    public static void ToutRendre() {
      using (var pc = Pc()) using (var o = pc.OpenSubKey(ORIGINES, true)) {
        if (o == null) return;
        foreach (var r in Tous.Where(r => r.Valeurs.All(v => o.GetValue(v.Repere) is string))) {
          Ecrire(r, v => Reglage.Decoder((string)o.GetValue(v.Repere))); r.Apres?.Invoke(r.Actif);
          foreach (var v in r.Valeurs) o.DeleteValue(v.Repere, false);
        }
      }
      Ranger();
    }
    static void Ranger() { using (var pc = Pc()) { bool vide; using (var o = pc.OpenSubKey(ORIGINES)) vide = o != null && o.ValueCount == 0 && o.SubKeyCount == 0; if (vide) pc.DeleteSubKey(ORIGINES, false); } }

    /// <summary>« rendre », ou « edge=1,widgets=0 ». Rien d'autre n'est accepté : ce code tourne en administrateur.</summary>
    public static bool Executer(string quoi) {
      try {
        int q = quoi.LastIndexOf(';'); if (q >= 0) { var sid = quoi.Substring(q + 1); if (!System.Text.RegularExpressions.Regex.IsMatch(sid, @"\AS-1-(5-21|12-1)(-\d{1,10}){4}\z")) return false; using (var k = Registry.Users.OpenSubKey(sid)) if (k == null) return false; Valeur.Qui = sid; quoi = quoi.Substring(0, q); }
        if (quoi.StartsWith("reparer:")) return Problemes.Executer(quoi.Substring(8));
        if (quoi == "rendre") { ToutRendre(); return true; }
        var l = quoi.Split(',').Select(x => x.Split('=')).Select(x => (r: Tous.Single(r => r.Id == x[0]), oui: x[1] == "1")).ToList();
        foreach (var x in l) Mettre(x.r, x.oui);
        return l.All(x => x.r.Actif == x.oui);
      } catch { return false; }
    }

    // ---- Côté utilisateur ----
    /// <summary>Vrai si Limpide a modifié des réglages du PC.</summary>
    public static bool Touche { get { using (var pc = Pc()) using (var o = pc.OpenSubKey(ORIGINES)) return o != null && o.ValueCount > 0; } }

    /// <summary>Demande l'autorisation une seule fois pour tous les changements. Faux si elle est refusée ou si un réglage n'a pas pris.</summary>
    public static async Task<bool> Demander(string quoi) {
      try {
        using (var p = Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, "--admin " + quoi + (quoi.StartsWith("reparer:") ? "" : ";" + System.Security.Principal.WindowsIdentity.GetCurrent().User.Value)) { Verb = "runas", UseShellExecute = true })) { await Task.Run(() => p.WaitForExit()).ConfigureAwait(false); return p.ExitCode == 0; }
      } catch (System.ComponentModel.Win32Exception) { return false; }        // « Non » à la demande de Windows
    }
    public static void Ouvrir(Outil o) {
      try {
        var d = o.Programme != null ? new ProcessStartInfo(Systeme(o.Programme), o.Options) : new ProcessStartInfo(Systeme("cmd.exe"), $"/c title Limpide : {o.Titre} & {o.Ordre} & echo. & pause");
        if (!o.Simple) d.Verb = "runas"; d.UseShellExecute = true; using (Process.Start(d)) { }
      } catch (System.ComponentModel.Win32Exception) { }
    }
  }
}
