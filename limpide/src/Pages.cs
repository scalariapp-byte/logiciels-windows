using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace Limpide {
  /// <summary>La taille de tout ce qui est affiché. Windows ne la documente pas, mais c'est l'appel que fait sa propre page « Écran ».</summary>
  static class Echelle {
    [DllImport("user32.dll")] static extern int GetDisplayConfigBufferSizes(uint f, out int chemins, out int modes);
    [DllImport("user32.dll")] static extern int QueryDisplayConfig(uint f, ref int chemins, [Out] byte[] c, ref int modes, [Out] byte[] m, IntPtr t);
    [DllImport("user32.dll")] static extern int DisplayConfigGetDeviceInfo([In, Out] byte[] p); [DllImport("user32.dll")] static extern int DisplayConfigSetDeviceInfo([In] byte[] p);
    static readonly int[] Pas = { 100, 125, 150, 175, 200, 225, 250, 300, 350, 400, 450, 500 };
    static byte[] Paquet(int type, int taille, byte[] chemin, int d) { var p = new byte[taille]; BitConverter.GetBytes(type).CopyTo(p, 0); BitConverter.GetBytes(taille).CopyTo(p, 4); Array.Copy(chemin, d, p, 8, 12); return p; }       // la carte graphique et le numéro de l'écran
    static (byte[] c, int d)? Chemin(string ecran) {
      if (GetDisplayConfigBufferSizes(2, out int n, out int m) != 0 || n == 0) return null; var c = new byte[n * 72]; var mo = new byte[m * 64]; if (QueryDisplayConfig(2, ref n, c, ref m, mo, IntPtr.Zero) != 0) return null;
      for (int i = 0; i < n; i++) { var p = Paquet(1, 84, c, i * 72); if (DisplayConfigGetDeviceInfo(p) == 0 && Encoding.Unicode.GetString(p, 20, 64).TrimEnd('\0') == ecran) return (c, i * 72); } return null;
    }
    /// <summary>Les tailles possibles, et celle d'aujourd'hui ; null si Windows ne répond pas.</summary>
    public static (int[] possibles, int ici, int conseillee)? Lire(string ecran) {
      try { if (!(Chemin(ecran) is var (c, d))) return null; var p = Paquet(-3, 32, c, d); if (DisplayConfigGetDeviceInfo(p) != 0) return null; int min = BitConverter.ToInt32(p, 20), ici = BitConverter.ToInt32(p, 24), max = BitConverter.ToInt32(p, 28), zero = -min; if (zero < 0 || zero + ici < 0 || zero + max >= Pas.Length || zero + ici >= Pas.Length) return null; return (Pas.Take(zero + max + 1).ToArray(), Pas[zero + ici], Pas[zero]); } catch (Exception e) { Journal.Note("échelle", e); return null; }
    }
    public static bool Mettre(string ecran, int taille) { if (!(Lire(ecran) is var (possibles, _, conseillee)) || !possibles.Contains(taille) || !(Chemin(ecran) is var (c, d))) return false; var p = Paquet(-4, 24, c, d); BitConverter.GetBytes(Array.IndexOf(Pas, taille) - Array.IndexOf(Pas, conseillee)).CopyTo(p, 20); return DisplayConfigSetDeviceInfo(p) == 0; }
  }

  /// <summary>Les pages qui remplacent celles de Windows.</summary>
  partial class Parametres {
    void Grossir(StackPanel s) { var l = Ecrans.Lister(); G(s, l.Select(e => Echelle.Lire(e.ecran) is var (possibles, ici, conseillee) ? C(l.Count > 1 ? "Taille de l'affichage, " + e.nom : "Taille de l'affichage", "Textes, boutons et fenêtres", ici + " %", () => possibles.Select(x => (x + " %" + (x == conseillee ? " (conseillé)" : ""), x == ici, (Action)(() => { if (!Echelle.Mettre(e.ecran, x)) Message.Show(this, "Windows a refusé cette taille.", "Paramètres"); Refaire("Écran et son"); })))) : null).ToArray()); }

    // ---- Imprimantes ----
    async void Imprimantes(StackPanel s) {
      int ce = tour; var l = new StackPanel(); s.Children.Add(l); l.Children.Add(UI.Texte("Lecture des imprimantes…", 13, "Gris"));
      var v = await Task.Run(() => { var r = new List<(string nom, bool choisie, bool loin, int attente)>(); try { using (var q = new ManagementObjectSearcher("SELECT Name, Default, WorkOffline FROM Win32_Printer")) foreach (ManagementObject o in q.Get()) { var n = (string)o["Name"]; int a = 0; try { using (var j = new ManagementObjectSearcher("SELECT Name FROM Win32_PrintJob")) a = j.Get().Cast<ManagementObject>().Count(x => ((string)x["Name"] ?? "").StartsWith(n + ",")); } catch { } r.Add((n, o["Default"] as bool? == true, o["WorkOffline"] as bool? == true, a)); } } catch (Exception e) { Journal.Note("imprimantes", e); } return r; }); if (ce != tour) return; l.Children.Clear();
      if (v.Count == 0) l.Children.Add(UI.Carte(UI.Texte("Aucune imprimante. Branche la tienne ou allume-la sur ton Wi-Fi, puis reviens ici.", 13.5, "Gris")));
      else G(l, v.OrderByDescending(x => x.choisie).Select(x => { Button k = null; k = UI.Bouton(UI.Icone("points", 18, "Herite"), () => { var m = new ContextMenu(); void A(string t, string methode, bool ok = true) => m.Items.Add(UI.Entree(t, () => Imprimante(x.nom, methode), null, ok)); A("Utiliser celle-ci", "SetDefaultPrinter", !x.choisie); A("Imprimer une page d'essai", "PrintTestPage"); A("Vider la file d'attente", "CancelAllJobs"); A("Retirer…", "Delete"); m.PlacementTarget = k; m.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom; m.IsOpen = true; }, "Second"); k.Width = 40; k.Padding = new Thickness(0); System.Windows.Automation.AutomationProperties.SetName(k, "Options de " + x.nom); return (UIElement)UI.Ligne(Im("imprimante"), x.nom, string.Join(" · ", new[] { x.choisie ? "Utilisée d'habitude" : "", x.loin ? "Éteinte ou débranchée" : "", x.attente > 0 ? x.attente + " en attente" : "" }.Where(y => y != "")), k); }).ToArray());
      var b = UI.Bouton("Ajouter une imprimante…", () => Annuaire.Ouvrir(Annuaire.Tout.First(p => p.Nom == "Imprimantes et scanners"), true), "Second"); b.HorizontalAlignment = HorizontalAlignment.Left; b.Margin = new Thickness(0, 14, 0, 0); b.ToolTip = "Seul Windows sait installer une imprimante : sa page s'ouvre."; l.Children.Add(b);
    }
    async void Imprimante(string nom, string methode) {
      if (methode == "Delete" && Message.Show(this, "Retirer « " + nom + " » de ce PC ?", "Imprimantes", MessageBoxButton.OKCancel, MessageBoxImage.Question, MessageBoxResult.Cancel) != MessageBoxResult.OK) return;
      bool ok = await Task.Run(() => { try { using (var q = new ManagementObjectSearcher("SELECT * FROM Win32_Printer")) foreach (ManagementObject o in q.Get()) if ((string)o["Name"] == nom) { if (methode == "Delete") { o.Delete(); return true; } return Convert.ToUInt32(o.InvokeMethod(methode, new object[0]) ?? 1u) == 0; } } catch (Exception e) { Journal.Note("imprimante", e); } return false; });
      if (!ok) Message.Show(this, "Windows a refusé.\nL'imprimante est peut-être éteinte, ou réservée à l'administrateur.", "Imprimantes"); Refaire("Imprimantes");
    }

    // ---- Date et heure ----
    const string INTL = @"Control Panel\International"; static string Ancien(string n) { using (var k = Registry.CurrentUser.OpenSubKey(INTL)) return k?.GetValue(n) as string ?? ""; } static void Neuf(params (string n, string v)[] l) { using (var k = Registry.CurrentUser.CreateSubKey(INTL)) foreach (var x in l) k.SetValue(x.n, x.v); Natif.Diffuser("intl"); }
    void DateHeure(StackPanel s) {
      var h = UI.Texte(DateTime.Now.ToString("H:mm"), 46, "Texte", true); h.FontFamily = UI.Titres; var d = UI.Texte(DateTime.Now.ToString("dddd d MMMM yyyy", new System.Globalization.CultureInfo("fr-FR")), 14, "Gris"); var p = new StackPanel(); p.Children.Add(h); p.Children.Add(d); s.Children.Add(UI.Carte(p, 18)); R(s, "Réglages");
      TimeZoneInfo.ClearCachedData(); var ici = TimeZoneInfo.Local; G(s, C("Fuseau horaire", null, ici.DisplayName, () => TimeZoneInfo.GetSystemTimeZones().Select(z => (z.DisplayName, z.Id == ici.Id, (Action)(() => Fuseau(z.Id))))),
        I("Heure sur 24 heures", "18:30 plutôt que 6:30 PM.", Ancien("sShortTime").Contains("H"), v => Neuf(("sShortTime", v ? "HH:mm" : "h:mm tt"), ("sTimeFormat", v ? "HH:mm:ss" : "h:mm:ss tt"), ("iTime", v ? "1" : "0"))), I("La semaine commence le lundi", null, Ancien("iFirstDayOfWeek") == "0", v => Neuf(("iFirstDayOfWeek", v ? "0" : "6"))));
    }
    async void Fuseau(string id) { bool ok = await Task.Run(() => { try { using (var p = Process.Start(new ProcessStartInfo("tzutil.exe", "/s \"" + id + "\"") { UseShellExecute = false, CreateNoWindow = true })) { p.WaitForExit(10000); return p.HasExited && p.ExitCode == 0; } } catch (Exception e) { Journal.Note("fuseau", e); return false; } }); if (!ok) Message.Show(this, "Windows a refusé ce fuseau horaire.", "Paramètres"); Refaire("Date et heure"); }

    // ---- Accessibilité ----
    void Accessibilite(StackPanel s) {
      R(s, "Voir"); G(s, Q("Taille du curseur", "La flèche de la souris", 1, 9, (Gestuelle.Pointeur - 32) / 16.0 + 1, v => { int n = 32 + 16 * ((int)Math.Round(v) - 1); if (n != Gestuelle.Pointeur) Gestuelle.Pointeur = n; }), Q("Trait dans les textes", "Là où tu écris", 1, 10, Gestuelle.Trait, v => Gestuelle.Trait = (int)Math.Round(v)), I("Animations", "Coupées, elles le sont aussi dans Limpide.", Gestuelle.Animations, v => Gestuelle.Animations = v), B("Textes et fenêtres plus grands", null, "Régler", () => Aller("Écran et son")));
      R(s, "Taper"); G(s, I("Cinq appuis sur Maj ouvrent les touches rémanentes", "À couper si ça te gêne en jeu.", Gestuelle.Remanentes, v => Gestuelle.Remanentes = v), I("Appui long pour les accents", "Garde la lettre enfoncée, puis choisis.", Config.I.Accents, v => { Config.I.Accents = v; Config.I.Ecrire(); Gestes.Regler(); }));
    }
  }
}
