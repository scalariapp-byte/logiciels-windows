using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Limpide {
  /// <summary>Les messages de Limpide, à la place des boîtes grises de Windows. Même appel que MessageBox.</summary>
  static class Message {
    public static MessageBoxResult Show(string texte, string titre = "Limpide", MessageBoxButton b = MessageBoxButton.OK, MessageBoxImage i = MessageBoxImage.None, MessageBoxResult d = MessageBoxResult.None) => Show(null, texte, titre, b, i, d);
    public static MessageBoxResult Show(Window chez, string texte, string titre = "Limpide", MessageBoxButton b = MessageBoxButton.OK, MessageBoxImage image = MessageBoxImage.None, MessageBoxResult defaut = MessageBoxResult.None) {
      var app = Application.Current; if (app == null || app.Dispatcher.HasShutdownStarted || !app.Resources.Contains("Fond")) return MessageBox.Show(texte, titre, b, image, defaut);       // trop tôt ou trop tard pour dessiner la nôtre
      if (!app.Dispatcher.CheckAccess()) return app.Dispatcher.Invoke(() => Show(chez, texte, titre, b, image, defaut));
      if (chez == null || !chez.IsVisible) chez = app.Windows.OfType<Window>().FirstOrDefault(x => x.IsActive && x.IsVisible && !x.AllowsTransparency);
      var r = b == MessageBoxButton.OK ? MessageBoxResult.OK : b == MessageBoxButton.YesNo ? MessageBoxResult.No : MessageBoxResult.Cancel;
      var w = new Window { Title = titre, Width = 430, SizeToContent = SizeToContent.Height, WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, FontFamily = UI.Police, FontSize = 13, UseLayoutRounding = true, Icon = Programme.Logo, WindowStartupLocation = chez == null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner, Topmost = chez == null || chez.Topmost };
      if (chez != null) w.Owner = chez; w.SetResourceReference(Control.BackgroundProperty, "Fond"); w.SetResourceReference(Control.ForegroundProperty, "Texte"); UI.Coins(w);
      string ic = image == MessageBoxImage.Warning ? "eclair" : image == MessageBoxImage.Question || b != MessageBoxButton.OK ? "main" : "etoile";
      var p = new StackPanel { Margin = new Thickness(24, 24, 24, 20) }; var haut = new DockPanel(); var pa = new Pastille(ic, 46) { VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 0, 16, 0) }; haut.Children.Add(pa);
      var bouts = (texte ?? "").Split(new[] { '\n' }, 2); bool court = bouts[0].Length <= 90; var dits = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; var t1 = UI.Texte(bouts[0].Trim(), court ? 15.5 : 13.5, "Texte", court); t1.LineHeight = court ? 21 : 20; dits.Children.Add(t1);
      if (bouts.Length > 1 && bouts[1].Trim() != "") { var t2 = UI.Texte(bouts[1].Trim(), 13, "Gris"); t2.LineHeight = 19; t2.Margin = new Thickness(0, 7, 0, 0); dits.Children.Add(t2); }
      haut.Children.Add(new ScrollViewer { Content = dits, MaxHeight = 420, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }); p.Children.Add(haut);
      var bas = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 22, 0, 0) }; p.Children.Add(bas);
      void B(string nom, MessageBoxResult v, bool fort, bool annule) { var k = UI.Bouton(nom, () => { r = v; w.Close(); }, fort ? "Principal" : "Second"); k.Height = 38; k.MinWidth = 96; k.Margin = new Thickness(8, 0, 0, 0); k.IsCancel = annule; k.IsDefault = defaut == MessageBoxResult.None ? fort : defaut == v; bas.Children.Add(k); if (k.IsDefault) w.Loaded += (s, e) => k.Focus(); }
      if (b == MessageBoxButton.OK) B("D'accord", MessageBoxResult.OK, true, true);
      else if (b == MessageBoxButton.OKCancel) { B("Annuler", MessageBoxResult.Cancel, false, true); B("Continuer", MessageBoxResult.OK, true, false); }
      else { if (b == MessageBoxButton.YesNoCancel) B("Annuler", MessageBoxResult.Cancel, false, true); B("Non", MessageBoxResult.No, false, b == MessageBoxButton.YesNo); B("Oui", MessageBoxResult.Yes, true, false); }
      var c = new Border { BorderThickness = new Thickness(1), Child = p }; c.SetResourceReference(Border.BorderBrushProperty, "Bord"); w.Content = Toile.Derriere(c, Toile.Fondue(1, 0, .35, 1.1, .8)); c.MouseLeftButtonDown += (s, e) => { try { w.DragMove(); } catch { } };
      w.ShowDialog(); return r;
    }
  }
}
