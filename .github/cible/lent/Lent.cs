// Ouvre tout Limpide, une chose après l'autre, et note ce qui fait attendre l'interface, avec la ligne en cause.
using System; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.Linq; using System.Reflection; using System.Threading; using System.Threading.Tasks; using System.Windows; using System.Windows.Threading;
static class Lent {
  static Assembly A; static Thread ui; static Dictionary<string, int> piles = new Dictionary<string, int>(); static double pire; static readonly object verrou = new object(); static volatile bool fini;
  static object Appel(string type, string nom, params object[] a) {
    var t = A.GetType("Limpide." + type, true); var m = t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Where(x => x.Name == nom && x.GetParameters().Length >= a.Length && x.GetParameters().Skip(a.Length).All(p => p.IsOptional) && a.Select((v, i) => v == null || x.GetParameters()[i].ParameterType.IsInstanceOfType(v)).All(y => y)).OrderBy(x => x.GetParameters().Length).First();
    return m.Invoke(null, a.Concat(m.GetParameters().Skip(a.Length).Select(p => p.DefaultValue)).ToArray());
  }
  static object Champ(object o, string type, string nom) => A.GetType("Limpide." + type).GetField(nom, BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(o);
  static string Pile() {
    StackTrace s = null; var ok = new ManualResetEventSlim(); ui.Suspend(); var garde = new Thread(() => { if (!ok.Wait(400)) try { ui.Resume(); } catch { } }); garde.Start(); try { s = new StackTrace(ui, false); } catch { } finally { ok.Set(); try { ui.Resume(); } catch { } }
    var f = s?.GetFrames(); if (f == null) return "?"; var l = f.Select(x => x.GetMethod()).Where(m => m?.DeclaringType != null).ToList(); var notres = l.Where(m => (m.DeclaringType.FullName ?? "").StartsWith("Limpide.")).Take(3).Select(m => m.DeclaringType.FullName.Substring(8) + "." + m.Name); var bas = l.Take(2).Select(m => m.DeclaringType.Name + "." + m.Name);
    return string.Join(" < ", bas) + "  ||  " + string.Join(" < ", notres);
  }
  static void Veiller(Dispatcher d) {
    while (!fini) { var q = Stopwatch.StartNew(); var e = new ManualResetEventSlim(); d.BeginInvoke(DispatcherPriority.Send, new Action(e.Set)); string dernier = null; bool perdu = false; while (!e.Wait(25)) { if (q.ElapsedMilliseconds > 45) { var p = dernier = Pile(); lock (verrou) { piles.TryGetValue(p, out int k); piles[p] = k + 1; } } if (q.ElapsedMilliseconds > 700 && dernier != null && dernier.Contains("GetMessageW")) { perdu = true; break; } } if (!perdu) lock (verrou) pire = Math.Max(pire, q.Elapsed.TotalMilliseconds); Thread.Sleep(4); }
  }
  static async Task Mesurer(string nom, Action a, int apres = 900) {
    lock (verrou) { pire = 0; piles.Clear(); } var q = Stopwatch.StartNew(); string mal = null; try { a(); } catch (Exception e) { mal = (e.InnerException ?? e).Message; } double appel = q.Elapsed.TotalMilliseconds; await Dispatcher.CurrentDispatcher.InvokeAsync(() => { }, DispatcherPriority.ContextIdle); double vu = q.Elapsed.TotalMilliseconds; await Task.Delay(apres); double b; List<KeyValuePair<string, int>> l; lock (verrou) { b = pire; l = piles.OrderByDescending(x => x.Value).Take(4).ToList(); }
    Console.WriteLine($"lent {Math.Max(vu, b),6:0} ms  {nom}  (appel {appel:0}, affiché {vu:0}, blocage {b:0}){(mal == null ? "" : "  !! " + mal)}"); if (Math.Max(vu, b) > 90) foreach (var x in l) Console.WriteLine($"lent           x{x.Value} {x.Key}");
  }
  static void Fermer() { foreach (Window w in Application.Current.Windows.Cast<Window>().ToList()) if (!w.AllowsTransparency && w.Title != "") try { w.Close(); } catch { } }
  [STAThread] static int Main(string[] a) {
    Console.OutputEncoding = System.Text.Encoding.UTF8; A = Assembly.LoadFrom(Path.GetFullPath(a[0])); foreach (var (t, n) in new[] { (typeof(Application), "_resourceAssembly"), (typeof(System.Windows.Navigation.BaseUriHelper), "_resourceAssembly") }) t.GetField(n, BindingFlags.Static | BindingFlags.NonPublic)?.SetValue(null, A); ui = Thread.CurrentThread; var depart = Stopwatch.StartNew();
    new Thread(() => { Dispatcher d; while ((d = Dispatcher.FromThread(ui)) == null) Thread.Sleep(5); Veiller(d); }) { IsBackground = true }.Start();
    Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(async () => {
      try {
        double t = depart.Elapsed.TotalMilliseconds; lock (verrou) { Console.WriteLine($"lent {t,6:0} ms  démarrage jusqu'au bureau affiché"); foreach (var x in piles.OrderByDescending(x => x.Value).Take(12)) Console.WriteLine($"lent           x{x.Value} {x.Key}"); } await Task.Delay(6000);
        await Mesurer("rien, pour comparer", () => { });
        if (a.Length > 1) { for (int fois = 0; fois < 3; fois++) await Defiler(); fini = true; try { Appel("BarreWindows", "Rendre"); } catch { } Console.Out.Flush(); Environment.Exit(0); }
        foreach (var k in new[] { "", " (2e fois)" }) {
          await Mesurer("panneau réseau" + k, () => Appel("Programme", "OuvrirReseau", new object[] { null })); await Mesurer("centre de contrôle" + k, () => Appel("Programme", "OuvrirCentre")); await Mesurer("notifications" + k, () => Appel("Programme", "OuvrirVolet")); await Mesurer("toutes les applis" + k, () => Appel("Programme", "OuvrirLanceur")); await Mesurer("recherche" + k, () => Appel("Programme", "OuvrirRecherche"));
          var re = Application.Current.Windows.Cast<Window>().FirstOrDefault(w => w.Title == "Recherche Limpide"); if (re != null) { var ch = Trouver<System.Windows.Controls.TextBox>(re); foreach (var m in new[] { "f", "fi", "fir", "parametres", "vlc" }) await Mesurer("  taper « " + m + " »" + k, () => ch.Text = m, 700); Appel("Programme", "OuvrirRecherche"); await Task.Delay(300); }
          foreach (var p in ((Array)Champ(null, "Principal", "Pages")).Cast<object>().Select(x => (string)x.GetType().GetField("Item1").GetValue(x))) await Mesurer("Limpide, " + p + k, () => Appel("Programme", "OuvrirPrincipal", p)); Fermer();
          foreach (var p in ((Array)Champ(null, "Parametres", "Groupes")).Cast<object>().SelectMany(x => ((Array)x.GetType().GetField("Pages").GetValue(x)).Cast<object>()).Select(x => (string)x.GetType().GetField("Item1").GetValue(x)).Distinct()) await Mesurer("Paramètres, " + p + k, () => Appel("Programme", "OuvrirParametres", p)); Fermer();
          foreach (var f in new[] { "Envoi", "Agenda", "Apercu", "Sauvegarde", "Piles", "Concentration", "Raccourcis", "Magasin" }) { await Mesurer("appli " + f + k, () => Appel("Fonctions", "Ouvrir", f)); Fermer(); }
          await Mesurer("appli Fichiers" + k, () => Appel("Programme", "OuvrirFichiers", @"C:\Windows\System32", true), 2000); Fermer(); await Mesurer("appli Météo" + k, () => Appel("Programme", "OuvrirMeteo")); Fermer(); await Mesurer("appli Tâches" + k, () => Appel("Taches", "Ouvrir"), 1500); Fermer(); await Mesurer("appli Navigateur" + k, () => Appel("Programme", "OuvrirNavigateur"), 2500); Fermer(); await Task.Delay(2500);
        }
        await Mesurer("10 secondes sans rien faire", () => { }, 10000);
      } catch (Exception e) { Console.WriteLine("lent !! " + e); }
      fini = true; try { Appel("BarreWindows", "Rendre"); } catch { } Console.Out.Flush(); Environment.Exit(0);
    }));
    return (int)Appel("Programme", "Lancer", new object[] { new[] { "--portable", "--discret" } });
  }
  /// <summary>Fait défiler la grille pendant 3 secondes, un peu à chaque image, et compte les images.</summary>
  static async Task Defiler() {
    Appel("Programme", "OuvrirLanceur"); await Task.Delay(4000); var w = Application.Current.Windows.Cast<Window>().First(x => x.Title == "Toutes les applications"); var v = Tous<System.Windows.Controls.ScrollViewer>(w).OrderByDescending(x => x.ScrollableHeight).FirstOrDefault();       // le champ de recherche en contient un aussi
    if (v == null || v.ScrollableHeight < 50) { Console.WriteLine($"lent !! rien à faire défiler ({v?.ScrollableHeight})"); Appel("Programme", "OuvrirLanceur"); await Task.Delay(1000); return; }
    var q = Stopwatch.StartNew(); var l = new List<double>(); double avant = 0; TimeSpan vue = TimeSpan.Zero; EventHandler h = (s, e) => { var r = ((System.Windows.Media.RenderingEventArgs)e).RenderingTime; if (r == vue) return; vue = r; double n = q.Elapsed.TotalMilliseconds; l.Add(n - avant); avant = n; double tour = n / 1500 % 2; v.ScrollToVerticalOffset(v.ScrollableHeight * (tour < 1 ? tour : 2 - tour)); };
    System.Windows.Media.CompositionTarget.Rendering += h; await Task.Delay(3000); System.Windows.Media.CompositionTarget.Rendering -= h; l.Sort(); Console.WriteLine($"lent DEFILE  {l.Count / 3.0:0} images par seconde, attente habituelle {l[l.Count / 2]:0} ms, pire {l[l.Count - 1]:0} ms, hauteur {v.ScrollableHeight:0}"); Appel("Programme", "OuvrirLanceur"); await Task.Delay(1000);
  }
  static IEnumerable<T> Tous<T>(DependencyObject o) where T : DependencyObject { for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(o); i++) { var c = System.Windows.Media.VisualTreeHelper.GetChild(o, i); if (c is T t) yield return t; foreach (var x in Tous<T>(c)) yield return x; } }
  static T Trouver<T>(DependencyObject o) where T : DependencyObject { for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(o); i++) { var c = System.Windows.Media.VisualTreeHelper.GetChild(o, i); if (c is T t) return t; var r = Trouver<T>(c); if (r != null) return r; } return null; }
}
