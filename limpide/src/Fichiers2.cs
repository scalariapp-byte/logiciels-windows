using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Limpide {
  // ======== Étiquettes de couleur ========
  [DataContract] class LesEtiquettes { [DataMember] public Dictionary<string, int> Liste = new Dictionary<string, int>(); }
  static class Etiquettes {
    public static readonly (string nom, Brush b)[] Couleurs = new[] { ("Rouge", "#FF5A50"), ("Orange", "#FF9F2E"), ("Jaune", "#F5CC2A"), ("Vert", "#3DC763"), ("Bleu", "#3B93FF"), ("Violet", "#B46BEB"), ("Gris", "#9A9AA2") }.Select(c => { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(c.Item2)); b.Freeze(); return (c.Item1, (Brush)b); }).ToArray();
    static Dictionary<string, int> l; public static Dictionary<string, int> L => l ?? (l = new Dictionary<string, int>(Registre2.Lire<LesEtiquettes>("etiquettes").Liste ?? new Dictionary<string, int>(), StringComparer.OrdinalIgnoreCase));
    public static int De(string p) => L.Count > 0 && L.TryGetValue(p, out var n) && n >= 0 && n < Couleurs.Length ? n : -1;
    public static void Mettre(IEnumerable<string> p, int n) { foreach (var x in p) if (n < 0) L.Remove(x); else L[x] = n; Ecrire(); }
    public static void Ecrire() => Registre2.Ecrire("etiquettes", new LesEtiquettes { Liste = new Dictionary<string, int>(L) });
    /// <summary>Un fichier renommé ou déplacé garde sa couleur, et un dossier l'emporte pour tout ce qu'il contient.</summary>
    public static void Suivre(string avant, string apres) { if (L.Count == 0) return; var t = L.Where(x => x.Key.Equals(avant, StringComparison.OrdinalIgnoreCase) || x.Key.StartsWith(avant + "\\", StringComparison.OrdinalIgnoreCase)).ToList(); if (t.Count == 0) return; foreach (var x in t) { L.Remove(x.Key); L[apres + x.Key.Substring(avant.Length)] = x.Value; } Ecrire(); }
  }

  // ======== Renommer plusieurs fichiers ========
  static class Lot {
    /// <summary>Les nouveaux noms. Remplacer garde le reste du nom ; numéroter repart de zéro. L'extension ne change jamais.</summary>
    public static List<string> Noms(IList<string> noms, bool numeroter, string a, string b, int debut) { int l = Math.Max(2, (debut + noms.Count - 1).ToString().Length); return noms.Select((n, i) => { var x = Path.GetExtension(n); var c = Path.GetFileNameWithoutExtension(n); if (x.Length == n.Length) { c = n; x = ""; } return (numeroter ? (a.Trim() == "" ? c : a.Trim()) + " " + (debut + i).ToString(new string('0', l)) : a == "" ? c : System.Text.RegularExpressions.Regex.Replace(c, System.Text.RegularExpressions.Regex.Escape(a), (b ?? "").Replace("$", "$$"), System.Text.RegularExpressions.RegexOptions.IgnoreCase)).Trim() + x; }).ToList(); }
    /// <summary>Ce qui empêche de renommer, ou null. « presents » : tous les noms du dossier.</summary>
    public static string Probleme(IList<string> avant, IList<string> apres, IEnumerable<string> presents) { if (apres.Any(n => Path.GetFileNameWithoutExtension(n) == "" || n.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || n.EndsWith("."))) return "Un nom ne convient pas à Windows."; if (apres.Distinct(StringComparer.OrdinalIgnoreCase).Count() < apres.Count) return "Deux fichiers auraient le même nom."; var autres = new HashSet<string>(presents, StringComparer.OrdinalIgnoreCase); autres.ExceptWith(avant); var d = apres.FirstOrDefault(autres.Contains); return d == null ? null : "« " + d + " » existe déjà."; }
    /// <summary>En deux temps, pour que 1→2 et 2→3 ne se gênent pas. Si l'un rate, tout revient.</summary>
    public static void Faire(string dossier, IList<string> avant, IList<string> apres) {
      var faits = new Stack<(string de, string vers)>(); void M(string de, string vers) { var a = Path.Combine(dossier, de); var b = Path.Combine(dossier, vers); if (Directory.Exists(a)) Directory.Move(a, b); else File.Move(a, b); faits.Push((de, vers)); } var marque = "~" + Guid.NewGuid().ToString("N").Substring(0, 8) + "-";
      try { for (int i = 0; i < avant.Count; i++) if (avant[i] != apres[i]) M(avant[i], marque + i); for (int i = 0; i < avant.Count; i++) if (avant[i] != apres[i]) M(marque + i, apres[i]); } catch { while (faits.Count > 0) { var (de, vers) = faits.Pop(); var a = Path.Combine(dossier, vers); var b = Path.Combine(dossier, de); try { if (Directory.Exists(a)) Directory.Move(a, b); else File.Move(a, b); } catch { } } throw; }
      for (int i = 0; i < avant.Count; i++) if (avant[i] != apres[i]) Etiquettes.Suivre(Path.Combine(dossier, avant[i]), Path.Combine(dossier, marque + i)); for (int i = 0; i < avant.Count; i++) if (avant[i] != apres[i]) Etiquettes.Suivre(Path.Combine(dossier, marque + i), Path.Combine(dossier, apres[i]));
    }
  }

  // ======== Onglets, colonnes, étiquettes et renommage, dans Fichiers ========
  sealed partial class Fichiers {
    sealed class Onglet { public List<string> Passe = new List<string>(); public int Ou = -1; public string Dossier; }
    readonly List<Onglet> onglets = new List<Onglet> { new Onglet() }; int actif; readonly StackPanel barre = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(8, 4, 8, 0), Visibility = Visibility.Collapsed }; readonly StackPanel parents = new StackPanel { Orientation = Orientation.Horizontal }; bool enColonnes; Button bColonnes; (string dossier, List<string> avant, List<string> apres)? dernierLot;

    void Ranger(Onglet o) { o.Passe = passe.ToList(); o.Ou = ou; o.Dossier = dossier; }
    public void NouvelOnglet(string p, bool devant = true) { if (onglets.Count >= 20) return; Ranger(onglets[actif]); onglets.Insert(actif + 1, new Onglet { Passe = { p }, Ou = 0, Dossier = p }); if (devant) Changer(actif + 1, false); else Barre(); }
    void Changer(int n, bool garder = true) { if (n < 0 || n >= onglets.Count) return; if (garder) Ranger(onglets[actif]); actif = n; var o = onglets[n]; passe.Clear(); passe.AddRange(o.Passe); ou = o.Ou; if (!Aller(o.Dossier, null, false)) Aller(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)); liste.Focus(); }
    void FermerOnglet(int n) { if (onglets.Count == 1) { Close(); return; } if (n != actif) { onglets.RemoveAt(n); if (n < actif) actif--; Barre(); return; } onglets.RemoveAt(n); actif = Math.Min(n, onglets.Count - 1); Changer(actif, false); }
    void Barre() {
      barre.Children.Clear(); barre.Visibility = onglets.Count > 1 ? Visibility.Visible : Visibility.Collapsed; if (onglets.Count < 2) return; onglets[actif].Dossier = dossier; double l = Math.Max(70, Math.Min(190, (ActualWidth - 260) / onglets.Count - 4));
      for (int i = 0; i < onglets.Count; i++) { int n = i; var p = onglets[i].Dossier; var nom = Path.GetFileName(p.TrimEnd('\\')); if (nom == "") nom = p; var d = new DockPanel(); var x = UI.Bouton(UI.Icone("croix", 11, i == actif ? "SurAccent" : "Texte"), () => FermerOnglet(n)); x.Width = x.Height = 20; x.Padding = new Thickness(0); x.Focusable = false; System.Windows.Automation.AutomationProperties.SetName(x, "Fermer l'onglet " + nom); DockPanel.SetDock(x, Dock.Right); d.Children.Add(x); var t = UI.Texte(nom, 12.5, "Herite"); t.TextWrapping = TextWrapping.NoWrap; t.TextTrimming = TextTrimming.CharacterEllipsis; d.Children.Add(t);
        var b = UI.Bouton(d, () => { if (n != actif) Changer(n); }, i == actif ? "ToucheClaire" : "Touche"); b.Width = l; b.Height = 28; b.Padding = new Thickness(10, 0, 4, 0); b.Margin = new Thickness(0, 0, 4, 0); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.Focusable = false; b.ToolTip = p; System.Windows.Automation.AutomationProperties.SetName(b, "Onglet " + nom); b.MouseDown += (s, e) => { if (e.ChangedButton == MouseButton.Middle) { FermerOnglet(n); e.Handled = true; } }; b.AllowDrop = true; b.DragOver += (s, e) => { e.Effects = Effet(e, p); e.Handled = true; }; b.Drop += (s, e) => { Deposer(e, p); e.Handled = true; }; barre.Children.Add(b); }
    }

    // ---- Colonnes : les dossiers parents restent visibles à gauche ----
    void Colonnes(bool oui) { enColonnes = oui; bColonnes.SetResourceReference(StyleProperty, oui ? "ToucheClaire" : "Touche"); Parents(); }
    async void Parents() {
      parents.Children.Clear(); if (!enColonnes || dossier == null) return; var l = new List<string>(); for (var d = Directory.GetParent(dossier.TrimEnd('\\').Length > 2 ? dossier.TrimEnd('\\') : dossier); d != null && l.Count < (ActualWidth > 1250 ? 3 : ActualWidth > 980 ? 2 : 1); d = d.Parent) l.Insert(0, d.FullName); var ici = dossier; bool c = caches;
      var lus = await Task.Run(() => l.Select(p => { try { var t = Disque.Lister(p, c); foreach (var e in t) e.Base = p; Disque.Trier(t, 0, false); return t; } catch { return new List<Element>(); } }).ToList()); if (ici != dossier || !enColonnes || tout == null) return; parents.Children.Clear();
      for (int i = 0; i < l.Count; i++) {
        var suite = i + 1 < l.Count ? l[i + 1] : ici; var b = new ListBox { FocusVisualStyle = null, Width = 190, BorderThickness = new Thickness(0), Background = Brushes.Transparent, ItemsSource = lus[i], ItemContainerStyle = liste.ItemContainerStyle, ItemTemplate = liste.ItemTemplate, Focusable = false, Margin = new Thickness(6, 0, 0, 0) }; VirtualizingPanel.SetIsVirtualizing(b, true); VirtualizingPanel.SetVirtualizationMode(b, VirtualizationMode.Recycling); ScrollViewer.SetHorizontalScrollBarVisibility(b, ScrollBarVisibility.Disabled); System.Windows.Automation.AutomationProperties.SetName(b, "Dans " + l[i]);
        b.SelectedItem = lus[i].FirstOrDefault(e => string.Equals(Path.Combine(e.Base, e.Nom), suite.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)); if (b.SelectedItem != null) { var bb = b; b.Loaded += (s, e) => bb.ScrollIntoView(bb.SelectedItem); } b.PreviewMouseLeftButtonUp += (s, e) => { if (!(Sous(e.OriginalSource)?.DataContext is Element x)) return; if (x.Dossier) Aller(Chemin(x)); else Aller(x.Base, x.Nom); e.Handled = true; }; var bo = new Border { Child = b, BorderThickness = new Thickness(0, 0, 1, 0) }; bo.SetResourceReference(Border.BorderBrushProperty, "Bord"); parents.Children.Add(bo);
      }
    }

    // ---- Étiquettes ----
    void Colorer(int n) { Etiquettes.Mettre(Choisis, n); signature = null; foreach (var f in Ouvertes) { f.Redessiner(); f.signature = null; f.Cotes(); } }
    MenuItem MenuCouleurs() { var m = new MenuItem { Header = "Étiquette" }; var c = Choisis; for (int i = 0; i < Etiquettes.Couleurs.Length; i++) { int n = i; var e = UI.Entree(Etiquettes.Couleurs[i].nom, () => Colorer(n)); e.Icon = new System.Windows.Shapes.Ellipse { Width = 11, Height = 11, Fill = Etiquettes.Couleurs[i].b }; m.Items.Add(e); } m.Items.Add(new Separator()); m.Items.Add(UI.Entree("Aucune", () => Colorer(-1), null, c.Any(p => Etiquettes.De(p) >= 0))); return m; }
    /// <summary>Tous les fichiers d'une couleur, où qu'ils soient.</summary>
    async void Montrer(int n) { int ce = ++tour; stop.Cancel(); var l = await Task.Run(() => Etiquettes.L.Where(x => x.Value == n).Select(x => x.Key).ToList().Select(p => { try { var d = Directory.Exists(p); FileSystemInfo f = d ? new DirectoryInfo(p) : (FileSystemInfo)new FileInfo(p); return f.Exists ? new Element { Nom = p, Attributs = (int)f.Attributes, Date = f.LastWriteTimeUtc.ToFileTimeUtc(), Taille = d ? 0 : ((FileInfo)f).Length } : null; } catch { return null; } }).Where(e => e != null).ToList()); if (ce != tour || tout == null) return; tout = l; resultats = true; Ranger(new HashSet<string>(), true); liste.Focus(); }

    // ---- Renommer en lot ----
    void RenommerLot() {
      var ch = liste.SelectedItems.Cast<Element>().ToList(); if (ch.Count < 2 || resultats) return; ch = vus.Where(ch.Contains).ToList(); var avant = ch.Select(e => e.Nom).ToList(); var ici = dossier; List<string> apres = avant; bool numero = false;
      var w = new Window { Owner = this, Title = "Renommer", Width = 540, SizeToContent = SizeToContent.Height, WindowStartupLocation = WindowStartupLocation.CenterOwner, ResizeMode = ResizeMode.NoResize, WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, ShowInTaskbar = false, FontFamily = UI.Police }; var s = new StackPanel(); s.Children.Add(UI.Texte("Renommer " + ch.Count + " éléments", 16, "Texte", true)); var modes = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 10) }; s.Children.Add(modes); Button b1 = null, b2 = null, ok = null;
      var a = Atelier.Champ("Chercher", out var ca, 36); var b = Atelier.Champ("Remplacer par", out var cb, 36); cb.Margin = new Thickness(0, 8, 0, 0); var nom = Atelier.Champ("Nom commun, par exemple Vacances", out var cn, 36); cn.Visibility = Visibility.Collapsed; s.Children.Add(ca); s.Children.Add(cb); s.Children.Add(cn); var vue = new StackPanel { Margin = new Thickness(2, 12, 0, 0) }; s.Children.Add(vue); var mal = UI.Texte("", 12.5, "Accent"); mal.Margin = new Thickness(2, 8, 0, 0); s.Children.Add(mal);
      void Voir() { apres = Lot.Noms(avant, numero, numero ? nom.Text : a.Text, b.Text, 1); vue.Children.Clear(); for (int i = 0; i < Math.Min(5, avant.Count); i++) { var t = UI.Texte(avant[i] + "   →   " + apres[i], 12.5, avant[i] == apres[i] ? "Gris" : "Texte"); t.TextWrapping = TextWrapping.NoWrap; t.TextTrimming = TextTrimming.CharacterEllipsis; vue.Children.Add(t); } if (avant.Count > 5) vue.Children.Add(UI.Texte("et " + (avant.Count - 5) + " autres", 12, "Gris")); var p = Lot.Probleme(avant, apres, tout.Select(e => e.Nom)); mal.Text = p ?? ""; ok.IsEnabled = p == null && !avant.SequenceEqual(apres); }
      void Mode(bool n) { numero = n; b1.SetResourceReference(StyleProperty, n ? "Second" : "Principal"); b2.SetResourceReference(StyleProperty, n ? "Principal" : "Second"); ca.Visibility = cb.Visibility = n ? Visibility.Collapsed : Visibility.Visible; cn.Visibility = n ? Visibility.Visible : Visibility.Collapsed; Voir(); (n ? nom : a).Focus(); }
      b1 = UI.Bouton("Remplacer un mot", () => Mode(false), "Principal"); b1.Margin = new Thickness(0, 0, 8, 0); b2 = UI.Bouton("Numéroter", () => Mode(true), "Second"); modes.Children.Add(b1); modes.Children.Add(b2); foreach (var t in new[] { a, b, nom }) t.TextChanged += (o, e) => Voir();
      var bas = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) }; var an = UI.Bouton("Annuler", () => w.Close(), "Second"); an.IsCancel = true; an.Margin = new Thickness(0, 0, 8, 0); bas.Children.Add(an); ok = UI.Bouton("Renommer", () => { try { Lot.Faire(ici, avant, apres); dernierLot = (ici, avant, apres); w.Close(); Relire(); } catch (Exception e) { mal.Text = e.Message; } }, "Principal"); ok.IsDefault = true; System.Windows.Automation.AutomationProperties.SetName(ok, "Renommer tout"); bas.Children.Add(ok); s.Children.Add(bas); w.Content = UI.Carte(s, 20); Voir(); w.Loaded += (o, e) => a.Focus(); w.ShowDialog();
    }
    void DefaireLot() { if (!(dernierLot is ValueTuple<string, List<string>, List<string>> d)) return; try { Lot.Faire(d.Item1, d.Item3, d.Item2); dernierLot = null; Relire(); } catch (Exception e) { MessageBox.Show(this, e.Message, "Fichiers"); } }
  }
}
