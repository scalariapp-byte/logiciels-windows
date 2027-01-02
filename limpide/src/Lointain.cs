using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;

namespace Limpide {
  /// <summary>Les disques qui sont sur un autre appareil : un Raspberry Pi, une box, un autre PC. Tout ce qui leur parle peut prendre de longues secondes : rien ici ne doit être appelé depuis l'interface, sauf ce qui est marqué « immédiat ».</summary>
  static class Lointain {
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct RESSOURCE { public int portee, type, affiche, usage; public string local, distant, commentaire, fournisseur; }
    [DllImport("mpr.dll", CharSet = CharSet.Unicode)] static extern int WNetAddConnection2W(ref RESSOURCE r, string mot, string nom, int f);
    [DllImport("mpr.dll", CharSet = CharSet.Unicode)] static extern int WNetCancelConnection2W(string nom, int f, bool force);
    [DllImport("mpr.dll", CharSet = CharSet.Unicode)] static extern int WNetGetConnectionW(string local, StringBuilder distant, ref int n);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct CLE { public int f, type; public string cible, commentaire; public long ecrit; public int taille; public IntPtr secret; public int garde, n; public IntPtr attributs; public string alias, nom; }
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool CredWriteW(ref CLE c, int f);

    /// <summary>Immédiat : Windows le sait sans contacter l'appareil.</summary>
    public static bool Est(string p) { if (string.IsNullOrEmpty(p)) return false; if (p.StartsWith(@"\\?\") || p.StartsWith(@"\\.\")) return false; if (p.StartsWith(@"\\")) return true; try { if (p.Length < 2 || p[1] != ':') return false; var t = new DriveInfo(p.Substring(0, 1)).DriveType; return t == DriveType.Network || t == DriveType.NoRootDirectory && Connus().Contains(char.ToUpperInvariant(p[0])); } catch { return false; } }
    /// <summary>Immédiat : les lettres gardées par Windows, même si l'appareil n'a pas encore répondu depuis le démarrage. Windows les oublie alors dans sa liste de disques.</summary>
    public static List<char> Connus() { var l = new List<char>(); try { using (var k = Registry.CurrentUser.OpenSubKey("Network")) if (k != null) foreach (var n in k.GetSubKeyNames()) if (n.Length == 1) l.Add(char.ToUpperInvariant(n[0])); } catch { } return l; }
    public static bool Racine(string p) { if (p.StartsWith(@"\\")) return p.TrimEnd('\\').Split('\\').Length <= 4; return p.Length <= 3; }
    /// <summary>« \\pi\disque\films » ou « Z:\films » : le partage, « \\pi\disque ».</summary>
    public static string Partage(string p) {
      if (p.StartsWith(@"\\")) { var m = p.Substring(2).Split(new[] { '\\' }, StringSplitOptions.RemoveEmptyEntries); return m.Length < 2 ? null : @"\\" + m[0] + @"\" + m[1]; } if (p.Length < 2 || p[1] != ':') return null; var l = p.Substring(0, 2);
      int n = 1024; var b = new StringBuilder(n); int r = WNetGetConnectionW(l, b, ref n); if ((r == 0 || r == 1201) && b.Length > 0) return b.ToString(); using (var k = Registry.CurrentUser.OpenSubKey(@"Network\" + l[0])) return k?.GetValue("RemotePath") as string;       // 1201 : connu, mais pas branché en ce moment
    }
    internal static string Serveur(string partage) => partage == null || !partage.StartsWith(@"\\") ? null : partage.Substring(2).Split('\\')[0].Split('@')[0];
    public static (string nom, string sous) Nom(string racine) { var l = racine.TrimEnd('\\'); var p = Partage(racine); return Nommer(l, p); }
    internal static (string nom, string sous) Nommer(string lettre, string partage) { if (partage == null) return (lettre, "Réseau"); var b = partage.TrimEnd('\\'); var n = b.Substring(b.LastIndexOf('\\') + 1); return (n == "" ? lettre : n + " (" + lettre + ")", Serveur(partage) is string s ? "Sur " + s : "Réseau"); }

    /// <summary>Lire le dossier ; si le disque était débranché, on le rebranche avec les identifiants que Windows connaît.</summary>
    public static List<Element> Lister(string p, bool caches) {
      try { return Disque.Lister(p, caches); } catch (Win32Exception e) when (Est(p) && e.NativeErrorCode != 5) {
        int r = Brancher(p, null, null); if (r != 0) throw new Win32Exception(Utile(r) ? r : e.NativeErrorCode); return Disque.Lister(p, caches);
      }
    }
    static bool Utile(int r) => r != 85 && r != 1202 && r != 1219;       // déjà branché : la vraie raison est l'autre
    public static int Brancher(string p, string nom, string mot) {
      var s = Partage(p); if (s == null) return 53; var r = new RESSOURCE { type = 1, distant = s, local = p.StartsWith(@"\\") ? null : p.Substring(0, 2) }; int c = WNetAddConnection2W(ref r, mot, nom, 0);
      if (c == 85 || c == 1202) { r.local = null; c = WNetAddConnection2W(ref r, mot, nom, 0); }       // la lettre est déjà prise par ce partage : il suffit d'ouvrir la session
      if (c == 1219 && nom != null) { WNetCancelConnection2W(s, 0, false); c = WNetAddConnection2W(ref r, mot, nom, 0); }       // une session sans compte traînait
      return c;
    }
    public static bool VeutUnCompte(int code) => code == 5 || code == 86 || code == 1219 || code == 1326 || code == 1327 || code == 1331 || code == 2202;
    /// <summary>Retenu par Windows, dans son coffre, pour cet appareil seulement.</summary>
    static void Retenir(string serveur, string nom, string mot) { var b = Encoding.Unicode.GetBytes(mot); var q = Marshal.AllocCoTaskMem(Math.Max(1, b.Length)); try { Marshal.Copy(b, 0, q, b.Length); var c = new CLE { type = 2, cible = serveur, taille = b.Length, secret = q, garde = 3, nom = nom }; if (!CredWriteW(ref c, 0)) Journal.Note("coffre de Windows", new Win32Exception(Marshal.GetLastWin32Error())); } finally { for (int i = 0; i < b.Length; i++) Marshal.WriteByte(q, i, 0); Marshal.FreeCoTaskMem(q); } }
    public static async Task<int> Entrer(string p, string nom, string mot, bool retenir) {
      var s = Serveur(Partage(p)); if (s == null) return 53; if (nom.IndexOf('\\') < 0 && nom.IndexOf('@') < 0) nom = s + "\\" + nom;       // un compte de l'appareil, pas de ce PC
      int r = await Task.Run(() => Brancher(p, nom, mot)); if (r == 0 && retenir) Retenir(s, nom, mot); return r;
    }

    public static string Dire(int code) {
      switch (code) {
        case 5: return "Cet appareil refuse l'accès à ce dossier."; case 86: case 1326: case 1327: case 1331: return "Le nom ou le mot de passe n'est pas bon."; case 2: case 3: return "Ce dossier n'existe plus sur l'appareil.";
        case 1272: return "Windows refuse les partages sans mot de passe. Mets un mot de passe au partage sur l'appareil, puis réessaie."; case 384: return "Cet appareil partage ses fichiers avec une méthode trop ancienne (SMB 1), que Windows refuse. Mets son logiciel de partage à jour.";
        case 67: return "Appareil ou partage introuvable. Vérifie que l'appareil est allumé, puis réessaie."; default: return "Cet appareil ne répond pas. Vérifie qu'il est allumé et sur le même réseau.";
      }
    }

    // ---- La place libre, sans attendre ----
    static readonly Dictionary<string, (string t, DateTime quand, bool court)> places = new Dictionary<string, (string, DateTime, bool)>(StringComparer.OrdinalIgnoreCase);
    /// <summary>Immédiat : ce qu'on savait, puis « neuf » est appelé si ça a changé.</summary>
    public static string Libre(string dossier, Action neuf) {
      string r; try { r = Path.GetPathRoot(dossier); } catch { return null; } if (string.IsNullOrEmpty(r)) return null; places.TryGetValue(r, out var x); if (x.court || (DateTime.UtcNow - x.quand).TotalSeconds < 5) return x.t; places[r] = (x.t, x.quand, true); var d = System.Windows.Threading.Dispatcher.CurrentDispatcher;
      Task.Run(() => { string t = null; try { if (GetDiskFreeSpaceEx(r.TrimEnd('\\') + "\\", out var l, out _, out _)) t = Nettoyage.Lisible((long)Math.Min(l, long.MaxValue)); } catch { } d.BeginInvoke(new Action(() => { places[r] = (t, DateTime.UtcNow, false); if (t != x.t) neuf(); })); }); return x.t;
    }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool GetDiskFreeSpaceEx(string p, out ulong libre, out ulong total, out ulong tout);
  }

  sealed partial class Fichiers {
    /// <summary>L'appareil veut un compte : notre petite fenêtre, pas celle de Windows. Vrai si c'est branché.</summary>
    bool Connecter(string p, int code) {
      var s = Lointain.Serveur(Lointain.Partage(p)); if (s == null) return false; var w = new Window { Title = "Se connecter", Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner, WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, SizeToContent = SizeToContent.Height, Width = 400, ShowInTaskbar = false, FontFamily = UI.Police, UseLayoutRounding = true }; w.SetResourceReference(BackgroundProperty, "Fond"); w.SetResourceReference(ForegroundProperty, "Texte"); UI.Coins(w);
      var q = new StackPanel { Margin = new Thickness(22) }; var ic = new Pastille("disque", 46) { HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 12) }; q.Children.Add(ic); q.Children.Add(UI.Texte("Se connecter à " + s, 17, "Texte", true)); var aide = UI.Texte("Le nom et le mot de passe du compte sur cet appareil.", 12.5, "Gris"); aide.Margin = new Thickness(0, 5, 0, 0); q.Children.Add(aide);
      UIElement Boite(Control c, string n) { System.Windows.Automation.AutomationProperties.SetName(c, n); var t = UI.Texte(n, 12.5, "Gris"); t.Margin = new Thickness(0, 12, 0, 4); q.Children.Add(t); var b = new Rainure { Height = 36, Child = c }.Arrondir(8); b.SetResourceReference(Border.BackgroundProperty, "Champ"); q.Children.Add(b); return b; }
      var nom = Champ("Nom"); Boite(nom, "Nom"); var mot = new PasswordBox { BorderThickness = new Thickness(0), Background = System.Windows.Media.Brushes.Transparent, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center, FocusVisualStyle = null, Padding = new Thickness(6, 0, 6, 0) }; mot.SetResourceReference(ForegroundProperty, "Texte"); mot.SetResourceReference(PasswordBox.CaretBrushProperty, "Accent"); Boite(mot, "Mot de passe");
      bool retenir = true; var li = UI.Ligne(null, "Retenir sur ce PC", null, UI.Inter(true, v => retenir = v, "Retenir sur ce PC")); ((FrameworkElement)li).Margin = new Thickness(0, 10, 0, 0); q.Children.Add(li); var mal = UI.Texte("", 12.5, "Texte"); mal.Margin = new Thickness(0, 8, 0, 0); mal.TextWrapping = TextWrapping.Wrap; q.Children.Add(mal);
      Button oui = null; bool fini = false; w.Closed += (o, e) => fini = true; oui = UI.Bouton("Se connecter", async () => { if (nom.Text.Trim() == "") { nom.Focus(); return; } oui.IsEnabled = false; mal.Text = "Connexion…"; int r = await Lointain.Entrer(p, nom.Text.Trim(), mot.Password, retenir); if (fini) return; if (r == 0) { w.DialogResult = true; return; } mal.Text = Lointain.Dire(r == 5 ? 1326 : r); oui.IsEnabled = true; mot.Focus(); mot.SelectAll(); }, "Principal"); oui.IsDefault = true; oui.Margin = new Thickness(8, 0, 0, 0);
      var non = UI.Bouton("Annuler", () => w.DialogResult = false, "Second"); non.IsCancel = true; var bas = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) }; bas.Children.Add(non); bas.Children.Add(oui); q.Children.Add(bas);
      var bord = new Border { BorderThickness = new Thickness(1), Child = q }; bord.SetResourceReference(Border.BorderBrushProperty, "Bord"); w.Content = bord; w.MouseLeftButtonDown += (o, e) => { if (e.ButtonState == MouseButtonState.Pressed) w.DragMove(); }; w.Loaded += (o, e) => nom.Focus(); return w.ShowDialog() == true;
    }
  }
}
