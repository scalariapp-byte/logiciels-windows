using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace Limpide {
  /// <summary>Haut-parleurs et micros : la liste, et celui que Windows utilise.</summary>
  static class Appareils {
    
    [ComImport, Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")] class Politique { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IEnum { [PreserveSig] int EnumAudioEndpoints(int flux, int etat, out IListe l); [PreserveSig] int GetDefaultAudioEndpoint(int flux, int role, out IAppareil d); }
    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IListe { [PreserveSig] int GetCount(out int n); [PreserveSig] int Item(int i, out IAppareil d); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IAppareil { [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, out IntPtr o); [PreserveSig] int OpenPropertyStore(int mode, out IProprietes p); [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id); }
    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IProprietes { [PreserveSig] int GetCount(out int n); [PreserveSig] int GetAt(int i, out Cle k); [PreserveSig] int GetValue(ref Cle k, out Variante v); }
    [ComImport, Guid("F8679F50-850A-41CF-9C72-430F290290C8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IPolitique { void a(); void b(); void c(); void d(); void e(); void f(); void g(); void h(); void i(); void j(); [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int role); }
    [StructLayout(LayoutKind.Sequential)] struct Cle { public Guid G; public int P; }
    [StructLayout(LayoutKind.Explicit, Size = 24)] struct Variante { [FieldOffset(0)] public short Type; [FieldOffset(8)] public IntPtr Mot; }
    [DllImport("ole32.dll")] static extern int PropVariantClear(ref Variante v);
    /// <summary>sortie : haut-parleurs et casques ; sinon les micros.</summary>
    public static List<(string id, string nom, bool choisi)> Lister(bool sortie) {
      var r = new List<(string, string, bool)>(); try { var e = (IEnum)Sons.Appareils(); string moi = null; if (e.GetDefaultAudioEndpoint(sortie ? 0 : 1, 1, out var d) == 0) d.GetId(out moi); if (e.EnumAudioEndpoints(sortie ? 0 : 1, 1, out var l) != 0) return r; l.GetCount(out var n);
        for (int i = 0; i < n; i++) { if (l.Item(i, out var a) != 0 || a.GetId(out var id) != 0 || a.OpenPropertyStore(0, out var p) != 0) continue; var k = new Cle { G = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), P = 14 }; if (p.GetValue(ref k, out var v) != 0) continue; var nom = v.Type == 31 ? Marshal.PtrToStringUni(v.Mot) : null; PropVariantClear(ref v); r.Add((id, nom ?? "Appareil", id == moi)); } } catch (Exception e) { Journal.Note("son", e); } return r;
    }
    public static bool Choisir(string id) { try { var p = (IPolitique)new Politique(); bool ok = true; for (int i = 0; i < 3; i++) ok &= p.SetDefaultEndpoint(id, i) == 0; return ok; } catch (Exception e) { Journal.Note("son", e); return false; } }
  }

  /// <summary>Définition et fréquence de chaque écran.</summary>
  static class Ecrans {
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] public struct Mode {
      [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Nom; public short Spec, Pilote, Taille, Extra; public int Champs, X, Y, Sens, Sortie; public short Couleur, Duplex, YRes, TT, Assemble; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Forme; public short Log; public int Bits, L, H, Drapeaux, Hz, a, b, c, d, e, f, g, h;
    }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct Carte { public int Taille; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Nom; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Texte; public int Etat; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Id; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Cle; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplayDevices(string d, int i, ref Carte c, int f);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplaySettings(string d, int i, ref Mode m);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int ChangeDisplaySettingsEx(string d, ref Mode m, IntPtr h, int f, IntPtr p);
    static Mode Neuf() => new Mode { Taille = (short)Marshal.SizeOf(typeof(Mode)) };
    public static List<(string ecran, string nom, bool principal)> Lister() { var r = new List<(string, string, bool)>(); for (int i = 0; i < 16; i++) { var c = new Carte { Taille = Marshal.SizeOf(typeof(Carte)) }; if (!EnumDisplayDevices(null, i, ref c, 0)) break; if ((c.Etat & 1) == 0) continue; var m = new Carte { Taille = c.Taille }; r.Add((c.Nom, EnumDisplayDevices(c.Nom, 0, ref m, 0) && m.Texte != "" ? m.Texte : "Écran " + (r.Count + 1), (c.Etat & 4) != 0)); } return r.OrderByDescending(x => x.Item3).ToList(); }
    public static Mode? Actuel(string e) { var m = Neuf(); return EnumDisplaySettings(e, -1, ref m) ? m : (Mode?)null; }
    public static List<Mode> Modes(string e) { var l = new List<Mode>(); var a = Actuel(e); for (int i = 0; i < 4000; i++) { var m = Neuf(); if (!EnumDisplaySettings(e, i, ref m)) break; if (m.Bits == (a?.Bits ?? 32) && m.L >= 800 && m.H >= 600) l.Add(m); } return l.GroupBy(m => (m.L, m.H, m.Hz)).Select(g => g.First()).OrderByDescending(m => (long)m.L * m.H).ThenByDescending(m => m.Hz).ToList(); }
    /// <summary>garder : faux pour un essai, que Windows oublie au redémarrage.</summary>
    public static bool Mettre(string e, Mode m, bool garder) { m.Champs = 0x40000 | 0x80000 | 0x100000 | 0x400000; return ChangeDisplaySettingsEx(e, ref m, IntPtr.Zero, 2, IntPtr.Zero) == 0 && ChangeDisplaySettingsEx(e, ref m, IntPtr.Zero, garder ? 1 : 0, IntPtr.Zero) == 0; }
  }

  /// <summary>Souris et clavier, comme dans l'ancien panneau de configuration.</summary>
  static class Gestuelle {
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", SetLastError = true)] static extern bool Lire(int a, int b, ref int v, int f);
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", SetLastError = true)] static extern bool Ecrire(int a, int b, IntPtr v, int f);
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", SetLastError = true)] static extern bool Trois(int a, int b, [In, Out] int[] v, int f);
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool Texte(int a, int b, string v, int f);
    [DllImport("user32.dll")] static extern int GetDoubleClickTime(); [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
    static int L(int a) { int v = 0; Lire(a, 0, ref v, 0); return v; }
    public static int Vitesse { get => L(0x70); set => Ecrire(0x71, 0, (IntPtr)value, 3); }             // 1 à 20
    public static int Molette { get => L(0x68); set => Ecrire(0x69, value, IntPtr.Zero, 3); }
    public static int DoubleClic { get => GetDoubleClickTime(); set => Ecrire(0x20, value, IntPtr.Zero, 3); }
    public static bool Gaucher { get => GetSystemMetrics(23) != 0; set => Ecrire(0x21, value ? 1 : 0, IntPtr.Zero, 3); }
    public static bool Precision { get { var t = new int[3]; Trois(3, 0, t, 0); return t[2] != 0; } set => Trois(4, 0, value ? new[] { 6, 10, 1 } : new[] { 0, 0, 0 }, 3); }
    public static int Attente { get => L(0x16); set => Ecrire(0x17, value, IntPtr.Zero, 3); }           // 0 à 3
    public static int Repetition { get => L(0x0A); set => Ecrire(0x0B, value, IntPtr.Zero, 3); }        // 0 à 31
    public static bool Fond(string image) => Texte(0x14, 0, image, 3);
    public static bool Animations { get => L(0x1042) != 0; set => Ecrire(0x1043, 0, (IntPtr)(value ? 1 : 0), 3); }
    public static int Trait { get => L(0x2006); set => Ecrire(0x2007, 0, (IntPtr)value, 3); }           // épaisseur du curseur dans un texte
    /// <summary>Cinq appuis sur Maj et Windows propose les touches rémanentes : ce raccourci, et lui seul.</summary>
    public static bool Remanentes { get { var t = new[] { 8, 0 }; return Trois(0x3A, 8, t, 0) && (t[1] & 4) != 0; } set { var t = new[] { 8, 0 }; if (Trois(0x3A, 8, t, 0)) { t[1] = value ? t[1] | 4 : t[1] & ~4; Trois(0x3B, 8, t, 3); } } }
    /// <summary>De 32 (normal) à 160.</summary>
    public static int Pointeur { get { using (var k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors")) return k?.GetValue("CursorBaseSize") is int i ? i : 32; } set { using (var k = Registry.CurrentUser.CreateSubKey(@"Control Panel\Cursors")) k.SetValue("CursorBaseSize", value, RegistryValueKind.DWord); Ecrire(0x2029, 0, (IntPtr)value, 1); } }
  }

  /// <summary>Quand l'écran s'éteint et quand le PC s'endort.</summary>
  static class Veille {
    [DllImport("powrprof.dll")] static extern uint PowerGetActiveScheme(IntPtr r, out IntPtr s); [DllImport("powrprof.dll")] static extern uint PowerSetActiveScheme(IntPtr r, IntPtr s); [DllImport("kernel32.dll")] static extern IntPtr LocalFree(IntPtr p);
    [DllImport("powrprof.dll")] static extern uint PowerReadACValueIndex(IntPtr r, IntPtr s, ref Guid g, ref Guid k, out uint v); [DllImport("powrprof.dll")] static extern uint PowerReadDCValueIndex(IntPtr r, IntPtr s, ref Guid g, ref Guid k, out uint v);
    [DllImport("powrprof.dll")] static extern uint PowerWriteACValueIndex(IntPtr r, IntPtr s, ref Guid g, ref Guid k, uint v); [DllImport("powrprof.dll")] static extern uint PowerWriteDCValueIndex(IntPtr r, IntPtr s, ref Guid g, ref Guid k, uint v);
    static (Guid, Guid) Quoi(bool ecran) => ecran ? (new Guid("7516b95f-f776-4464-8c53-06167f40cc99"), new Guid("3c0bc021-c8a8-4e07-a973-6b14cbcb2b7e")) : (new Guid("238c9fa8-0aad-41ed-83f4-97be242c8f20"), new Guid("29f6c1db-86da-48c5-9fdb-f2b67b1f44da"));
    /// <summary>En minutes ; 0 = jamais ; -1 = Windows ne le dit pas.</summary>
    public static int Lire(bool ecran, bool secteur) { if (PowerGetActiveScheme(IntPtr.Zero, out var s) != 0) return -1; try { var (g, k) = Quoi(ecran); uint v; return (secteur ? PowerReadACValueIndex(IntPtr.Zero, s, ref g, ref k, out v) : PowerReadDCValueIndex(IntPtr.Zero, s, ref g, ref k, out v)) == 0 ? (int)((v + 59) / 60) : -1; } finally { LocalFree(s); } }
    public static bool Mettre(bool ecran, bool secteur, int minutes) { if (PowerGetActiveScheme(IntPtr.Zero, out var s) != 0) return false; try { var (g, k) = Quoi(ecran); var v = (uint)minutes * 60; return (secteur ? PowerWriteACValueIndex(IntPtr.Zero, s, ref g, ref k, v) : PowerWriteDCValueIndex(IntPtr.Zero, s, ref g, ref k, v)) == 0 && PowerSetActiveScheme(IntPtr.Zero, s) == 0; } finally { LocalFree(s); } }
    static readonly Guid Boutons = new Guid("4f971e89-eebd-4455-a8de-9e59040e7347"), Marche = new Guid("7648efa3-dd9c-4e3e-b566-50f929386280");
    /// <summary>Ce que fait le bouton du boîtier : 0 rien, 1 veille, 2 veille prolongée, 3 éteindre, 4 éteindre l'écran ; -1 = Windows ne le dit pas.</summary>
    public static int Bouton { get { if (PowerGetActiveScheme(IntPtr.Zero, out var s) != 0) return -1; try { var g = Boutons; var k = Marche; return PowerReadACValueIndex(IntPtr.Zero, s, ref g, ref k, out uint v) == 0 ? (int)v : -1; } finally { LocalFree(s); } } }
    public static bool MettreBouton(int v) { if (PowerGetActiveScheme(IntPtr.Zero, out var s) != 0) return false; try { var g = Boutons; var k = Marche; return PowerWriteACValueIndex(IntPtr.Zero, s, ref g, ref k, (uint)v) == 0 && PowerWriteDCValueIndex(IntPtr.Zero, s, ref g, ref k, (uint)v) == 0 && PowerSetActiveScheme(IntPtr.Zero, s) == 0; } finally { LocalFree(s); } }
  }

  /// <summary>Les programmes installés, et leur propre désinstalleur.</summary>
  class Installe {
    public string Nom, Editeur, Version, Ordre, Image, Dossier, Silence, Cle; public RegistryHive Ou; public RegistryView Vue; public long Poids;
    /// <summary>Toujours dans la liste de Windows ?</summary>
    public bool Encore() { try { using (var b = RegistryKey.OpenBaseKey(Ou, Vue)) using (var k = b.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + Cle)) return k?.GetValue("UninstallString") != null; } catch { return true; } }
    public static List<Installe> Lister() {
      var r = new List<Installe>(); foreach (var (h, v) in new[] { (RegistryHive.LocalMachine, RegistryView.Registry64), (RegistryHive.LocalMachine, RegistryView.Registry32), (RegistryHive.CurrentUser, RegistryView.Default) }) try { using (var b = RegistryKey.OpenBaseKey(h, v)) using (var k = b.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall")) { if (k == null) continue; foreach (var n in k.GetSubKeyNames()) using (var x = k.OpenSubKey(n)) { string T(string q) => x?.GetValue(q) as string ?? ""; var nom = T("DisplayName").Trim(); var o = T("UninstallString").Trim(); if (nom == "" || o == "" || x.GetValue("SystemComponent") is int c && c == 1 || T("ParentKeyName") != "" || T("ReleaseType") != "") continue; r.Add(new Installe { Nom = nom, Editeur = T("Publisher"), Version = T("DisplayVersion"), Ordre = o, Silence = T("QuietUninstallString"), Cle = n, Ou = h, Vue = v, Dossier = T("InstallLocation"), Image = T("DisplayIcon").Split(',')[0].Trim('"', ' '), Poids = x.GetValue("EstimatedSize") is int p ? p * 1024L : 0 }); } } } catch (Exception e) { Journal.Note("programmes", e); }
      return r.GroupBy(x => (x.Nom, x.Version)).Select(g => g.First()).OrderBy(x => x.Nom, StringComparer.CurrentCultureIgnoreCase).ToList();
    }
    /// <summary>Sépare le programme de ses options. Un désinstalleur MSI écrit « /I » (modifier) là où il faut « /X » (enlever).</summary>
    public static (string exe, string options) Decouper(string o) {
      o = Environment.ExpandEnvironmentVariables(o.Trim()); string e, a = ""; if (o.StartsWith("\"")) { int i = o.IndexOf('"', 1); if (i < 0) return (o.Trim('"'), ""); e = o.Substring(1, i - 1); a = o.Substring(i + 1).Trim(); } else { int i = o.IndexOf(".exe", StringComparison.OrdinalIgnoreCase); if (i < 0) return (o, ""); e = o.Substring(0, i + 4); a = o.Substring(i + 4).Trim(); }
      if (Path.GetFileNameWithoutExtension(e).Equals("msiexec", StringComparison.OrdinalIgnoreCase)) a = System.Text.RegularExpressions.Regex.Replace(a, @"(?i)(^|\s)/I\s*(?=\{)", "$1/X"); return (e, a);
    }
  }

  /// <summary>Caméra, micro, position : ce que les applis ont le droit d'utiliser sur ce compte.</summary>
  static class Acces {
    const string OU = @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\";
    public static bool Lire(string quoi) { using (var k = Registry.CurrentUser.OpenSubKey(OU + quoi)) return (k?.GetValue("Value") as string) != "Deny"; }
    public static void Mettre(string quoi, bool oui) { using (var k = Registry.CurrentUser.CreateSubKey(OU + quoi)) k.SetValue("Value", oui ? "Allow" : "Deny"); }
  }

  /// <summary>Tout ce que Windows éparpille : ses Paramètres, l'ancien Panneau de configuration et ses outils. Une seule liste, une seule recherche.</summary>
  static class Annuaire {
    public class Page { public string Groupe, Nom, Mots, Cible; }
    static readonly string liste = @"Écran et son
Écran|resolution luminosite echelle moniteur taille texte|ms-settings:display
Éclairage nocturne|nuit orange bleu yeux|ms-settings:nightlight
Carte graphique|gpu jeux performances|ms-settings:display-advancedgraphics
Plusieurs écrans et fréquence|hz moniteur second|ms-settings:display-advanced
Son|volume micro haut parleur casque|ms-settings:sound
Mélangeur de volume|application son volume|ms-settings:apps-volume
Son, ancien panneau|lecture enregistrement communications bips|control mmsys.cpl
Calibrer les couleurs|ecran couleur gamma|dccw.exe
Gestion des couleurs|profil icc|colorcpl.exe
Texte plus net (ClearType)|police flou lisible|cttune.exe
Projeter vers ce PC|miracast sans fil|ms-settings:project
Réseau
Wi-Fi|internet reseau sans fil mot de passe|ms-settings:network-wifi
Câble Ethernet|internet ip dns|ms-settings:network-ethernet
VPN|reseau prive|ms-settings:network-vpn
Point d'accès mobile|partage connexion hotspot|ms-settings:network-mobilehotspot
Mode avion|couper ondes|ms-settings:network-airplanemode
Proxy|serveur mandataire|ms-settings:network-proxy
État du réseau|internet consommation donnees|ms-settings:network-status
Cartes réseau|adaptateur ip fixe dns desactiver|control ncpa.cpl
Centre Réseau et partage|partage fichiers reseau prive public|control /name Microsoft.NetworkAndSharingCenter
Options Internet|proxy certificat ancien explorer|control inetcpl.cpl
Pare-feu|bloquer programme port|control firewall.cpl
Pare-feu, règles détaillées|regle port entrant sortant|wf.msc
Bureau à distance, autoriser|controler pc distance rdp|ms-settings:remotedesktop
Se connecter à un autre PC|bureau distance rdp|mstsc.exe
Appareils
Bluetooth|casque manette souris jumeler|ms-settings:bluetooth
Appareils connectés|usb peripherique|ms-settings:connecteddevices
Imprimantes et scanners|imprimer scanner|ms-settings:printers
Souris|curseur molette bouton|ms-settings:mousetouchpad
Souris, ancien panneau|pointeur curseur theme double clic|control main.cpl
Pavé tactile|gestes touchpad|ms-settings:devices-touchpad
Clavier et saisie|correction frappe suggestions|ms-settings:typing
Stylet|tablette encre|ms-settings:pen
Exécution automatique|cle usb autoplay|ms-settings:autoplay
USB|erreurs charge|ms-settings:usb
Manettes de jeu|joystick calibrer|control joy.cpl
Gestionnaire de périphériques|pilote driver materiel inconnu|devmgmt.msc
Périphériques et imprimantes|materiel ancien|control printers
Téléphone|android iphone lier mobile|ms-settings:mobile-devices
Apparence
Fond d'écran|image bureau arriere plan|ms-settings:personalization-background
Couleurs|sombre clair accent transparence|ms-settings:colors
Thèmes de Windows|icones bureau curseur|ms-settings:themes
Écran de verrouillage|image connexion|ms-settings:lockscreen
Écran de veille|economiseur ecran|control desk.cpl,,@screensaver
Menu Démarrer|epingler recommandations|ms-settings:personalization-start
Barre des tâches|aligner icones widgets|ms-settings:taskbar
Polices|police ecriture installer|ms-settings:fonts
Icônes du bureau|corbeille ordinateur|rundll32.exe shell32.dll,Control_RunDLL desk.cpl,,0
Options des dossiers|fichiers caches extensions explorateur|control folders
Effets visuels|animation performances ombre|SystemPropertiesPerformance.exe
Multitâche|fenetres ancrage alt tab bureaux|ms-settings:multitasking
Applications
Applications installées|desinstaller supprimer programme|ms-settings:appsfeatures
Programmes et fonctionnalités|desinstaller ancien panneau|control appwiz.cpl
Applications par défaut|navigateur ouvrir avec pdf|ms-settings:defaultapps
Applications au démarrage|lancement auto|ms-settings:startupapps
Fonctionnalités facultatives|ajouter composant|ms-settings:optionalfeatures
Composants de Windows|hyper-v sandbox wsl net framework|optionalfeatures.exe
Cartes hors connexion|plan gps|ms-settings:maps
Jeux : mode jeu|xbox performances|ms-settings:gaming-gamemode
Jeux : captures|enregistrer ecran video|ms-settings:gaming-gamedvr
Xbox Game Bar|barre jeu|ms-settings:gaming-gamebar
Comptes et sécurité
Ton compte|photo profil microsoft|ms-settings:yourinfo
Connexion et code PIN|mot de passe empreinte visage hello|ms-settings:signinoptions
Comptes de messagerie|mail ajouter|ms-settings:emailandaccounts
Famille et autres comptes|enfant utilisateur invite|ms-settings:otherusers
Synchronisation|sauvegarde onedrive parametres|ms-settings:sync
Comptes, ancien panneau|utilisateur type administrateur|control userpasswords
Comptes, gestion avancée|ouverture automatique session|netplwiz.exe
Mots de passe enregistrés par Windows|identifiants credential|control /name Microsoft.CredentialManager
Sécurité Windows|antivirus virus defender|windowsdefender:
Contrôle des comptes (UAC)|autorisation administrateur demande|UserAccountControlSettings.exe
Localiser mon appareil|perdu vole|ms-settings:findmydevice
Chiffrement du disque|bitlocker cle|control /name Microsoft.BitLockerDriveEncryption
Certificats|certificat utilisateur|certmgr.msc
Stratégie de sécurité locale|mot de passe regles|secpol.msc
Utilisateurs et groupes locaux|compte administrateur|lusrmgr.msc
Confidentialité
Confidentialité, général|publicite pistage|ms-settings:privacy-general
Diagnostics|telemetrie donnees microsoft|ms-settings:privacy-feedback
Historique d'activité|activite|ms-settings:privacy-activityhistory
Caméra|webcam autoriser|ms-settings:privacy-webcam
Micro|autoriser ecoute|ms-settings:privacy-microphone
Position|localisation gps|ms-settings:privacy-location
Notifications des applis|autoriser|ms-settings:privacy-notifications
Applis en arrière-plan|batterie|ms-settings:privacy-backgroundapps
Accès aux fichiers|documents images autoriser|ms-settings:privacy-broadfilesystemaccess
Recherche Windows|indexation fichiers|ms-settings:cortana-windowssearch
Options d'indexation|recherche lente reconstruire|control /name Microsoft.IndexingOptions
Système
À propos de ce PC|version windows processeur memoire nom|ms-settings:about
Windows Update|mise a jour|ms-settings:windowsupdate
Historique des mises à jour|desinstaller mise a jour|ms-settings:windowsupdate-history
Alimentation et veille|batterie eteindre ecran|ms-settings:powersleep
Modes d'alimentation|performances economie ancien panneau|control powercfg.cpl
Batterie|economiseur autonomie|ms-settings:batterysaver
Stockage|place disque espace temporaire|ms-settings:storagesense
Notifications|ne pas deranger|ms-settings:notifications
Presse-papiers|historique copier coller|ms-settings:clipboard
Activation|cle licence windows|ms-settings:activation
Récupération|reinitialiser remettre a zero demarrage avance|ms-settings:recovery
Résolution des problèmes|depannage reparer|ms-settings:troubleshoot
Espace développeur|mode developpeur|ms-settings:developers
Propriétés système|nom ordinateur domaine|SystemPropertiesComputerName.exe
Paramètres système avancés|memoire virtuelle demarrage profil|SystemPropertiesAdvanced.exe
Protection du système|point restauration|SystemPropertiesProtection.exe
Variables d'environnement|path variable|rundll32.exe sysdm.cpl,EditEnvironmentVariables
Revenir à un point de restauration|restaurer systeme avant|rstrui.exe
Informations système|materiel detail|msinfo32.exe
Diagnostic DirectX|carte graphique son|dxdiag.exe
Configuration du système|demarrage sans echec boot|msconfig.exe
Sauvegarde et restauration|image systeme ancien|control /name Microsoft.BackupAndRestore
Historique des fichiers|sauvegarde documents|control /name Microsoft.FileHistory
Heure, langue et accessibilité
Date et heure|fuseau horaire horloge|ms-settings:dateandtime
Langue et région|pays francais langue|ms-settings:regionlanguage
Région, ancien panneau|format date monnaie separateur|control intl.cpl
Voix|dictee synthese parole|ms-settings:speech
Accessibilité : affichage|texte plus gros curseur|ms-settings:easeofaccess-display
Loupe|zoom agrandir|ms-settings:easeofaccess-magnifier
Contraste élevé|couleurs lisible|ms-settings:easeofaccess-highcontrast
Filtres de couleur|daltonien gris|ms-settings:easeofaccess-colorfilter
Narrateur|lecteur ecran voix|ms-settings:easeofaccess-narrator
Sous-titres|video sourd|ms-settings:easeofaccess-closedcaptioning
Accessibilité : clavier|touches remanentes|ms-settings:easeofaccess-keyboard
Outils
Gestionnaire des tâches|processus lent forcer quitter|taskmgr.exe
Gestion des disques|partition formater lettre|diskmgmt.msc
Défragmenter et optimiser|ssd trim|dfrgui.exe
Nettoyage de disque|temporaires|cleanmgr.exe
Services|service arreter demarrer|services.msc
Planificateur de tâches|tache programmee automatique|taskschd.msc
Observateur d'événements|journal erreur plantage|eventvwr.msc
Moniteur de ressources|disque processeur reseau|resmon.exe
Analyseur de performances|mesure compteur|perfmon.exe
Gestion de l'ordinateur|administration|compmgmt.msc
Diagnostic de la mémoire|ram test barrette|mdsched.exe
Stratégie de groupe|gpedit regles|gpedit.msc
Registre|regedit cle|regedit.exe
Panneau de configuration complet|ancien tout|control";
    static List<Page> tout;
    public static List<Page> Tout { get { if (tout != null) return tout; var s = Environment.SystemDirectory; var l = new List<Page>(); string g = ""; foreach (var x in liste.Replace("\r", "").Split('\n')) { var p = x.Split('|'); if (p.Length == 1) { g = x; continue; } var c = p[2].Split(' ')[0]; if ((c.EndsWith(".msc") || c.EndsWith(".exe")) && !File.Exists(Path.Combine(s, c)) && !File.Exists(Path.Combine(Path.GetDirectoryName(s), c))) continue; l.Add(new Page { Groupe = g, Nom = p[0], Mots = p[1], Cible = p[2] }); } return tout = l; } }       // certains outils n'existent pas dans Windows Famille
    public static string Net(string t) => new string((t ?? "").Normalize(NormalizationForm.FormD).Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark).ToArray()).ToLowerInvariant();
    /// <summary>La page d'ici qui remplace celle de Windows, ou rien.</summary>
    static readonly Dictionary<string, string> refaites = Refaites(@"Écran et son:Écran|Plusieurs écrans et fréquence|Son|Mélangeur de volume;Réseau et Bluetooth:Wi-Fi|Câble Ethernet|Mode avion|État du réseau|Bluetooth;Souris et clavier:Souris|Souris, ancien panneau;Imprimantes:Imprimantes et scanners|Périphériques et imprimantes;Pilotes:Gestionnaire de périphériques;Mises à jour:Windows Update;Thèmes:Fond d'écran|Thèmes de Windows;Apparence:Couleurs|Barre des tâches;Applications:Applications installées|Programmes et fonctionnalités;Démarrage:Applications au démarrage;Confidentialité:Confidentialité, général|Diagnostics|Historique d'activité|Caméra|Micro|Position;Ce PC:À propos de ce PC|Informations système;Veille et batterie:Alimentation et veille|Batterie|Modes d'alimentation;Faire de la place:Stockage|Nettoyage de disque;Bureau:Notifications;Problèmes:Résolution des problèmes;Date et heure:Date et heure|Région, ancien panneau;Accessibilité:Accessibilité : affichage|Accessibilité : clavier|Effets visuels;Ce qui consomme:Gestionnaire des tâches|Moniteur de ressources;Réglages rares:Panneau de configuration complet");
    static Dictionary<string, string> Refaites(string t) { var d = new Dictionary<string, string>(); foreach (var g in t.Split(';')) { int i = g.IndexOf(':'); foreach (var n in g.Substring(i + 1).Split('|')) d[n] = g.Substring(0, i); } return d; }
    public static string Ici(Page p) => refaites.TryGetValue(p.Nom, out var x) ? x : null;
    internal static IEnumerable<string> Remplacees => refaites.Keys;
    /// <summary>Une adresse des Paramètres de Windows : notre page à la place, si elle existe et que le bureau Limpide est là.</summary>
    public static bool Detourner(string id) {
      if (Programme.Seul != null || !Config.I.BureauActif || id == null) return false; if (id == Applis.Parametres || id.Equals("ms-settings:", StringComparison.OrdinalIgnoreCase)) { Programme.OuvrirParametres(); return true; }
      if (!id.StartsWith("ms-settings:", StringComparison.OrdinalIgnoreCase)) return false; var p = Tout.FirstOrDefault(x => x.Cible.Equals(id, StringComparison.OrdinalIgnoreCase)); var ou = p == null ? null : Ici(p); if (ou == null) return false; Programme.OuvrirParametres(ou); return true;
    }
    static readonly HashSet<string> vides = new HashSet<string>("mon ma mes le la les l de des du d un une pas plus je j comment changer regler mettre mets est et sur a au veux pour avoir trop mon pc windows ne n ce que qui".Split(' '));
    static string[] MotsDe(string t) { var l = Net(t).Split(new[] { ' ', '\'', '-', '?', '!', ',', '.' }, StringSplitOptions.RemoveEmptyEntries); var u = l.Where(x => !vides.Contains(x)).ToArray(); return u.Length > 0 ? u : l; }
    /// <summary>Pareil, avec une faute de frappe par mot.</summary>
    public static bool Presque(string cherche, string nom, string mots) { var m = Net(nom + " " + mots).Split(new[] { ' ', '\'', '(', ')', ',', ':', '-' }, StringSplitOptions.RemoveEmptyEntries); var q = MotsDe(cherche); return q.Length > 0 && q.All(c => c.Length < 4 ? m.Any(x => x.StartsWith(c)) : m.Any(x => x.Length >= c.Length - 1 && Ecart(c, x.Substring(0, Math.Min(x.Length, c.Length))) <= (c.Length > 7 ? 2 : 1))); }
    static int Ecart(string a, string b) { var d = new int[a.Length + 1, b.Length + 1]; for (int i = 0; i <= a.Length; i++) d[i, 0] = i; for (int j = 0; j <= b.Length; j++) d[0, j] = j; for (int i = 1; i <= a.Length; i++) for (int j = 1; j <= b.Length; j++) { d[i, j] = Math.Min(Math.Min(d[i - 1, j], d[i, j - 1]) + 1, d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1)); if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1]) d[i, j] = Math.Min(d[i, j], d[i - 2, j - 2] + 1); } return d[a.Length, b.Length]; }
    /// <summary>Chaque mot doit commencer un mot du nom ou des synonymes.</summary>
    public static bool Va(string cherche, string nom, string mots) { var m = Net(nom + " " + mots).Split(new[] { ' ', '\'', '(', ')', ',', ':', '-' }, StringSplitOptions.RemoveEmptyEntries); var q = MotsDe(cherche); return q.Length > 0 && q.All(x => m.Any(y => y.StartsWith(x))); }
    /// <summary>vraie : la page de Windows elle-même, même si la nôtre existe.</summary>
    public static void Ouvrir(Page p, bool vraie = false) { try { if (p.Cible.Contains(":") && !p.Cible.Contains(" ")) { if (vraie) using (Process.Start(new ProcessStartInfo(p.Cible) { UseShellExecute = true })) { } else Applis.Lancer(p.Cible); return; } int i = p.Cible.IndexOf(' '); var e = i < 0 ? p.Cible : p.Cible.Substring(0, i); using (Process.Start(new ProcessStartInfo(e == "control" ? "control.exe" : e, i < 0 ? "" : p.Cible.Substring(i + 1)) { UseShellExecute = true })) { } } catch (System.ComponentModel.Win32Exception e) { if (e.NativeErrorCode != 1223) Journal.Note("annuaire", e); } catch (Exception e) { Journal.Note("annuaire", e); } }
  }
}
