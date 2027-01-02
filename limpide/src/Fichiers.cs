using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Threading;

namespace Limpide {
  /// <summary>Un fichier ou un dossier : le strict nécessaire, car un dossier peut en contenir cent mille.</summary>
  sealed class Element { public string Nom, Base; public long Taille, Date; public int Attributs; public bool Dossier => (Attributs & 0x10) != 0; public bool EnLigne => (Attributs & 0x441000) != 0; public override string ToString() => Nom; }

  /// <summary>Lecture des dossiers et opérations. Copier, déplacer et jeter passent par Windows : mêmes questions, même corbeille, mêmes droits que l'Explorateur.</summary>
  static class Disque {
    [StructLayout(LayoutKind.Sequential, Pack = 4, CharSet = CharSet.Unicode)] struct TROUVE4 { public int attributs; public long cree, lu, ecrit; public uint hautTaille, basTaille, r0, r1; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string nom; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 14)] public string court; }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr FindFirstFileEx(string p, int niveau, out TROUVE4 d, int op, IntPtr f, int drapeaux);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool FindNextFile(IntPtr h, out TROUVE4 d);
    [DllImport("kernel32.dll")] static extern bool FindClose(IntPtr h);

    static string Long(string p) => p.Length < 240 || p.StartsWith(@"\\?\") ? p : p.StartsWith(@"\\") ? @"\\?\UNC\" + p.Substring(2) : @"\\?\" + p;
    public static List<Element> Lister(string dossier, bool caches) {
      var l = new List<Element>(); var h = FindFirstFileEx(Long(Path.Combine(dossier, "*")), 1, out var d, 0, IntPtr.Zero, 2);
      if (h == (IntPtr)(-1)) { int e = Marshal.GetLastWin32Error(); if (e == 2) return l; throw new System.ComponentModel.Win32Exception(e); }
      try { do { if (d.nom == "." || d.nom == ".." || !caches && (d.attributs & 6) != 0) continue; l.Add(new Element { Nom = d.nom, Attributs = d.attributs, Date = d.ecrit, Taille = (long)d.hautTaille << 32 | d.basTaille }); } while (FindNextFile(h, out d)); } finally { FindClose(h); }
      l.TrimExcess(); return l;
    }
    /// <summary>Cherche dans les sous-dossiers, sans suivre les raccourcis de dossiers (ils peuvent tourner en rond). Les noms rendus sont relatifs au départ.</summary>
    public static List<Element> Chercher(string depart, string mots, bool caches, CancellationToken stop, int max = 2000) {
      var l = new List<Element>(); var q = Applis.Simplifier(mots).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); var file = new Queue<string>(); file.Enqueue("");
      while (file.Count > 0 && l.Count < max && !stop.IsCancellationRequested) {
        var ici = file.Dequeue(); List<Element> t; try { t = Lister(Path.Combine(depart, ici), caches); } catch { continue; }       // dossier interdit : on passe
        foreach (var e in t) { var rel = Path.Combine(ici, e.Nom); if (e.Dossier && (e.Attributs & 0x400) == 0) file.Enqueue(rel); var n = Applis.Simplifier(e.Nom); if (q.All(n.Contains)) { e.Nom = rel; l.Add(e); if (l.Count >= max) break; } }
      }
      return l;
    }
    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)] static extern int StrCmpLogicalW(string a, string b);
    /// <summary>Dossiers d'abord, puis par nom (2 avant 10), date ou taille.</summary>
    public static void Trier(List<Element> l, int par, bool envers) {
      int s = envers ? -1 : 1;
      l.Sort((a, b) => { if (a.Dossier != b.Dossier) return a.Dossier ? -1 : 1; int c = par == 1 ? a.Date.CompareTo(b.Date) : par == 2 ? a.Taille.CompareTo(b.Taille) : 0; return c != 0 ? c * s : StrCmpLogicalW(a.Nom, b.Nom) * (par == 0 ? s : 1); });
    }

    // ---- Opérations ----
    [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IShellItem { }
    [ComImport, Guid("947AAB5F-0A5C-4C13-B4D6-4BF7836FC9F8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFileOperation {
      void Advise(IntPtr s, out uint c); void Unadvise(uint c); void SetOperationFlags(uint f); void SetProgressMessage([MarshalAs(UnmanagedType.LPWStr)] string m); void SetProgressDialog(IntPtr d); void SetProperties(IntPtr p); void SetOwnerWindow(IntPtr h);
      void ApplyPropertiesToItem(IShellItem i); void ApplyPropertiesToItems(IntPtr i); void RenameItem(IShellItem i, [MarshalAs(UnmanagedType.LPWStr)] string nom, IntPtr s); void RenameItems(IntPtr i, [MarshalAs(UnmanagedType.LPWStr)] string nom);
      void MoveItem(IShellItem i, IShellItem vers, [MarshalAs(UnmanagedType.LPWStr)] string nom, IntPtr s); void MoveItems(IntPtr i, IShellItem vers); void CopyItem(IShellItem i, IShellItem vers, [MarshalAs(UnmanagedType.LPWStr)] string nom, IntPtr s); void CopyItems(IntPtr i, IShellItem vers);
      void DeleteItem(IShellItem i, IntPtr s); void DeleteItems(IntPtr i); void NewItem(IShellItem vers, uint a, [MarshalAs(UnmanagedType.LPWStr)] string nom, [MarshalAs(UnmanagedType.LPWStr)] string modele, IntPtr s);
      [PreserveSig] int PerformOperations(); void GetAnyOperationsAborted([MarshalAs(UnmanagedType.Bool)] out bool a);
    }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)] static extern void SHCreateItemFromParsingName(string n, IntPtr bc, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IShellItem i);
    static IShellItem Objet(string p) { var g = typeof(IShellItem).GUID; SHCreateItemFromParsingName(p, IntPtr.Zero, ref g, out var i); return i; }

    public enum Acte { Copier, Deplacer, Jeter, Detruire, Renommer }
    /// <summary>Rend vrai si tout s'est fait. Windows montre la progression et pose ses questions (remplacer, droits, trop gros pour la corbeille).</summary>
    public static Task<bool> Faire(Acte a, IList<string> quoi, string vers, IntPtr fenetre, bool muet = false) {
      var t = new TaskCompletionSource<bool>();
      var f = new Thread(() => {
        try {
          var op = (IFileOperation)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("3AD05575-8857-4850-9277-11B85BDB8E09")));
          bool ici = a == Acte.Copier && quoi.All(p => string.Equals(Path.GetDirectoryName(p), vers.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase) || string.Equals(Path.GetDirectoryName(p), vers, StringComparison.OrdinalIgnoreCase));
          op.SetOperationFlags((a == Acte.Detruire ? 0x10u : 0x40u | 0x20000000 | 0x4000 | (a == Acte.Jeter ? 0x80000u : 0)) | (ici ? 0x8u : 0) | (muet ? 0x4u | 0x10 | 0x400 : 0));       // copie sur place : « - Copie »
          if (fenetre != IntPtr.Zero) op.SetOwnerWindow(fenetre);
          var d = a == Acte.Copier || a == Acte.Deplacer ? Objet(vers) : null;
          foreach (var p in quoi) { var o = Objet(p); if (a == Acte.Copier) op.CopyItem(o, d, null, IntPtr.Zero); else if (a == Acte.Deplacer) op.MoveItem(o, d, null, IntPtr.Zero); else if (a == Acte.Renommer) op.RenameItem(o, vers, IntPtr.Zero); else op.DeleteItem(o, IntPtr.Zero); }
          int r = op.PerformOperations(); op.GetAnyOperationsAborted(out var arret); Marshal.ReleaseComObject(op); t.SetResult(r >= 0 && !arret);
        } catch (Exception e) { Journal.Note("fichiers", e); t.SetResult(false); }
      }) { IsBackground = false }; f.SetApartmentState(ApartmentState.STA); f.Start(); return t.Task;       // pas en arrière-plan : une copie finit même si on quitte Limpide
    }
    public static string Libre(string dossier, string nom, string ext = "") { var p = Path.Combine(dossier, nom + ext); for (int i = 2; File.Exists(p) || Directory.Exists(p); i++) p = Path.Combine(dossier, nom + " " + i + ext); return p; }

    // ---- Icônes : une par type de fichier, une par fichier seulement pour les photos et les programmes ----
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct INFO { public IntPtr icone; public int i, a; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string nom; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string type; }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SHGetFileInfo(string p, int a, ref INFO i, int t, uint f);
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
    static readonly Dictionary<string, ImageSource> Types = new Dictionary<string, ImageSource>(); static readonly Dictionary<string, ImageSource> Vues = new Dictionary<string, ImageSource>(); static readonly Queue<string> Ordre = new Queue<string>();
    static readonly List<Tuple<Rang, string, string, bool>> Attente = new List<Tuple<Rang, string, string, bool>>(); static Thread fil;
    static readonly HashSet<string> Propres = new HashSet<string> { ".exe", ".lnk", ".ico", ".url", ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".heic", ".tif", ".tiff", ".mp4", ".mov", ".mkv", ".avi", ".webm" };
    public static ImageSource Icone(Rang r, string chemin, Element e) {
      var ext = e.Dossier ? "\\" : Path.GetExtension(e.Nom).ToLowerInvariant(); bool propre = !e.Dossier && !e.EnLigne && Propres.Contains(ext);
      if (propre) { var cle = chemin + "|" + e.Date; if (Vues.TryGetValue(cle, out var v)) return v; Demander(r, chemin, cle, true); }
      if (Types.TryGetValue(ext, out var t)) return t; if (!propre || ext != ".exe") Demander(r, ext, ext, false); return null;
    }
    static void Demander(Rang r, string quoi, string cle, bool propre) {
      lock (Attente) {
        if (Attente.Any(a => a.Item3 == cle && a.Item1 == r)) return; Attente.Add(Tuple.Create(r, quoi, cle, propre)); if (Attente.Count > 200) Attente.RemoveAt(0);
        if (fil == null) { fil = new Thread(Dessiner) { IsBackground = true, Priority = ThreadPriority.BelowNormal }; fil.SetApartmentState(ApartmentState.STA); fil.Start(); } else Monitor.Pulse(Attente);
      }
    }
    static void Dessiner() {
      while (true) {
        Tuple<Rang, string, string, bool> a;
        lock (Attente) { while (Attente.Count == 0) if (!Monitor.Wait(Attente, 5000) && Attente.Count == 0) { fil = null; return; } a = Attente[Attente.Count - 1]; Attente.RemoveAt(Attente.Count - 1); }       // le dernier demandé est celui qu'on voit ; rien à faire pendant 5 s : le fil s'arrête
        ImageSource s = null; try { s = a.Item4 ? Applis.Vignette(a.Item2, 40) : DuType(a.Item2); } catch { }
        if (s != null) Application.Current?.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => {
          if (!a.Item4) Types[a.Item3] = s; else if (!Vues.ContainsKey(a.Item3)) { Vues[a.Item3] = s; Ordre.Enqueue(a.Item3); while (Ordre.Count > 300) Vues.Remove(Ordre.Dequeue()); }
          a.Item1.InvalidateVisual(); if (!a.Item4) a.Item1.Voisins();
        }));
      }
    }
    static ImageSource DuType(string ext) {
      var i = new INFO(); SHGetFileInfo(ext == "\\" ? "dossier" : "x" + ext, ext == "\\" ? 0x10 : 0x80, ref i, Marshal.SizeOf(typeof(INFO)), 0x100 | 0x10); if (i.icone == IntPtr.Zero) return null;
      try { var b = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(i.icone, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); b.Freeze(); return b; } finally { DestroyIcon(i.icone); }
    }
    public static void Oublier() { Types.Clear(); Vues.Clear(); Ordre.Clear(); lock (Attente) Attente.Clear(); }
  }

  /// <summary>Une ligne de la liste, dessinée d'un trait : un seul objet au lieu d'une dizaine.</summary>
  sealed class Rang : FrameworkElement {
    public Rang() { Height = 30; DataContextChanged += (s, e) => InvalidateVisual(); SnapsToDevicePixels = true; RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality); }
    public Fichiers Hote => hote ?? (hote = Window.GetWindow(this) as Fichiers); Fichiers hote;
    public const double Date = 128, Taille = 82; static readonly Typeface Lettre = new Typeface(UI.Police, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal); static readonly System.Globalization.CultureInfo Fr = new System.Globalization.CultureInfo("fr-FR");
    public void Voisins() => Hote?.Redessiner();
    FormattedText T(string t, double l, Brush b, double taille) => new FormattedText(t, Fr, FlowDirection.LeftToRight, Lettre, taille, b, VisualTreeHelper.GetDpi(this).PixelsPerDip) { MaxTextWidth = Math.Max(1, l), MaxLineCount = 1, Trimming = TextTrimming.CharacterEllipsis };
    protected override Size MeasureOverride(Size s) => new Size(0, 30);
    protected override void OnRender(DrawingContext d) {
      if (!(DataContext is Element e) || Hote == null) return; double l = ActualWidth; var c = TextElement.GetForeground(this); d.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, l, 30));
      bool pale = (e.Attributs & 6) != 0 || Hote.EstCoupe(e); if (pale) d.PushOpacity(.5);
      var i = Disque.Icone(this, Hote.Chemin(e), e); if (i != null) { double f = Math.Min(22 / i.Width, 22 / i.Height); d.DrawImage(i, new Rect(11 - i.Width * f / 2, 15 - i.Height * f / 2, i.Width * f, i.Height * f)); }
      int et = Etiquettes.De(Hote.Chemin(e)); if (e.Base != null) { var nb = T(e.Nom, l - 36 - (et >= 0 ? 16 : 0), c, 13); d.DrawText(nb, new Point(32, 15 - nb.Height / 2)); if (et >= 0) d.DrawEllipse(Etiquettes.Couleurs[et].b, null, new Point(l - 8, 15), 4.5, 4.5); if (pale) d.Pop(); return; }
      bool etroit = l < 420; double nom = l - 32 - (etroit ? 0 : Date) - Taille - 12 - (et >= 0 ? 18 : 0); var n = T(e.Nom, nom, c, 13); d.DrawText(n, new Point(32, 15 - n.Height / 2)); if (et >= 0) d.DrawEllipse(Etiquettes.Couleurs[et].b, null, new Point(32 + n.Width + 12, 15), 4.5, 4.5);
      d.PushOpacity(.62);
      if (!etroit && e.Date > 0) { var t = T(Jour(DateTime.FromFileTime(e.Date)), Date, c, 12); d.DrawText(t, new Point(l - Taille - Date, 15 - t.Height / 2)); }
      if (!e.Dossier) { var t = T(Nettoyage.Lisible(e.Taille), Taille, c, 12); d.DrawText(t, new Point(l - t.Width, 15 - t.Height / 2)); }
      d.Pop(); if (pale) d.Pop();
    }
    static string Jour(DateTime t) { var a = DateTime.Today; return t.Date == a ? "Aujourd'hui, " + t.ToString("HH:mm") : t.Date == a.AddDays(-1) ? "Hier, " + t.ToString("HH:mm") : t.ToString(t.Year == a.Year ? "d MMM, HH:mm" : "d MMM yyyy", Fr); }
  }

  /// <summary>L'explorateur de fichiers de Limpide.</summary>
  sealed partial class Fichiers : Window {
    public static readonly List<Fichiers> Ouvertes = new List<Fichiers>();
    string dossier; readonly List<string> passe = new List<string>(); int ou = -1; List<Element> tout = new List<Element>(), vus = new List<Element>(); int tri; bool envers, caches; CancellationTokenSource stop = new CancellationTokenSource(); bool resultats; int tour;
    readonly ListBox liste = new ListBox { FocusVisualStyle = null, BorderThickness = new Thickness(0), Background = Brushes.Transparent, SelectionMode = SelectionMode.Extended, Margin = new Thickness(8, 0, 4, 0), AllowDrop = true };
    readonly StackPanel cotes = new StackPanel { Margin = new Thickness(10, 12, 10, 10) }, fil = new StackPanel { Orientation = Orientation.Horizontal }; readonly TextBox saisie = Champ("Chemin"), cherche = Champ("Rechercher ici"); readonly TextBlock etat = UI.Texte("", 12, "Gris"), vide = UI.Texte("", 14, "Gris");
    Button encore; bool essai;       // essai : un compte a déjà été demandé pour ce dossier
    readonly Button[] colonnes = new Button[3]; Button avant, arriere, monter; readonly Canvas dessus = new Canvas(); TextBox renomme;
    FileSystemWatcher garde; readonly DispatcherTimer bientot = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) }, filtre = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
    static HashSet<string> coupes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    static TextBox Champ(string nom) { var t = new TextBox { BorderThickness = new Thickness(0), Background = Brushes.Transparent, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center, FocusVisualStyle = null, Padding = new Thickness(6, 0, 6, 0) }; t.SetResourceReference(ForegroundProperty, "Texte"); t.SetResourceReference(System.Windows.Controls.Primitives.TextBoxBase.CaretBrushProperty, "Accent"); System.Windows.Automation.AutomationProperties.SetName(t, nom); return t; }
    static string Connu(string id, Environment.SpecialFolder s) { try { if (s == 0) { var g = new Guid(id); if (SHGetKnownFolderPath(ref g, 0, IntPtr.Zero, out var p) == 0) { var r = Marshal.PtrToStringUni(p); Marshal.FreeCoTaskMem(p); return r; } return null; } return Environment.GetFolderPath(s); } catch { return null; } }
    [DllImport("shell32.dll")] static extern int SHGetKnownFolderPath(ref Guid g, uint f, IntPtr t, out IntPtr p);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern bool SHObjectProperties(IntPtr h, uint t, string n, string page);

    public Fichiers(string depart) {
      Title = "Fichiers"; Width = 920; Height = 600; MinWidth = 520; MinHeight = 320; FontFamily = UI.Police; FontSize = 13; UseLayoutRounding = true; Icon = Programme.Logo; WindowStyle = WindowStyle.None; WindowStartupLocation = Ouvertes.Count == 0 ? WindowStartupLocation.CenterScreen : WindowStartupLocation.Manual;
      if (Ouvertes.Count > 0) { Left = Ouvertes.Last().Left + 28; Top = Ouvertes.Last().Top + 28; }
      SetResourceReference(BackgroundProperty, "Fond"); SetResourceReference(ForegroundProperty, "Texte");
      WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 48, CornerRadius = new CornerRadius(0), GlassFrameThickness = new Thickness(0, 0, 0, 1), ResizeBorderThickness = new Thickness(6), UseAeroCaptionButtons = false });
      UI.Coins(this);
      Ouvertes.Add(this); Closed += (s, e) => { Ouvertes.Remove(this); garde?.Dispose(); stop.Cancel(); bientot.Stop(); filtre.Stop(); tout = vus = null; liste.ItemsSource = null; if (Ouvertes.Count == 0) Disque.Oublier(); Programme.FichiersFermes(); Memoire.Alleger(); };
      StateChanged += (s, e) => { if (WindowState == WindowState.Minimized) Memoire.Alleger(); };

      var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(188) }); g.ColumnDefinitions.Add(new ColumnDefinition());
      var flanc = new Border(); flanc.SetResourceReference(Border.BackgroundProperty, "Flanc"); var f = new DockPanel(); flanc.Child = f; g.Children.Add(flanc);
      var feux = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(14, 15, 0, 0) }; DockPanel.SetDock(feux, Dock.Top); f.Children.Add(feux); foreach (var b in Principal.Feux(this)) feux.Children.Add(b);
      f.Children.Add(new ScrollViewer { Content = cotes, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false });

      var d = new DockPanel(); Grid.SetColumn(d, 1); g.Children.Add(d);
      var haut = new DockPanel { Height = 48, Margin = new Thickness(8, 6, 10, 0) }; DockPanel.SetDock(haut, Dock.Top); d.Children.Add(haut);
      if (Programme.Seul != null) { var pa = Theme.Petit(); pa.Margin = new Thickness(5, 0, 0, 0); DockPanel.SetDock(pa, Dock.Right); haut.Children.Add(pa); }
      Button B(string ic, string nom, Action a) { var b = UI.Bouton(UI.Icone(ic, 17, "Herite"), a, "Touche"); b.Width = b.Height = 32; b.Padding = new Thickness(0); b.Margin = new Thickness(0, 0, 3, 0); b.ToolTip = nom; b.Focusable = false; System.Windows.Automation.AutomationProperties.SetName(b, nom); WindowChrome.SetIsHitTestVisibleInChrome(b, true); haut.Children.Add(b); return b; }
      arriere = B("gauche", "Précédent", () => Historique(-1)); avant = B("droite", "Suivant", () => Historique(1)); monter = B("haut", "Dossier parent", Monter); bColonnes = B("onglets", "Vue en colonnes", () => Colonnes(!enColonnes)); SizeChanged += (s, e) => { if (Math.Abs(e.NewSize.Width - e.PreviousSize.Width) > 1) { if (enColonnes) Parents(); Barre(); } };
      Border Creux(UIElement x, double l) { var b = new Rainure { Height = 32, Child = x, Margin = new Thickness(5, 0, 0, 0) }.Arrondir(7); if (l > 0) b.Width = l; b.SetResourceReference(Border.BackgroundProperty, "Champ"); WindowChrome.SetIsHitTestVisibleInChrome(b, true); return b; }
      var ch = new DockPanel(); var loupe = UI.Icone("loupe", 14, "Gris", 2); loupe.Margin = new Thickness(9, 0, 0, 0); ch.Children.Add(loupe); var indice = UI.Texte("Rechercher", 13, "Gris"); indice.IsHitTestVisible = false; indice.Margin = new Thickness(9, 0, 0, 0); var gc = new Grid(); gc.Children.Add(indice); gc.Children.Add(cherche); ch.Children.Add(gc);
      var bc = Creux(ch, 170); DockPanel.SetDock(bc, Dock.Right); haut.Children.Add(bc); var gf = new Grid { ClipToBounds = true, Background = Brushes.Transparent }; gf.Children.Add(fil); gf.Children.Add(saisie); saisie.Visibility = Visibility.Collapsed; haut.Children.Add(Creux(gf, 0)); gf.MouseLeftButtonUp += (s, e) => Ecrire();

      DockPanel.SetDock(barre, Dock.Top); d.Children.Add(barre);
      var tetes = new DockPanel { Height = 26, Margin = new Thickness(18, 4, 24, 2) }; DockPanel.SetDock(tetes, Dock.Top); d.Children.Add(tetes);
      foreach (var c in new[] { (2, Rang.Taille), (1, Rang.Date), (0, 0.0) }) { int n = c.Item1; var b = UI.Bouton("", () => { if (tri == n) envers = !envers; else { tri = n; envers = n > 0; } Ranger(); }); b.Padding = new Thickness(n == 0 ? 32 : 0, 0, 0, 0); b.HorizontalContentAlignment = n == 2 ? HorizontalAlignment.Right : HorizontalAlignment.Left; b.FontSize = 12; b.Focusable = false; if (n > 0) { b.Width = c.Item2; DockPanel.SetDock(b, Dock.Right); } colonnes[n] = b; tetes.Children.Add(b); }
      var bas = new Border { Height = 28, Padding = new Thickness(18, 0, 14, 0), Child = etat }; DockPanel.SetDock(bas, Dock.Bottom); d.Children.Add(bas); DockPanel.SetDock(parents, Dock.Left); d.Children.Insert(1, parents);
      var milieu = new Grid(); milieu.Children.Add(liste); vide.HorizontalAlignment = HorizontalAlignment.Center; vide.IsHitTestVisible = false; milieu.Children.Add(vide); encore = UI.Bouton("Réessayer", () => { essai = false; vide.Text = "Connexion…"; Relire("", true); }, "Second"); encore.HorizontalAlignment = HorizontalAlignment.Center; encore.VerticalAlignment = VerticalAlignment.Center; encore.Margin = new Thickness(0, 90, 0, 0); encore.Visibility = Visibility.Collapsed; milieu.Children.Add(encore); vide.VerticalAlignment = VerticalAlignment.Center; vide.TextAlignment = TextAlignment.Center; vide.MaxWidth = 440; milieu.Children.Add(dessus); d.Children.Add(milieu); Content = g;

      liste.ItemContainerStyle = (Style)Application.Current.Resources["Fichier"]; liste.ItemTemplate = new DataTemplate { VisualTree = new FrameworkElementFactory(typeof(Rang)) };
      VirtualizingPanel.SetIsVirtualizing(liste, true); VirtualizingPanel.SetVirtualizationMode(liste, VirtualizationMode.Recycling); VirtualizingPanel.SetScrollUnit(liste, ScrollUnit.Pixel); VirtualizingPanel.SetCacheLength(liste, new VirtualizationCacheLength(0)); ScrollViewer.SetHorizontalScrollBarVisibility(liste, ScrollBarVisibility.Disabled); System.Windows.Automation.AutomationProperties.SetName(liste, "Contenu du dossier");

      liste.SelectionChanged += (s, e) => { Compter(); if (Apercu.Ouvert && liste.SelectedItem is Element x) Apercu.Montrer(UI.Poignee(this), Chemin(x)); };
      liste.MouseDoubleClick += (s, e) => { if (e.ChangedButton == MouseButton.Left && Sous(e.OriginalSource) != null) Ouvrir(); };
      liste.PreviewMouseDown += (s, e) => { if (e.ChangedButton == MouseButton.Middle && Sous(e.OriginalSource)?.DataContext is Element x && x.Dossier) { NouvelOnglet(Chemin(x), false); e.Handled = true; } };
      liste.PreviewMouseLeftButtonDown += Attraper; liste.PreviewMouseMove += Tirer; liste.PreviewMouseLeftButtonUp += (s, e) => { if (seul != null) { var x = seul; seul = null; liste.SelectedItem = x; } else if (enColonnes && prise != null && Keyboard.Modifiers == 0 && Sous(e.OriginalSource)?.DataContext is Element y && y.Dossier) { prise = null; Dispatcher.BeginInvoke(new Action(() => Aller(Chemin(y)))); } prise = null; };
      liste.MouseRightButtonUp += (s, e) => { if (Sous(e.OriginalSource) == null) liste.UnselectAll(); Menu(); e.Handled = true; };
      liste.DragOver += (s, e) => { e.Effects = Effet(e, Cible(e.OriginalSource)); e.Handled = true; }; liste.Drop += (s, e) => { Deposer(e, Cible(e.OriginalSource)); e.Handled = true; };
      PreviewKeyDown += Touches; PreviewMouseDown += (s, e) => { if (e.ChangedButton == MouseButton.XButton1) Historique(-1); else if (e.ChangedButton == MouseButton.XButton2) Historique(1); };
      saisie.KeyDown += (s, e) => { if (e.Key == Key.Enter) { var p = Environment.ExpandEnvironmentVariables(saisie.Text.Trim().Trim('"')); FermerSaisie(); if (!Lointain.Est(p) && File.Exists(p)) Aller(Path.GetDirectoryName(p), Path.GetFileName(p)); else if (p != "") Aller(p); e.Handled = true; } else if (e.Key == Key.Escape) { FermerSaisie(); e.Handled = true; } }; saisie.LostKeyboardFocus += (s, e) => FermerSaisie();
      cherche.TextChanged += (s, e) => { indice.Visibility = cherche.Text == "" ? Visibility.Visible : Visibility.Hidden; filtre.Stop(); filtre.Start(); }; filtre.Tick += (s, e) => { filtre.Stop(); if (resultats && cherche.Text == "") Relire(); else if (!resultats) Ranger(); };
      cherche.KeyDown += (s, e) => { if (e.Key == Key.Enter && cherche.Text.Trim() != "") { Fouiller(); e.Handled = true; } else if (e.Key == Key.Escape) { cherche.Text = ""; liste.Focus(); e.Handled = true; } else if (e.Key == Key.Down) { liste.Focus(); e.Handled = true; } };
      bientot.Tick += (s, e) => { bientot.Stop(); if (renomme == null && !resultats) Relire(); };
      Activated += (s, e) => Cotes();
      if (!Aller(depart)) Aller(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)); Loaded += (s, e) => liste.Focus();
    }

    // ---- Se déplacer ----
    public string Chemin(Element e) => Path.Combine(e.Base ?? dossier, e.Nom);
    List<string> Choisis => liste.SelectedItems.Cast<Element>().Select(Chemin).ToList();
    bool Aller(string p, string choisir = null, bool noter = true) {
      try { p = Path.GetFullPath(p); } catch { return false; }
      bool loin = Lointain.Est(p); if (!loin && !Directory.Exists(p)) { if (IsLoaded) Message.Show(this, "Ce dossier n'existe pas, ou n'est pas branché :\n" + p, "Fichiers"); return false; }
      dossier = p; cherche.Text = ""; resultats = false; if (noter) { if (ou + 1 < passe.Count) passe.RemoveRange(ou + 1, passe.Count - ou - 1); passe.Add(p); if (passe.Count > 100) passe.RemoveAt(0); ou = passe.Count - 1; }
      var n = Path.GetFileName(p.TrimEnd('\\')); Title = (n == "" ? p : n) + " – Fichiers"; arriere.IsEnabled = ou > 0; avant.IsEnabled = ou < passe.Count - 1; monter.IsEnabled = Directory.GetParent(p) != null;
      Miettes(); Cotes(); Barre(); Parents(); tout = new List<Element>(); essai = false; if (loin) { garde?.Dispose(); garde = null; Ranger(new HashSet<string>(), true, true); vide.Text = "Connexion…"; } Relire(choisir ?? "", true); if (!loin) Veiller(); return true;
    }
    void Historique(int sens) { int n = ou + sens; if (n < 0 || n >= passe.Count) return; var ancien = Path.GetFileName(dossier); ou = n; Aller(passe[n], sens < 0 ? ancien : null, false); }
    void Monter() { var p = Directory.GetParent(dossier.Length > 3 ? dossier.TrimEnd('\\') : dossier); if (p != null) Aller(p.FullName, Path.GetFileName(dossier)); }
    /// <summary>Surveiller un disque réseau peut demander de longues secondes : jamais depuis l'interface.</summary>
    async void VeillerLoin() { var p = dossier; int ce = tour; FileSystemWatcher g = null; await Task.Run(() => { try { g = new FileSystemWatcher(p) { NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.Size | NotifyFilters.LastWrite }; } catch { } }); if (g == null) return; if (p != dossier || tout == null) { g.Dispose(); return; } Action a = () => Dispatcher.BeginInvoke(new Action(() => { if (!bientot.IsEnabled) bientot.Start(); })); g.Created += (s, e) => a(); g.Deleted += (s, e) => a(); g.Renamed += (s, e) => a(); g.Changed += (s, e) => a(); garde?.Dispose(); garde = g; await Task.Run(() => { try { g.EnableRaisingEvents = true; } catch { } }); }       // sans reprise en cas d'erreur : F5
    void Veiller() {
      garde?.Dispose(); garde = null;
      try { garde = new FileSystemWatcher(dossier) { NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.Size | NotifyFilters.LastWrite }; Action a = () => Dispatcher.BeginInvoke(new Action(() => { if (!bientot.IsEnabled) bientot.Start(); })); garde.Created += (s, e) => a(); garde.Deleted += (s, e) => a(); garde.Renamed += (s, e) => { Dispatcher.BeginInvoke(new Action(() => Etiquettes.Suivre(e.OldFullPath, e.FullPath))); a(); }; garde.Changed += (s, e) => a(); garde.Error += (s, e) => a(); garde.EnableRaisingEvents = true; } catch { }       // disque réseau sans suivi : F5
    }
    async void Relire(string choisir = null, bool neuf = false) {
      int ce = ++tour; stop.Cancel(); resultats = false; var p = dossier; bool c = caches; var garder = neuf ? new HashSet<string>() : new HashSet<string>(liste.SelectedItems.Cast<Element>().Select(e => e.Nom)); if (!string.IsNullOrEmpty(choisir)) garder.Add(choisir);
      bool loin = Lointain.Est(p); encore.Visibility = Visibility.Collapsed;
      try { var t = Task.Run(() => Lointain.Lister(p, c)); if (loin && await Task.WhenAny(t, Task.Delay(4000)) != t && ce == tour && tout != null && neuf) vide.Text = "Ça répond lentement… Vérifie que l'appareil est allumé."; var l = await t; if (ce != tour || tout == null) return; tout = l; vide.Text = ""; if (loin && garde == null) VeillerLoin(); }
      catch (Exception e) {
        if (ce != tour || tout == null) return; int code = (e as System.ComponentModel.Win32Exception)?.NativeErrorCode ?? 0;
        if (loin) { if (Lointain.VeutUnCompte(code) && (code != 5 || Lointain.Racine(p)) && !essai) { essai = true; if (Connecter(p, code)) { Relire(choisir, neuf); return; } } if (ce != tour || tout == null) return; if (!neuf && tout.Count > 0) { etat.Text = Lointain.Dire(code); return; } tout = new List<Element>(); Ranger(garder, neuf, true); vide.Text = Lointain.Dire(code); encore.Visibility = Visibility.Visible; return; }
        if (!Directory.Exists(p)) { var h = Directory.GetParent(p); while (h != null && !h.Exists) h = h.Parent; if (h != null) { Aller(h.FullName); return; } } tout = new List<Element>(); vide.Text = code == 5 ? "Windows interdit l'accès à ce dossier." : "Impossible de lire ce dossier."; Ranger(garder, neuf, true); return;
      }
      Ranger(garder, neuf);
      if (neuf && liste.SelectedItem == null && vus.Count > 0 && cherche.Text == "") liste.ScrollIntoView(vus[0]);
    }
    void Ranger() => Ranger(new HashSet<string>(liste.SelectedItems.Cast<Element>().Select(e => e.Nom)), false);
    void Ranger(HashSet<string> garder, bool neuf, bool erreur = false) {
      var q = Applis.Simplifier(cherche.Text); var l = resultats || q == "" ? tout.ToList() : tout.Where(e => Applis.Simplifier(e.Nom).Contains(q)).ToList(); Disque.Trier(l, tri, envers);
      var sv = Defile; double y = neuf ? 0 : sv?.VerticalOffset ?? 0; vus = l; liste.ItemsSource = l;
      if (garder.Count > 0) { var ch = l.Where(e => garder.Contains(e.Nom)).ToList(); foreach (var e in ch) liste.SelectedItems.Add(e); if (neuf && ch.Count > 0) { liste.ScrollIntoView(ch[0]); liste.UpdateLayout(); if (!cherche.IsKeyboardFocused && liste.ItemContainerGenerator.ContainerFromItem(ch[0]) is ListBoxItem i) i.Focus(); } }
      if (!neuf) sv?.ScrollToVerticalOffset(y);
      if (!erreur) vide.Text = l.Count > 0 ? "" : q != "" ? (resultats ? "Rien trouvé" : "Rien ici. Entrée pour chercher dans les sous-dossiers.") : "Dossier vide";
      for (int i = 0; i < 3; i++) colonnes[i].Content = UI.Texte(new[] { "Nom", "Modifié", "Taille" }[i] + (tri == i ? envers ? "  ↓" : "  ↑" : ""), 12, tri == i ? "Texte" : "Gris");
      Compter();
    }
    ScrollViewer Defile { get { DependencyObject o = liste; while (o != null && !(o is ScrollViewer)) o = VisualTreeHelper.GetChildrenCount(o) > 0 ? VisualTreeHelper.GetChild(o, 0) : null; return o as ScrollViewer; } }
    async void Fouiller() {
      int ce = ++tour; stop.Cancel(); stop = new CancellationTokenSource(); var s = stop.Token; var p = dossier; var m = cherche.Text; bool c = caches; etat.Text = "Recherche dans les sous-dossiers…";
      var l = await Task.Run(() => Disque.Chercher(p, m, c, s)); if (ce != tour || tout == null || s.IsCancellationRequested) return; tout = l; resultats = true; Ranger(new HashSet<string>(), true); liste.Focus();
    }
    void Compter() {
      if (vus == null) return; var ch = liste.SelectedItems.Cast<Element>().ToList(); string S(int n, string m) => n + " " + m + (n > 1 ? "s" : ""); string libre = Lointain.Libre(dossier, Compter) is string li ? "   ·   " + li + " libres" : "";
      long t = ch.Where(e => !e.Dossier).Sum(e => e.Taille); etat.Text = (ch.Count > 0 ? S(ch.Count, "élément") + (ch.Count > 1 ? " choisis" : " choisi") + (t > 0 ? ", " + Nettoyage.Lisible(t) : "") : S(vus.Count, resultats ? "résultat" : "élément") + (resultats && vus.Count >= 2000 ? " (les premiers)" : "")) + libre;
    }
    void Miettes() {
      fil.Children.Clear(); var l = new List<string>(); for (var d = new DirectoryInfo(dossier); d != null; d = d.Parent) l.Insert(0, d.FullName); var maison = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile); int debut = l.FindIndex(x => string.Equals(x, maison, StringComparison.OrdinalIgnoreCase)); if (debut > 0) l.RemoveRange(0, debut); bool coupe = l.Count > 4; if (coupe) l.RemoveRange(0, l.Count - 4);
      for (int i = 0; i < l.Count; i++) { var p = l[i]; if (i > 0 || coupe) fil.Children.Add(UI.Texte(coupe && i == 0 ? "…  ›" : "›", 13, "Gris")); var n = Path.GetFileName(p.TrimEnd('\\')); var x = UI.Texte(string.Equals(p, maison, StringComparison.OrdinalIgnoreCase) ? "Chez moi" : n == "" ? p : n, 13, "Texte", i == l.Count - 1); x.TextWrapping = TextWrapping.NoWrap; x.MaxWidth = 220; x.TextTrimming = TextTrimming.CharacterEllipsis; var b = UI.Bouton(x, () => Aller(p)); b.Padding = new Thickness(7, 0, 7, 0); b.Height = 26; b.Focusable = false; fil.Children.Add(b); }
    }
    void Ecrire() { fil.Visibility = Visibility.Collapsed; saisie.Visibility = Visibility.Visible; saisie.Text = dossier; saisie.Focus(); saisie.SelectAll(); }
    void FermerSaisie() { if (saisie.Visibility != Visibility.Visible) return; saisie.Visibility = Visibility.Collapsed; fil.Visibility = Visibility.Visible; liste.Focus(); }
    string signature;
    static List<(string nom, string p, string ic, string det)> lieux; static int lieuxLocaux; static bool cherchent;
    /// <summary>Les dossiers et les disques, lus en arrière-plan : un disque endormi ou un appareil éteint ne fige jamais la fenêtre.</summary>
    async void Cotes() {
      if (lieux != null) LesCotes(); if (cherchent) return; cherchent = true; try { var (l, n) = await Task.Run(() => Lieux()); lieux = l; lieuxLocaux = n; } catch (Exception e) { Journal.Note("disques", e); } finally { cherchent = false; } foreach (var f in Ouvertes.ToList()) if (f.tout != null && lieux != null) f.LesCotes();
    }
    static (List<(string nom, string p, string ic, string det)>, int) Lieux() {
      var l = new List<(string nom, string p, string ic, string det)>(); void A(string n, string p, string ic) { if (!string.IsNullOrEmpty(p) && Directory.Exists(p)) l.Add((n, p, ic, null)); }
      A("Chez moi", Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "accueil"); A("Bureau", Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "ecran"); A("Téléchargements", Connu("374DE290-123F-4565-9164-39C4925E467B", 0), "bas"); A("Documents", Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "fichier"); A("Images", Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "image"); A("Musique", Environment.GetFolderPath(Environment.SpecialFolder.MyMusic), "son"); A("Vidéos", Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "film"); A("OneDrive", Environment.GetEnvironmentVariable("OneDrive"), "nuage");
      int n1 = l.Count; try { foreach (var d in DriveInfo.GetDrives()) if (d.DriveType == DriveType.Network) { var (no, su) = Lointain.Nom(d.Name); l.Add((no, d.Name, "disque", su)); } else if (d.IsReady) l.Add(((d.VolumeLabel == "" ? d.DriveType == DriveType.Removable ? "Clé USB" : "Disque" : d.VolumeLabel) + " (" + d.Name.TrimEnd('\\') + ")", d.Name, "disque", Nettoyage.Lisible(d.AvailableFreeSpace) + " libres")); } catch { }
      foreach (var c in Lointain.Connus()) if (!l.Any(x => x.p.StartsWith(c + ":"))) { var (no, su) = Lointain.Nom(c + ":\\"); l.Add((no, c + ":\\", "disque", su)); }
      return (l, n1);
    }
    void LesCotes() {
      var l = lieux; int n1 = lieuxLocaux;
      var s = dossier + "|" + string.Join("|", l.Select(x => x.p + x.det)); if (s == signature) return; signature = s; cotes.Children.Clear();
      for (int i = 0; i < l.Count; i++) {
        var x = l[i]; if (i == n1) { var t = UI.Texte("Disques", 12, "Gris", true); t.Margin = new Thickness(8, 12, 0, 5); cotes.Children.Add(t); }
        bool ici = string.Equals(x.p.TrimEnd('\\'), dossier.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase); var c = new StackPanel { Orientation = Orientation.Horizontal }; c.Children.Add(UI.Icone(x.ic, 17, "Herite")); var n = new StackPanel { Margin = new Thickness(9, 0, 0, 0) }; var no = UI.Texte(x.nom, 13, "Herite"); no.TextWrapping = TextWrapping.NoWrap; no.TextTrimming = TextTrimming.CharacterEllipsis; no.MaxWidth = 118; n.Children.Add(no); if (x.det != null) { var de = UI.Texte(x.det, 11, "Herite"); de.Opacity = .65; n.Children.Add(de); } c.Children.Add(n);
        var b = UI.Bouton(c, () => { Aller(x.p); liste.Focus(); }, ici ? "ToucheClaire" : "Plat"); b.Height = x.det == null ? 32 : 42; b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Padding = new Thickness(8, 0, 4, 0); b.Margin = new Thickness(0, 0, 0, 1); b.AllowDrop = true; System.Windows.Automation.AutomationProperties.SetName(b, x.nom);
        b.DragOver += (o, e) => { e.Effects = Effet(e, x.p); e.Handled = true; }; b.Drop += (o, e) => { Deposer(e, x.p); e.Handled = true; }; cotes.Children.Add(b);
      }
      var coul = Etiquettes.L.Values.Distinct().Where(n => n >= 0 && n < Etiquettes.Couleurs.Length).OrderBy(n => n).ToList(); if (coul.Count > 0) { var t = UI.Texte("Étiquettes", 12, "Gris", true); t.Margin = new Thickness(8, 12, 0, 5); cotes.Children.Add(t); foreach (var n in coul) { var c = new StackPanel { Orientation = Orientation.Horizontal }; c.Children.Add(new System.Windows.Shapes.Ellipse { Width = 11, Height = 11, Fill = Etiquettes.Couleurs[n].b, Margin = new Thickness(3, 0, 3, 0) }); var no = UI.Texte(Etiquettes.Couleurs[n].nom, 13, "Herite"); no.Margin = new Thickness(9, 0, 0, 0); c.Children.Add(no); var b = UI.Bouton(c, () => Montrer(n)); b.Height = 30; b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Padding = new Thickness(8, 0, 4, 0); System.Windows.Automation.AutomationProperties.SetName(b, "Étiquette " + Etiquettes.Couleurs[n].nom); cotes.Children.Add(b); } }
      var co = new StackPanel { Orientation = Orientation.Horizontal }; co.Children.Add(UI.Icone("corbeille", 17, "Herite")); var tc = UI.Texte("Corbeille", 13, "Herite"); tc.Margin = new Thickness(9, 0, 0, 0); co.Children.Add(tc); var bc = UI.Bouton(co, () => Process.Start("explorer.exe", "shell:RecycleBinFolder")); bc.Height = 32; bc.HorizontalContentAlignment = HorizontalAlignment.Left; bc.Padding = new Thickness(8, 0, 4, 0); bc.Margin = new Thickness(0, 10, 0, 0); cotes.Children.Add(bc);
    }
    public void Redessiner() { foreach (var r in Rangs(liste)) r.InvalidateVisual(); }
    static IEnumerable<Rang> Rangs(DependencyObject o) { for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { var c = VisualTreeHelper.GetChild(o, i); if (c is Rang r) yield return r; else foreach (var x in Rangs(c)) yield return x; } }

    // ---- Agir ----
    void Ouvrir() {
      var ch = liste.SelectedItems.Cast<Element>().ToList(); if (ch.Count == 0) return; if (ch.Count == 1 && ch[0].Dossier) { Aller(Chemin(ch[0])); return; }
      if (ch.Count > 15 && Message.Show(this, $"Ouvrir {ch.Count} éléments d'un coup ?", "Fichiers", MessageBoxButton.OKCancel) != MessageBoxResult.OK) return;
      foreach (var e in ch) { var p = Chemin(e); if (e.Dossier) { Programme.OuvrirFichiers(p, true); continue; } if (ch.Count == 1 && Fonctions.Active("Magasin") && Conseils.Pour(p) is Produit idee) { var ok = Message.Show(this, $"Rien n'ouvre les {Path.GetExtension(p).ToLowerInvariant()} sur ce PC.\n{idee.Nom} sait le faire, et c'est gratuit. Le voir dans le Magasin ?\n\nNon : choisir un programme déjà installé.", "Fichiers", MessageBoxButton.YesNoCancel, MessageBoxImage.Question); if (ok == MessageBoxResult.Yes) Fonctions.Ouvrir("Magasin", idee.Nom); if (ok == MessageBoxResult.No) AvecQuoi(p); continue; } try { using (Process.Start(new ProcessStartInfo(p) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(p) })) { } } catch (System.ComponentModel.Win32Exception x) { if (x.NativeErrorCode == 1155) AvecQuoi(p); else if (x.NativeErrorCode != 1223) Message.Show(this, x.Message, "Fichiers"); } }       // 1223 : refusé par l'utilisateur
    }
    static void AvecQuoi(string p) => Process.Start(new ProcessStartInfo("rundll32.exe", "shell32.dll,OpenAs_RunDLL " + p) { UseShellExecute = false });
    void Copier(bool couper) {
      var c = Choisis; if (c.Count == 0) return; var d = new DataObject(); var s = new StringCollection(); s.AddRange(c.ToArray()); d.SetFileDropList(s); d.SetData("Preferred DropEffect", new MemoryStream(new byte[] { (byte)(couper ? 2 : 5), 0, 0, 0 }));
      try { Clipboard.SetDataObject(d, true); } catch (COMException) { Message.Show(this, "Un autre programme occupe le presse-papiers. Réessaie.", "Fichiers"); return; } coupes = couper ? new HashSet<string>(c, StringComparer.OrdinalIgnoreCase) : new HashSet<string>(StringComparer.OrdinalIgnoreCase); foreach (var f in Ouvertes) f.Redessiner();
    }
    public bool EstCoupe(Element e) => coupes.Count > 0 && coupes.Contains(Chemin(e));
    async void Coller() {
      try {
        var d = Clipboard.GetDataObject(); if (d == null || !(d.GetData(DataFormats.FileDrop) is string[] f)) return; bool couper = d.GetData("Preferred DropEffect") is MemoryStream m && (m.ReadByte() & 2) != 0; var vers = dossier;
        if (await Disque.Faire(couper ? Disque.Acte.Deplacer : Disque.Acte.Copier, f, vers, UI.Poignee(this)) && couper) { coupes.Clear(); try { Clipboard.Clear(); } catch { } } Relire();
      } catch (COMException e) { Journal.Note("coller", e); }
    }
    async void Supprimer(bool pourDeBon) {
      var c = Choisis; if (c.Count == 0) return; Apercu.Fermer();
      if (pourDeBon && Message.Show(this, c.Count == 1 ? $"Supprimer « {Path.GetFileName(c[0])} » pour de bon ?\nIl n'ira pas dans la corbeille." : $"Supprimer {c.Count} éléments pour de bon ?\nIls n'iront pas dans la corbeille.", "Fichiers", MessageBoxButton.OKCancel, MessageBoxImage.Warning, MessageBoxResult.Cancel) != MessageBoxResult.OK) return;
      await Disque.Faire(pourDeBon ? Disque.Acte.Detruire : Disque.Acte.Jeter, c, null, UI.Poignee(this)); Relire();
    }
    void Nouveau() { try { var p = Disque.Libre(dossier, "Nouveau dossier"); Directory.CreateDirectory(p); tout.Add(new Element { Nom = Path.GetFileName(p), Attributs = 0x10, Date = DateTime.Now.ToFileTime() }); if (cherche.Text != "") cherche.Text = ""; Ranger(new HashSet<string> { Path.GetFileName(p) }, true); Renommer(); } catch (UnauthorizedAccessException) { Message.Show(this, "Windows interdit d'écrire dans ce dossier.", "Fichiers"); } catch (IOException e) { Message.Show(this, e.Message, "Fichiers"); } }
    void Renommer() {
      if (liste.SelectedItems.Count > 1) { RenommerLot(); return; }
      if (!(liste.SelectedItem is Element e) || renomme != null) return; liste.ScrollIntoView(e); liste.UpdateLayout(); if (!(liste.ItemContainerGenerator.ContainerFromItem(e) is ListBoxItem i)) return;
      var p = i.TranslatePoint(new Point(38, 2), dessus); var t = Champ("Nouveau nom"); t.Text = Path.GetFileName(e.Nom); t.Width = Math.Max(120, i.ActualWidth - 60); t.Height = 26; t.BorderThickness = new Thickness(1); t.SetResourceReference(BackgroundProperty, "Fond"); t.SetResourceReference(BorderBrushProperty, "Accent"); Canvas.SetLeft(t, p.X); Canvas.SetTop(t, p.Y); dessus.Children.Add(t); renomme = t; bool fini = false;
      async void Finir(bool oui) {
        if (fini) return; fini = true; dessus.Children.Remove(t); renomme = null; liste.Focus(); var n = t.Text.Trim().TrimEnd('.'); if (!oui || n == "" || n == Path.GetFileName(e.Nom)) return;
        if (n.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) { Message.Show(this, "Un nom ne peut pas contenir  \\ / : * ? \" < > |", "Fichiers"); return; }
        if (await Disque.Faire(Disque.Acte.Renommer, new[] { Chemin(e) }, n, UI.Poignee(this)) && !resultats) Relire(n, true);
      }
      t.LostKeyboardFocus += (s, x) => Finir(true); t.KeyDown += (s, x) => { if (x.Key == Key.Enter) { Finir(true); x.Handled = true; } else if (x.Key == Key.Escape) { Finir(false); x.Handled = true; } }; t.Focus(); int pt = e.Dossier ? -1 : t.Text.LastIndexOf('.'); t.Select(0, pt > 0 ? pt : t.Text.Length);
    }
    async void Zip(bool extraire) {
      var c = Choisis; if (c.Count == 0) return; var ici = dossier; etat.Text = extraire ? "Extraction…" : "Compression…";
      try {
        var r = await Task.Run(() => {
          if (extraire) { var d = Disque.Libre(ici, Path.GetFileNameWithoutExtension(c[0])); System.IO.Compression.ZipFile.ExtractToDirectory(c[0], d); return d; }
          var z = Disque.Libre(ici, Path.GetFileNameWithoutExtension(c[0].TrimEnd('\\')), ".zip");
          try { using (var a = System.IO.Compression.ZipFile.Open(z, System.IO.Compression.ZipArchiveMode.Create)) foreach (var p in c) if (Directory.Exists(p)) { int b = Path.GetDirectoryName(p).TrimEnd('\\').Length + 1; foreach (var f in Directory.EnumerateFiles(p, "*", SearchOption.AllDirectories)) System.IO.Compression.ZipFileExtensions.CreateEntryFromFile(a, f, f.Substring(b).Replace('\\', '/')); } else System.IO.Compression.ZipFileExtensions.CreateEntryFromFile(a, p, Path.GetFileName(p)); } catch { File.Delete(z); throw; }
          return z;
        }); if (ici == dossier) Relire(Path.GetFileName(r), true);
      } catch (Exception e) { Journal.Note("zip", e); Message.Show(this, e.Message, "Fichiers"); Compter(); }
    }
    void Menu() {
      var m = new ContextMenu(); var c = Choisis; bool un = c.Count == 1; void A(string t, Action a, string k = null, bool ok = true) => m.Items.Add(UI.Entree(t, a, k, ok)); void T() => m.Items.Add(new Separator());
      if (c.Count > 0) {
        var x = (Element)liste.SelectedItem; A("Ouvrir", Ouvrir, "Entrée"); if (un && !x.Dossier) A("Ouvrir avec…", () => AvecQuoi(c[0])); if (un && x.Dossier) A("Ouvrir dans un onglet", () => NouvelOnglet(c[0])); if (un && x.Dossier) A("Ouvrir dans une autre fenêtre", () => Programme.OuvrirFichiers(c[0], true)); if (un) A("Aperçu", () => Apercu.Montrer(UI.Poignee(this), c[0]), "Espace"); if (c.Count <= 50 && c.All(Visionneuse.Sait) && Programme.Seul == null && Fonctions.Active("Apercu")) A(un ? "Annoter ou signer" : "Assembler en PDF", () => Fonctions.Ouvrir("Apercu", string.Join("|", c))); if (c.Count <= 50 && Programme.Seul == null && Fonctions.Active("Envoi") && liste.SelectedItems.Cast<Element>().All(e => !e.Dossier)) A("Envoyer au téléphone", () => Fonctions.Ouvrir("Envoi", string.Join("|", c))); T();
        A("Couper", () => Copier(true), "Ctrl+X"); A("Copier", () => Copier(false), "Ctrl+C"); A(un ? "Renommer" : "Renommer en lot…", Renommer, "F2", un || !resultats); m.Items.Add(MenuCouleurs()); A("Mettre à la corbeille", () => Supprimer(false), "Suppr"); T();
        if (un && x.Nom.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) A("Extraire ici", () => Zip(true)); else A("Compresser en zip", () => Zip(false));
        if (un) { A("Copier le chemin", () => { try { Clipboard.SetText(c[0]); } catch (COMException) { } }); if (resultats) A("Aller à son dossier", () => Aller(Path.GetDirectoryName(c[0]), Path.GetFileName(c[0]))); A("Montrer dans l'Explorateur Windows", () => Process.Start("explorer.exe", "/select,\"" + c[0] + "\"")); A("Propriétés", () => SHObjectProperties(UI.Poignee(this), 2, c[0], null), "Alt+Entrée"); }
      } else {
        A("Nouveau dossier", Nouveau, "Ctrl+Maj+N"); bool colle = false; try { colle = Clipboard.ContainsFileDropList(); } catch { } A("Coller", Coller, "Ctrl+V", colle); if (dernierLot != null) A("Annuler le renommage en lot", DefaireLot); T(); A("Nouvel onglet", () => NouvelOnglet(dossier), "Ctrl+T"); A("Actualiser", () => Relire(), "F5"); var h = UI.Entree("Fichiers cachés", () => { caches = !caches; Relire(); }, "Ctrl+H"); h.IsChecked = caches; m.Items.Add(h); A("Ouvrir dans le Terminal", () => { try { Process.Start(new ProcessStartInfo("powershell.exe") { WorkingDirectory = dossier, UseShellExecute = true }); } catch { } }); A("Propriétés", () => SHObjectProperties(UI.Poignee(this), 2, dossier, null));
      }
      m.PlacementTarget = liste; m.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint; m.IsOpen = true;
    }
    void Touches(object s, KeyEventArgs e) {
      var k = e.Key == Key.System ? e.SystemKey : e.Key; var m = Keyboard.Modifiers; bool ecrit = Keyboard.FocusedElement is TextBox; e.Handled = true;
      if (k == Key.Left && m == ModifierKeys.Alt) Historique(-1); else if (k == Key.Right && m == ModifierKeys.Alt) Historique(1); else if (k == Key.Up && m == ModifierKeys.Alt) Monter();
      else if (k == Key.L && m == ModifierKeys.Control || k == Key.F4 && m == 0) Ecrire(); else if (k == Key.F && m == ModifierKeys.Control) { cherche.Focus(); cherche.SelectAll(); } else if (k == Key.N && m == ModifierKeys.Control) Programme.OuvrirFichiers(dossier, true); else if (k == Key.W && m == ModifierKeys.Control) FermerOnglet(actif); else if (k == Key.T && m == ModifierKeys.Control) NouvelOnglet(dossier); else if (k == Key.Tab && (m & ModifierKeys.Control) != 0 && onglets.Count > 1) Changer((actif + ((m & ModifierKeys.Shift) != 0 ? onglets.Count - 1 : 1)) % onglets.Count);
      else if (k == Key.N && m == (ModifierKeys.Control | ModifierKeys.Shift)) Nouveau(); else if (k == Key.F5) Relire();
      else if (ecrit) e.Handled = false;
      else if (k == Key.Space && m == 0) { if (Apercu.Ouvert) Apercu.Fermer(); else if (liste.SelectedItem is Element x) Apercu.Montrer(UI.Poignee(this), Chemin(x)); }
      else if (k == Key.Escape) { if (Apercu.Ouvert) Apercu.Fermer(); else if (resultats || cherche.Text != "") { cherche.Text = ""; Relire(); } else liste.UnselectAll(); }
      else if (k == Key.Enter && m == ModifierKeys.Alt) { if (Choisis.Count == 1) SHObjectProperties(UI.Poignee(this), 2, Choisis[0], null); } else if (k == Key.Enter) { Apercu.Fermer(); Ouvrir(); } else if (k == Key.Back) Historique(-1);
      else if (k == Key.C && m == ModifierKeys.Control) Copier(false); else if (k == Key.X && m == ModifierKeys.Control) Copier(true); else if (k == Key.V && m == ModifierKeys.Control) Coller(); else if (k == Key.H && m == ModifierKeys.Control) { caches = !caches; Relire(); }
      else if (k == Key.Delete) Supprimer(m == ModifierKeys.Shift); else if (k == Key.F2) Renommer(); else if (k == Key.Apps || k == Key.F10 && m == ModifierKeys.Shift) Menu();
      else e.Handled = false;
    }

    // ---- Glisser, déposer ----
    Point? prise; Element seul;
    static ListBoxItem Sous(object o) { var d = o as DependencyObject; while (d != null && !(d is ListBoxItem)) d = d is Visual ? VisualTreeHelper.GetParent(d) : null; return d as ListBoxItem; }
    void Attraper(object s, MouseButtonEventArgs e) {
      var i = Sous(e.OriginalSource); seul = null; prise = i == null ? (Point?)null : e.GetPosition(liste); if (i == null) { if (e.OriginalSource is ScrollViewer || e.OriginalSource is Border) liste.UnselectAll(); return; }
      if (i.IsSelected && liste.SelectedItems.Count > 1 && Keyboard.Modifiers == 0 && e.ClickCount == 1) { seul = (Element)i.DataContext; liste.Focus(); e.Handled = true; }       // on attrape peut-être tout le groupe
    }
    void Tirer(object s, MouseEventArgs e) {
      if (prise == null || e.LeftButton != MouseButtonState.Pressed) return; var d = e.GetPosition(liste) - prise.Value; if (Math.Abs(d.X) < 6 && Math.Abs(d.Y) < 6) return; prise = null; seul = null; var c = Choisis; if (c.Count == 0) return;
      var o = new DataObject(DataFormats.FileDrop, c.ToArray()); try { DragDrop.DoDragDrop(liste, o, DragDropEffects.Copy | DragDropEffects.Move | DragDropEffects.Link); } catch (COMException x) { Journal.Note("glisser", x); } if (!bientot.IsEnabled) bientot.Start();
    }
    string Cible(object o) => Sous(o)?.DataContext is Element e && e.Dossier ? Chemin(e) : dossier;
    /// <summary>Comme l'Explorateur : déplacer sur le même disque, copier ailleurs ; Ctrl copie, Maj déplace.</summary>
    static DragDropEffects Effet(DragEventArgs e, string vers) {
      if (!(e.Data.GetData(DataFormats.FileDrop) is string[] f) || f.Length == 0 || f.Any(p => string.Equals(p, vers, StringComparison.OrdinalIgnoreCase) || (vers + "\\").StartsWith(p + "\\", StringComparison.OrdinalIgnoreCase))) return DragDropEffects.None;       // pas dans lui-même
      bool copie = (e.KeyStates & DragDropKeyStates.ControlKey) != 0 || (e.KeyStates & DragDropKeyStates.ShiftKey) == 0 && !string.Equals(Path.GetPathRoot(f[0]), Path.GetPathRoot(vers), StringComparison.OrdinalIgnoreCase); var x = copie ? DragDropEffects.Copy : DragDropEffects.Move;
      if (!copie && f.All(p => string.Equals(Path.GetDirectoryName(p)?.TrimEnd('\\'), vers.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))) return DragDropEffects.None; return (e.AllowedEffects & x) != 0 ? x : DragDropEffects.Copy & e.AllowedEffects;
    }
    async void Deposer(DragEventArgs e, string vers) { var x = Effet(e, vers); if (x == DragDropEffects.None) { e.Effects = x; return; } var f = (string[])e.Data.GetData(DataFormats.FileDrop); e.Effects = DragDropEffects.Copy; await Disque.Faire(x == DragDropEffects.Move ? Disque.Acte.Deplacer : Disque.Acte.Copier, f, vers, UI.Poignee(this)); Relire(); }       // on annonce « copie » : c'est nous qui déplaçons, l'autre programme ne doit rien effacer
  }
}
