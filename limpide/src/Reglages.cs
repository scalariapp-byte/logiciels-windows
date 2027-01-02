using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Win32;

namespace Limpide {
  /// <summary>Une valeur de registre : ce qu'on écrit quand le réglage est activé, et la valeur de Windows sinon (null = absente).</summary>
  class Valeur {
    public string Cle, Nom; public object Active, Defaut; public bool Machine, Protegee;      // Machine : commun à tout le PC (HKLM) ; Protegee : à l'utilisateur, mais seul un administrateur peut l'écrire
    /// <summary>Côté administrateur : l'utilisateur qui a fait la demande. Ce n'est pas forcément le compte qui a donné son accord.</summary>
    public static string Qui;
    static string Moi => Qui ?? System.Security.Principal.WindowsIdentity.GetCurrent().User.Value;
    RegistryKey Ruche() => Protegee && Qui != null ? Registry.Users.OpenSubKey(Qui, true) : Machine ? RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64) : Registry.CurrentUser;
    public Valeur(string cle, string nom, object active, object defaut) { Cle = cle; Nom = nom; Active = active; Defaut = defaut; }
    public string Repere => (Protegee ? Moi + "\\" : "") + Cle + "|" + Nom;
    public object Lire() { using (var k = Ruche().OpenSubKey(Cle)) return k?.GetValue(Nom); }
    public void Ecrire(object v) {
      if (v == null) { using (var k = Ruche().OpenSubKey(Cle, true)) k?.DeleteValue(Nom, false); return; }
      using (var k = Ruche().CreateSubKey(Cle)) k.SetValue(Nom, v, v is int ? RegistryValueKind.DWord : RegistryValueKind.String);
    }
  }

  /// <summary>Un réglage de Windows, réversible : la valeur d'origine est gardée dans la config.</summary>
  class Reglage {
    public string Titre, Detail; public Valeur[] Valeurs; public Action Apres; public bool Explorateur, Agacant; public string CleCreee;

    public bool Actif => Valeurs.All(v => Equals(v.Lire()?.ToString(), v.Active.ToString()));

    public void Mettre(bool oui) {
      Config.I.Relire(); var o = Config.I.Origines;
      if (oui) {
        foreach (var v in Valeurs) if (!o.ContainsKey(v.Repere)) o[v.Repere] = Coder(v.Lire());
        Config.I.Ecrire(true);                     // l'original est à l'abri avant la modification
        foreach (var v in Valeurs) v.Ecrire(v.Active);
      } else {
        bool deja = Valeurs.All(v => o.TryGetValue(v.Repere, out var s) && Equals(Decoder(s)?.ToString(), v.Active.ToString()));      // entièrement activé avant Limpide : l'origine ne couperait rien
        foreach (var v in Valeurs) {
          object avant = o.TryGetValue(v.Repere, out var s) ? Decoder(s) : v.Defaut;
          if (deja) avant = v.Defaut;
          v.Ecrire(avant); o.Remove(v.Repere);
        }
        if (CleCreee != null) Registry.CurrentUser.DeleteSubKeyTree(CleCreee, false);
        Config.I.Ecrire(true);
      }
      Apres?.Invoke();
      Natif.Diffuser("Environment");
    }

    public static string Coder(object v) => v == null ? "-" : v is int i ? "d:" + i : "s:" + v;
    public static object Decoder(string s) => s == "-" ? null : s.StartsWith("d:") ? int.Parse(s.Substring(2)) : (object)s.Substring(2);

    /// <summary>Remet exactement les valeurs d'avant Limpide.</summary>
    public static void ToutRendre() {
      Config.I.Relire();
      foreach (var r in Tous) {
        bool touche = false;
        foreach (var v in r.Valeurs) if (Config.I.Origines.TryGetValue(v.Repere, out var s)) {
          v.Ecrire(Decoder(s)); Config.I.Origines.Remove(v.Repere); touche = true;
          if (r.CleCreee != null && s == "-") Registry.CurrentUser.DeleteSubKeyTree(r.CleCreee, false);
        }
        if (touche) r.Apres?.Invoke();
      }
      Config.I.Ecrire(true); Natif.Diffuser("Environment");
    }

    const string CV = @"Software\Microsoft\Windows\CurrentVersion\", CDM = CV + "ContentDeliveryManager", AV = CV + @"Explorer\Advanced", MENU = @"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}";
    public static bool Windows11 => Environment.OSVersion.Version.Build >= 22000;

    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")] static extern bool Param(uint quoi, int t, ref Drapeau d, uint ou);
    struct Drapeau { public int Taille, V; }
    const string ACC = @"Control Panel\Accessibility\";
    /// <summary>Le raccourci des aides au clavier : on n'éteint que lui, une aide déjà allumée le reste.</summary>
    static Valeur Raccourci(string cle, int origine) { int v; using (var k = Registry.CurrentUser.OpenSubKey(ACC + cle)) v = int.TryParse(k?.GetValue("Flags")?.ToString(), out var x) ? x : origine; return new Valeur(ACC + cle, "Flags", (v & ~4).ToString(), (v | 4).ToString()); }
    static void AidesClavier() {
      foreach (var (cle, quoi) in new[] { ("StickyKeys", 0x3Bu), ("ToggleKeys", 0x35u) }) using (var k = Registry.CurrentUser.OpenSubKey(ACC + cle)) if (int.TryParse(k?.GetValue("Flags")?.ToString(), out var v)) { var d = new Drapeau { Taille = 8, V = v }; Param(quoi, 8, ref d, 0); }
    }

    static void DelaiMenus() {
      using (var k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop"))
        if (uint.TryParse(k?.GetValue("MenuShowDelay")?.ToString() ?? "400", out var ms)) Natif.SystemParametersInfo(0x6B, ms, IntPtr.Zero, 0);
    }

    public static readonly List<Reglage> Tous = Creer();
    static List<Reglage> Creer() {
      var l = new List<Reglage> {
        new Reglage { Agacant = true, Titre = "Retirer « Terminons la configuration de votre PC »", Detail = "L'écran bleu qui revient après une mise à jour pour vendre OneDrive, Edge et Microsoft 365.",
          Valeurs = new[] { new Valeur(CV + "UserProfileEngagement", "ScoobeSystemSettingEnabled", 0, 1), new Valeur(CDM, "SubscribedContent-310093Enabled", 0, 1) } },
        new Reglage { Agacant = true, Titre = "Écran de verrouillage sans astuces", Detail = "Garde ton image, retire les phrases et les liens posés dessus.",
          Valeurs = new[] { new Valeur(CDM, "RotatingLockScreenOverlayEnabled", 0, 1), new Valeur(CDM, "SubscribedContent-338387Enabled", 0, 1) } },
        new Reglage { Agacant = true, Titre = "Ne plus proposer les touches rémanentes", Detail = "Plus de fenêtre quand tu appuies cinq fois sur Maj, souvent en plein jeu. Une aide que tu utilises déjà reste allumée.", Apres = AidesClavier,
          Valeurs = new[] { Raccourci("StickyKeys", 510), Raccourci("ToggleKeys", 62), Raccourci("Keyboard Response", 126) } },
        new Reglage { Agacant = true, Titre = "Couper « Essayez cette fonction » et « Notez Windows »", Detail = "Les conseils et les questionnaires envoyés en notification. Celles de tes applis ne changent pas.",
          Valeurs = new[] { new Valeur(CV + @"Notifications\Settings\Windows.SystemToast.Suggested", "Enabled", 0, null), new Valeur(@"Software\Microsoft\Siuf\Rules", "NumberOfSIUFInPeriod", 0, null) } },
        new Reglage { Titre = "Retirer les publicités de Windows", Detail = "Suggestions du menu Démarrer et des Paramètres, et applis installées sans demander.",
          Valeurs = new[] { "SubscribedContent-338388Enabled", "SubscribedContent-338389Enabled", "SubscribedContent-338393Enabled", "SubscribedContent-353694Enabled", "SubscribedContent-353696Enabled", "SystemPaneSuggestionsEnabled", "SilentInstalledAppsEnabled", "SoftLandingEnabled" }
            .Select(n => new Valeur(CDM, n, 0, 1)).ToArray() },
        new Reglage { Titre = "Bloquer le pistage publicitaire", Detail = "Coupe l'identifiant publicitaire et les conseils basés sur ton utilisation.",
          Valeurs = new[] { new Valeur(CV + "AdvertisingInfo", "Enabled", 0, 1), new Valeur(CV + "Privacy", "TailoredExperiencesWithDiagnosticDataEnabled", 0, 1) } },
        new Reglage { Titre = "Couper l'enregistrement des jeux en arrière-plan", Detail = "Libère un peu de carte graphique en jeu. Laisse-le désactivé si tu enregistres tes parties avec la Game Bar.",
          Valeurs = new[] { new Valeur(@"System\GameConfigStore", "GameDVR_Enabled", 0, 1), new Valeur(CV + "GameDVR", "AppCaptureEnabled", 0, 1) } },
        new Reglage { Titre = "Couper les animations et la transparence", Detail = "Les fenêtres s'ouvrent d'un coup. Soulage surtout les vieux PC. Complet à la prochaine ouverture de session.",
          Valeurs = new[] { new Valeur(PERSO, "EnableTransparency", 0, 1), new Valeur(AV, "TaskbarAnimations", 0, 1), new Valeur(@"Control Panel\Desktop\WindowMetrics", "MinAnimate", "0", "1") } },
        new Reglage { Titre = "Menus instantanés", Detail = "Les sous-menus s'ouvrent sans les 0,4 seconde d'attente de Windows.",
          Valeurs = new[] { new Valeur(@"Control Panel\Desktop", "MenuShowDelay", "40", "400") }, Apres = DelaiMenus },
        new Reglage { Titre = "Afficher les extensions de fichiers", Detail = "« facture.pdf.exe » ne peut plus se faire passer pour un PDF.", Explorateur = true,
          Valeurs = new[] { new Valeur(AV, "HideFileExt", 0, 1) } },
      };
      if (Windows11) l.Add(new Reglage { Titre = "Menu du clic droit complet", Detail = "Affiche directement toutes les options, sans « Afficher d'autres options ».", Explorateur = true, CleCreee = MENU,
        Valeurs = new[] { new Valeur(MENU + @"\InprocServer32", "", "", null) } });
      if (Windows11) l.Insert(1, new Reglage { Agacant = true, Titre = "Vider « Recommandations » du menu Démarrer", Detail = "Plus d'applis ni de fichiers proposés, et plus de place pour tes épingles. Selon ta version de Windows, le titre peut rester, vide. Les fichiers récents partent aussi du clic droit sur les applis.", Explorateur = true,
        Valeurs = new[] { new Valeur(AV, "Start_IrisRecommendations", 0, 1), new Valeur(AV, "Start_TrackDocs", 0, 1), new Valeur(AV, "Start_AccountNotifications", 0, 1), new Valeur(AV, "Start_Layout", 1, 0), new Valeur(CV + "Start", "ShowRecentList", 0, 1) } });
      return l;
    }

    // ---- Thème clair / sombre ----
    const string PERSO = CV + @"Themes\Personalize";
    public static bool Sombre {
      get { using (var k = Registry.CurrentUser.OpenSubKey(PERSO)) return !(k?.GetValue("AppsUseLightTheme") is int i) ? false : i == 0; }
      set {
        using (var k = Registry.CurrentUser.CreateSubKey(PERSO)) { k.SetValue("AppsUseLightTheme", value ? 0 : 1); k.SetValue("SystemUsesLightTheme", value ? 0 : 1); }
        Natif.Diffuser("ImmersiveColorSet");
      }
    }
  }
}
