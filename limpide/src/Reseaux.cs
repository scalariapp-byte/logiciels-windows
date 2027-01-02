using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Limpide {
  /// <summary>Par où passe Internet. Windows prévient quand ça change : on ne le lui redemande pas à chaque clic.</summary>
  static class Liaison {
    static string type; public static event Action Change;
    static Liaison() { NetworkChange.NetworkAddressChanged += (s, e) => Relire(); NetworkChange.NetworkAvailabilityChanged += (s, e) => Relire(); }
    public static string Type => type ?? (type = Lire());
    public static void Relire() => Task.Run(() => { var n = Lire(); if (n == type) return; type = n; Change?.Invoke(); });
    static string Lire() {
      try {
        var l = NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback && n.GetIPProperties().GatewayAddresses.Count > 0).ToList();
        return l.Any(n => n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211) ? "wifi" : l.Count > 0 ? "cable" : "coupe";
      } catch { return "coupe"; }
    }
  }

  class ReseauWifi { public string Nom = "", Profil = ""; public byte[] Ssid = new byte[0]; public int Force, Auth, Chiffre; public bool Protege, Relie; public bool Connu => Profil != ""; }

  /// <summary>Le Wi-Fi, demandé au service de Windows qui s'en occupe. Les mots de passe ne passent que par lui : Limpide n'en garde aucun.</summary>
  static class Wifi {
    [DllImport("wlanapi.dll")] static extern int WlanOpenHandle(uint v, IntPtr r, out uint n, out IntPtr h);
    [DllImport("wlanapi.dll")] static extern int WlanCloseHandle(IntPtr h, IntPtr r);
    [DllImport("wlanapi.dll")] static extern void WlanFreeMemory(IntPtr p);
    [DllImport("wlanapi.dll")] static extern int WlanEnumInterfaces(IntPtr h, IntPtr r, out IntPtr l);
    [DllImport("wlanapi.dll")] static extern int WlanGetAvailableNetworkList(IntPtr h, ref Guid g, uint f, IntPtr r, out IntPtr l);
    [DllImport("wlanapi.dll")] static extern int WlanScan(IntPtr h, ref Guid g, IntPtr s, IntPtr i, IntPtr r);
    [DllImport("wlanapi.dll", CharSet = CharSet.Unicode)] static extern int WlanSetProfile(IntPtr h, ref Guid g, uint f, string xml, string secu, bool ecraser, IntPtr r, out uint raison);
    [DllImport("wlanapi.dll", CharSet = CharSet.Unicode)] static extern int WlanDeleteProfile(IntPtr h, ref Guid g, string nom, IntPtr r);
    [DllImport("wlanapi.dll")] static extern int WlanDisconnect(IntPtr h, ref Guid g, IntPtr r);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct DEMANDE { public int Mode; [MarshalAs(UnmanagedType.LPWStr)] public string Profil; public IntPtr Ssid, Bssid; public int Genre; public uint Drapeaux; }
    [DllImport("wlanapi.dll")] static extern int WlanConnect(IntPtr h, ref Guid g, ref DEMANDE d, IntPtr r);

    /// <summary>« » : tout va bien ; « absent » : pas de carte ; « position » : Windows cache les réseaux sans l'accès à la position ; « coupe » : Wi-Fi éteint.</summary>
    public static string Etat = ""; public static List<ReseauWifi> Liste = new List<ReseauWifi>(); static int dernier;

    static int Avec(Func<IntPtr, Guid, int, int> f) {
      int e = WlanOpenHandle(2, IntPtr.Zero, out _, out var h); if (e != 0) return e; try {
        e = WlanEnumInterfaces(h, IntPtr.Zero, out var l); if (e != 0) return e; Guid g; int etat; try { if (Marshal.ReadInt32(l) == 0) return 1168; var b = new byte[16]; Marshal.Copy(l + 8, b, 0, 16); g = new Guid(b); etat = Marshal.ReadInt32(l + 8 + 528); } finally { WlanFreeMemory(l); } return f(h, g, etat);
      } finally { WlanCloseHandle(h, IntPtr.Zero); }
    }
    /// <summary>Les réseaux que la carte connaît déjà : immédiat. « chercher » lui demande en plus d'écouter de nouveau, ce qui prend quelques secondes.</summary>
    public static void Lire(bool chercher) {
      if (Faux != null) { Liste = Faux.OrderByDescending(r => r.Relie).ToList(); Etat = ""; return; } List<ReseauWifi> n = null; int e;
      try { e = Avec((h, g, etat) => { dernier = etat; if (etat == 0) return 21; if (chercher) WlanScan(h, ref g, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero); int x = WlanGetAvailableNetworkList(h, ref g, 0, IntPtr.Zero, out var l); if (x != 0) return x; try { int c = Marshal.ReadInt32(l); var o = new byte[c * TAILLE]; Marshal.Copy(l + 8, o, 0, o.Length); n = Lire(o); } finally { WlanFreeMemory(l); } return 0; }); }
      catch (DllNotFoundException) { e = 1168; } catch (Exception x) { Journal.Note("wifi", x); e = 1168; }
      Etat = e == 0 ? "" : e == 5 ? "position" : e == 21 ? "coupe" : "absent"; Liste = n ?? new List<ReseauWifi>();
    }
    public const int TAILLE = 628;
    /// <summary>Le tableau de Windows, réseau par réseau. Une box à plusieurs bornes, ou déjà connue, y est plusieurs fois : on n'en garde qu'une ligne.</summary>
    public static List<ReseauWifi> Lire(byte[] o) {
      var l = new List<ReseauWifi>(); int I(int i) => BitConverter.ToInt32(o, i);
      for (int i = 0; i + TAILLE <= o.Length; i += TAILLE) {
        int c = Math.Max(0, Math.Min(32, I(i + 512))); var id = new byte[c]; Array.Copy(o, i + 516, id, 0, c); if (c == 0 || id.All(b => b == 0)) continue;       // réseau caché
        var p = Encoding.Unicode.GetString(o, i, 512); int z = p.IndexOf('\0'); if (z >= 0) p = p.Substring(0, z);
        var r = new ReseauWifi { Nom = Encoding.UTF8.GetString(id), Ssid = id, Profil = p, Force = I(i + 604), Protege = I(i + 608) != 0, Auth = I(i + 612), Chiffre = I(i + 616), Relie = (I(i + 620) & 1) != 0 };
        var d = l.FirstOrDefault(x => x.Ssid.SequenceEqual(id)); if (d == null) { l.Add(r); continue; } d.Force = Math.Max(d.Force, r.Force); d.Relie |= r.Relie; if (d.Profil == "") d.Profil = r.Profil;
      }
      return l.OrderByDescending(r => r.Relie).ThenByDescending(r => r.Connu).ThenByDescending(r => r.Force).ThenBy(r => r.Nom).ToList();
    }

    /// <summary>Ce que Limpide sait relier lui-même : réseaux ouverts, et mot de passe partagé. Les réseaux d'entreprise et le vieux WEP restent à Windows.</summary>
    public static bool Simple(ReseauWifi r) => r.Connu || Genre(r) != null;
    static string Genre(ReseauWifi r) => !r.Protege || r.Auth == 1 && r.Chiffre == 0 ? "open" : r.Auth == 7 ? "WPA2PSK" : r.Auth == 9 ? "WPA3SAE" : r.Auth == 4 ? "WPAPSK" : r.Auth == 10 ? "OWE" : null;
    public static bool SansCle(ReseauWifi r) { var g = Genre(r); return g == "open" || g == "OWE"; }
    public static string Fiche(ReseauWifi r, string cle) {
      var g = Genre(r); bool sans = SansCle(r); string X(string t) => SecurityElement.Escape(t); bool brute = cle != null && cle.Length == 64 && cle.All(Uri.IsHexDigit);
      return "<?xml version=\"1.0\"?><WLANProfile xmlns=\"http://www.microsoft.com/networking/WLAN/profile/v1\"><name>" + X(r.Nom) + "</name><SSIDConfig><SSID><hex>" + string.Concat(r.Ssid.Select(b => b.ToString("X2"))) + "</hex><name>" + X(r.Nom) + "</name></SSID></SSIDConfig><connectionType>ESS</connectionType><connectionMode>" + (sans ? "manual" : "auto") + "</connectionMode><MSM><security><authEncryption><authentication>" + g + "</authentication><encryption>" + (g == "open" ? "none" : g == "WPAPSK" && r.Chiffre == 2 ? "TKIP" : "AES") + "</encryption><useOneX>false</useOneX></authEncryption>"
        + (sans ? "" : "<sharedKey><keyType>" + (brute ? "networkKey" : "passPhrase") + "</keyType><protected>false</protected><keyMaterial>" + X(cle) + "</keyMaterial></sharedKey>") + "</security></MSM></WLANProfile>";
    }
    /// <summary>Rend null si c'est relié, sinon ce qui n'a pas marché.</summary>
    public static async Task<string> Relier(ReseauWifi r, string cle) {
      if (Faux != null) { await Task.Delay(600); if (!SansCle(r) && !r.Connu && cle != "bonmotdepasse") return REFUS; foreach (var x in Faux) x.Relie = x == r; r.Profil = r.Nom; return null; }
      bool neuf = !r.Connu; string nom = neuf ? r.Nom : r.Profil;
      int e = await Task.Run(() => Avec((h, g, _) => { if (neuf) { int x = WlanSetProfile(h, ref g, 0, Fiche(r, cle), null, true, IntPtr.Zero, out uint raison); if (x != 0) return x; } var d = new DEMANDE { Profil = nom, Genre = 1 }; return WlanConnect(h, ref g, ref d, IntPtr.Zero); }));
      bool essaye = false; int refus = 0;
      if (e == 0) for (int i = 0; i < 40; i++) {
        await Task.Delay(400); await Task.Run(() => Lire(false)); if (Liste.Any(x => x.Relie && x.Ssid.SequenceEqual(r.Ssid))) { Liaison.Relire(); return null; }
        if (dernier == 5 || dernier == 7) { essaye = true; refus = 0; } else if (essaye && dernier != 3 && ++refus >= 3) break;
      }
      if (neuf) await Task.Run(() => Oublier(nom)); return e != 0 && e != 1206 ? "Windows a refusé (" + e + ")." : neuf && !SansCle(r) ? REFUS : "Pas de réponse. La box est peut-être trop loin.";
    }
    const string REFUS = "Mot de passe refusé, ou box trop loin.";
    public static int Oublier(string profil) { if (Faux != null) { foreach (var x in Faux.Where(x => x.Profil == profil)) { x.Profil = ""; x.Relie = false; } return 0; } return Avec((h, g, _) => WlanDeleteProfile(h, ref g, profil, IntPtr.Zero)); }
    public static int Quitter() { if (Faux != null) { foreach (var x in Faux) x.Relie = false; return 0; } return Avec((h, g, _) => WlanDisconnect(h, ref g, IntPtr.Zero)); }

    /// <summary>Les machines d'essai n'ont pas de Wi-Fi : on leur en invente un.</summary>
    static readonly List<ReseauWifi> Faux = Environment.GetEnvironmentVariable("LIMPIDE_ESSAI") == null || Environment.GetEnvironmentVariable("LIMPIDE_WIFI") == null ? null : new[] { ("Maison", 92, 7, true), ("Box du voisin", 55, 7, false), ("Café de la place", 38, 1, false), ("Bureau", 20, 6, false) }.Select(x => new ReseauWifi { Nom = x.Item1, Ssid = Encoding.UTF8.GetBytes(x.Item1), Force = x.Item2, Auth = x.Item3, Protege = x.Item3 != 1, Chiffre = x.Item3 == 1 ? 0 : 4, Relie = x.Item4, Profil = x.Item4 ? x.Item1 : "" }).ToList();
  }

  /// <summary>Le panneau du bouton Réseau : Wi-Fi et Bluetooth, sans passer par les Paramètres de Windows.</summary>
  class PanneauReseau {
    const double LARGE = 348; readonly Window F = UI.Calque(false); DateTime ferme; readonly DispatcherTimer t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
    StackPanel wifi, bleu; Border fond; Moniteur ou; double gauche; string choisi, dit, avant; bool saisie, occupe; int tour;
    static bool? wifiOui; internal static bool? bleuOui; static List<(string nom, bool relie)> appareils;
    public PanneauReseau() { F.Title = "Panneau réseau"; UI.Ailleurs(F, Cacher); F.KeyDown += (s, e) => { if (e.Key == Key.Escape) Cacher(); }; t.Tick += async (s, e) => { await Task.Run(() => Wifi.Lire(false)); if (!saisie && !occupe) Reseaux(); }; }
    void Cacher() { if (!F.IsVisible) return; tour++; t.Stop(); Liaison.Change -= Bouge; ferme = DateTime.Now; F.Hide(); F.Content = null; choisi = dit = avant = null; saisie = false; Memoire.Alleger(); }
    public void Fermer() { Cacher(); F.Close(); }
    void Bouge() => F.Dispatcher.BeginInvoke(new Action(() => { if (F.IsVisible && !saisie) { avant = null; Reseaux(); } }));

    public async void Basculer(FrameworkElement sous) {
      if (F.IsVisible) { Cacher(); return; } if ((DateTime.Now - ferme).TotalMilliseconds < 250) return; var q = System.Diagnostics.Stopwatch.StartNew(); int ce = ++tour;
      var w = sous == null ? null : Window.GetWindow(sous); ou = w == null ? Moniteurs.Ici() : Moniteurs.De(UI.Poignee(w)); gauche = w == null ? ou.Taille.Width - LARGE - 4 : Math.Max(4, Math.Min(ou.Taille.Width - LARGE - 4, sous.TranslatePoint(new Point(sous.ActualWidth / 2, 0), w).X - LARGE / 2));
      wifi = new StackPanel(); bleu = new StackPanel { Margin = new Thickness(0, 10, 0, 0) }; var s = new StackPanel(); s.Children.Add(wifi); s.Children.Add(bleu);
      var plus = UI.Bouton("Tous les réglages réseau…", () => { Cacher(); Programme.OuvrirParametres("Réseau et Bluetooth"); }, "Nav"); plus.Height = 32; plus.HorizontalContentAlignment = HorizontalAlignment.Left; plus.Padding = new Thickness(10, 0, 8, 0); plus.Margin = new Thickness(0, 8, 0, 0); s.Children.Add(plus);
      fond = Volet.Fond(s); F.Content = fond; Reseaux(); Appareils(); F.Show(); Taille(); F.Activate(); Liaison.Change += Bouge; Aspiration.Noter("réseau : ouvert en " + q.ElapsedMilliseconds + " ms");
      await Task.Run(() => Wifi.Lire(true)); if (ce != tour) return; if (!saisie) Reseaux(); Aspiration.Noter("réseau : " + Wifi.Liste.Count + " Wi-Fi en " + q.ElapsedMilliseconds + " ms"); t.Start();
      try { var o = await Ondes.Lister(); wifiOui = o.Any(x => x.genre == "Wi-Fi") ? o.First(x => x.genre == "Wi-Fi").oui : (bool?)null; bleuOui = o.Any(x => x.genre == "Bluetooth") ? o.First(x => x.genre == "Bluetooth").oui : (bool?)null; if (ce != tour) return; avant = null; if (!saisie) Reseaux(); Appareils(); if (bleuOui == true) { var a = await Bleu.Lister(); appareils = a; if (ce == tour) Appareils(); } } catch (Exception e) { Journal.Note("panneau réseau", e); }
    }
    void Taille() { Mesurer(); F.Dispatcher.BeginInvoke(new Action(Mesurer), DispatcherPriority.Loaded); }       // une seconde fois quand les nouveaux champs ont pris leur vraie taille
    void Mesurer() { if (fond == null || F.Content == null) return; fond.Measure(new Size(LARGE, double.PositiveInfinity)); UI.Placer(F, ou, gauche, Barre.Hauteur + 2, LARGE, Math.Min(ou.Taille.Height - Barre.Hauteur - 8, fond.DesiredSize.Height + 6)); }

    // ---- Wi-Fi ----
    FrameworkElement Tete(string ic, string nom, string detail, bool? oui) {
      CheckBox c = null; if (oui != null) c = UI.Inter(oui.Value, async v => { c.IsEnabled = false; bool ok = false; try { ok = await Ondes.Mettre(nom, v); } catch (Exception e) { Journal.Note("ondes", e); } if (!ok) UI.Fixer(c, !v); else { if (nom == "Wi-Fi") wifiOui = v; else bleuOui = v; } c.IsEnabled = true; if (!ok || F.Content == null) return; await Task.Delay(700); await Task.Run(() => Wifi.Lire(v)); if (F.Content == null) return; avant = null; choisi = null; saisie = false; Reseaux(); Appareils(); }, nom);
      var l = UI.Ligne(UI.Icone(ic, 20), nom, detail, c); l.Margin = new Thickness(10, 0, 8, 0); return l;
    }
    static FrameworkElement Barres(int force) { var s = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Width = 24 }; for (int i = 0; i < 4; i++) { var r = new Rectangle { Width = 3, Height = 4 + i * 3, RadiusX = 1, RadiusY = 1, Margin = new Thickness(0, 0, 2, 0), VerticalAlignment = VerticalAlignment.Bottom, Opacity = force > i * 25 ? 1 : .28 }; r.SetResourceReference(Shape.FillProperty, "Texte"); s.Children.Add(r); } return s; }
    static TextBlock Mot(string t) { var x = UI.Texte(t, 12.5, "Gris"); x.Margin = new Thickness(10, 4, 10, 6); return x; }
    static Button Petit(string t, Action a, string style = "Second") { var b = UI.Bouton(t, a, style); b.Height = 32; b.Padding = new Thickness(12, 0, 12, 0); b.Margin = new Thickness(0, 0, 6, 0); return b; }
    void Windows_() { Cacher(); Applis.Lancer(Reglage.Windows11 ? "ms-availablenetworks:" : "ms-settings:network-wifi"); }

    void Reseaux() {
      if (F.Content == null) return; var l = Wifi.Liste; var ici = string.Join("|", l.Select(r => r.Nom + r.Force / 25 + r.Relie + r.Connu)) + Wifi.Etat + choisi + dit + occupe + wifiOui + Liaison.Type; if (ici == avant) return; avant = ici;
      wifi.Children.Clear(); var la = l.FirstOrDefault(r => r.Relie); var etat = la != null ? "Relié à " + la.Nom : Liaison.Type == "cable" ? "Internet par le câble" : Liaison.Type == "wifi" ? "Relié" : "Pas relié";
      if (Wifi.Etat == "absent") { wifi.Children.Add(Tete(Liaison.Type == "coupe" ? "coupe" : "cable", "Réseau", Liaison.Type == "coupe" ? "Pas d'internet" : "Internet par le câble", null)); wifi.Children.Add(Mot("Ce PC n'a pas de carte Wi-Fi, ou elle est désactivée.")); Taille(); return; }
      wifi.Children.Add(Tete("wifi", "Wi-Fi", Wifi.Etat == "coupe" ? "Éteint" : etat, wifiOui ?? (Wifi.Etat == "coupe" ? false : (bool?)null)));
      if (Wifi.Etat == "position") {
        wifi.Children.Add(Mot("Windows ne montre les Wi-Fi qu'aux programmes qui ont accès à la position. Autorise-la, ou passe par la liste de Windows. Limpide ne lit pas ta position.")); var p = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10, 0, 0, 4) }; p.Children.Add(Petit("Autoriser", () => { Cacher(); Applis.Lancer("ms-settings:privacy-location"); }, "Principal")); p.Children.Add(Petit("Liste de Windows", Windows_)); wifi.Children.Add(p); Taille(); return;
      }
      if (Wifi.Etat == "coupe") { Taille(); return; } if (l.Count == 0) { wifi.Children.Add(Mot("Recherche des réseaux…")); Taille(); return; }
      var s = new StackPanel(); foreach (var r in l) s.Children.Add(Rang(r));
      wifi.Children.Add(new ScrollViewer { Content = s, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = Math.Max(160, Math.Min(372, ou.Taille.Height - 420)), Focusable = false }); Taille();
    }
    FrameworkElement Rang(ReseauWifi r) {
      var d = new DockPanel(); var x = Barres(r.Force); DockPanel.SetDock(x, Dock.Left); d.Children.Add(x); var fin = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center }; DockPanel.SetDock(fin, Dock.Right); d.Children.Add(fin);
      if (r.Relie || r.Connu) fin.Children.Add(UI.Texte(r.Relie ? "Relié" : "Connu", 12, r.Relie ? "Texte" : "Gris", r.Relie)); if (r.Protege) { var k = UI.Icone("cle", 13, "Gris"); k.Margin = new Thickness(8, 0, 0, 0); fin.Children.Add(k); }
      var n = UI.Texte(r.Nom, 13.5, "Texte", r.Relie); n.TextWrapping = TextWrapping.NoWrap; n.TextTrimming = TextTrimming.CharacterEllipsis; n.Margin = new Thickness(8, 0, 8, 0); d.Children.Add(n);
      var b = UI.Bouton(d, () => { if (occupe) return; dit = null; if (choisi == r.Nom) { choisi = null; saisie = false; } else { choisi = r.Nom; saisie = false; if (r.Connu && !r.Relie) { Essayer(r, null); return; } } avant = null; Reseaux(); }, "Nav"); b.Height = 38; b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.Padding = new Thickness(10, 0, 8, 0); b.ToolTip = null;
      System.Windows.Automation.AutomationProperties.SetName(b, r.Nom + (r.Relie ? ", relié" : "")); if (choisi != r.Nom) return b;
      var tout = new StackPanel(); tout.Children.Add(b); var sous = new StackPanel { Margin = new Thickness(10, 2, 8, 8) }; tout.Children.Add(sous); if (dit != null) { var q = Mot(dit); q.Margin = new Thickness(0, 2, 0, 6); sous.Children.Add(q); } if (occupe) return tout;
      var bas = new StackPanel { Orientation = Orientation.Horizontal };
      if (r.Connu) { if (r.Relie) bas.Children.Add(Petit("Se déconnecter", async () => await Faire(Wifi.Quitter))); else bas.Children.Add(Petit("Réessayer", () => Essayer(r, null), "Principal")); bas.Children.Add(Petit("Oublier ce réseau", async () => await Faire(() => Wifi.Oublier(r.Profil)))); }
      else if (!Wifi.Simple(r)) { sous.Children.Add(Mot("Réseau d'entreprise, ou trop ancien : Windows s'en occupe.")); bas.Children.Add(Petit("Continuer avec Windows", Windows_)); }
      else if (Wifi.SansCle(r)) { if (dit == null) { var q = Mot("Réseau sans mot de passe : évite d'y taper des choses privées."); q.Margin = new Thickness(0, 2, 0, 6); sous.Children.Add(q); } bas.Children.Add(Petit("Se connecter", () => Essayer(r, null), "Principal")); }
      else {
        saisie = true; var m = new PasswordBox { BorderThickness = new Thickness(0), Background = Brushes.Transparent, FontSize = 13.5, VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(8, 0, 8, 0), MaxLength = 64 }; m.SetResourceReference(Control.ForegroundProperty, "Texte"); m.SetResourceReference(PasswordBox.CaretBrushProperty, "Accent"); System.Windows.Automation.AutomationProperties.SetName(m, "Mot de passe du Wi-Fi");
        var clair = Atelier.Champ("Mot de passe", out var cadre); cadre.Visibility = Visibility.Collapsed; var indice = UI.Texte("Mot de passe", 13.5, "Gris"); indice.IsHitTestVisible = false; indice.Margin = new Thickness(11, 0, 8, 0); m.PasswordChanged += (o, e) => indice.Visibility = m.Password == "" ? Visibility.Visible : Visibility.Hidden;
        var ra = new Rainure { Height = 34, Child = new Grid { Children = { indice, m } } }.Arrondir(7); ra.SetResourceReference(Border.BackgroundProperty, "Champ"); bool vu = false; string Cle() => vu ? clair.Text : m.Password;
        void Aller() { var c = Cle(); if (c.Length < 8 || c.Length > 64) { alerte.Text = "Il faut au moins 8 caractères."; alerte.Visibility = Visibility.Visible; Taille(); return; } Essayer(r, c); }
        m.KeyDown += (o, e) => { if (e.Key == Key.Enter) Aller(); }; clair.KeyDown += (o, e) => { if (e.Key == Key.Enter) Aller(); };
        var z = new Grid { Margin = new Thickness(0, 0, 0, 8) }; z.Children.Add(ra); z.Children.Add(cadre); sous.Children.Add(z); alerte = UI.Texte("", 12.5, "Gris"); alerte.Margin = new Thickness(0, 0, 0, 6); alerte.Visibility = Visibility.Collapsed; sous.Children.Add(alerte);
        bas.Children.Add(Petit("Se connecter", Aller, "Principal")); Button voir = null; voir = Petit("Voir", () => { if (vu) m.Password = clair.Text; else clair.Text = m.Password; vu = !vu; cadre.Visibility = vu ? Visibility.Visible : Visibility.Collapsed; ra.Visibility = vu ? Visibility.Collapsed : Visibility.Visible; voir.Content = vu ? "Cacher" : "Voir"; }); bas.Children.Add(voir);
        m.Loaded += (o, e) => m.Focus();
      }
      sous.Children.Add(bas); return tout;
    }
    TextBlock alerte;
    async Task Faire(Func<int> f) { occupe = true; try { await Task.Run(f); await Task.Delay(300); await Task.Run(() => Wifi.Lire(false)); Liaison.Relire(); } catch (Exception e) { Journal.Note("wifi", e); } occupe = saisie = false; choisi = dit = avant = null; Reseaux(); }
    async void Essayer(ReseauWifi r, string cle) {
      occupe = true; saisie = false; choisi = r.Nom; dit = "Connexion…"; avant = null; Reseaux(); string e; try { e = await Wifi.Relier(r, cle); } catch (Exception x) { Journal.Note("wifi", x); e = "Ça n'a pas marché."; }
      occupe = false; await Task.Run(() => Wifi.Lire(false)); dit = e; if (e == null) choisi = null; avant = null; Reseaux();
    }

    // ---- Bluetooth ----
    void Appareils() {
      if (F.Content == null) return; bleu.Children.Clear(); if (bleuOui == null) { Taille(); return; }
      int n = appareils?.Count(a => a.relie) ?? 0; bleu.Children.Add(Tete("bluetooth", "Bluetooth", bleuOui == false ? "Éteint" : n == 0 ? "Aucun appareil relié" : n == 1 ? "1 appareil relié" : n + " appareils reliés", bleuOui)); if (bleuOui == false) { Taille(); return; }
      var s = new StackPanel(); foreach (var a in appareils ?? new List<(string nom, bool relie)>()) { var d = new DockPanel { Height = 30, Margin = new Thickness(42, 0, 16, 0) }; var e = UI.Texte(a.relie ? "Relié" : "Éteint ou loin", 12, a.relie ? "Texte" : "Gris", a.relie); DockPanel.SetDock(e, Dock.Right); d.Children.Add(e); var x = UI.Texte(a.nom, 13, a.relie ? "Texte" : "Gris"); x.TextWrapping = TextWrapping.NoWrap; x.TextTrimming = TextTrimming.CharacterEllipsis; d.Children.Add(x); s.Children.Add(d); }
      if (s.Children.Count > 0) bleu.Children.Add(new ScrollViewer { Content = s, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = 156, Focusable = false });
      var b = UI.Bouton("Ajouter un appareil…", () => { Cacher(); Applis.Lancer("ms-settings:bluetooth"); }, "Nav"); b.Height = 32; b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Padding = new Thickness(42, 0, 8, 0); bleu.Children.Add(b); Taille();
    }
  }
}
