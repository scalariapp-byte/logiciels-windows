using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Shell;
using Microsoft.Web.WebView2.Wpf;

namespace Limpide {
  /// <summary>Une vidéo dans un coin, au-dessus de tout. Elle a sa propre vie : fermer le navigateur ne l'arrête pas.</summary>
  sealed class Mini : Window {
    readonly Onglet o; readonly Profil profil; readonly bool prive; readonly Grid place = new Grid();
    public Mini(Onglet o, Profil profil, bool prive) {
      this.o = o; this.profil = profil; this.prive = prive; o.Mini = this; Title = "Vidéo"; UI.Coins(this); Width = 440; Height = 440 * 9 / 16 + 30; MinWidth = 260; MinHeight = 176; Topmost = true; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.CanResize; ShowInTaskbar = false; ShowActivated = false; FontFamily = UI.Police; Icon = Programme.Logo; SetResourceReference(BackgroundProperty, "Fond"); SetResourceReference(ForegroundProperty, "Texte");
      WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 0, CornerRadius = new CornerRadius(0), GlassFrameThickness = new Thickness(0, 0, 0, 1), ResizeBorderThickness = new Thickness(5), UseAeroCaptionButtons = false }); var z = SystemParameters.WorkArea; int n = Programme.Minis.Count; Left = z.Right - Width - 18 - n * 26; Top = z.Bottom - Height - 18 - n * 26; Programme.Minis.Add(this);
      var d = new DockPanel(); var haut = new DockPanel { Height = 30, Background = System.Windows.Media.Brushes.Transparent }; DockPanel.SetDock(haut, Dock.Top); haut.MouseLeftButtonDown += (s, e) => { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); }; void B(string ic, string nom, Action a) { var b = UI.Bouton(UI.Icone(ic, 14, "Herite"), a, "Plat"); b.Width = 32; b.Height = 26; b.Padding = new Thickness(0); b.ToolTip = nom; b.Focusable = false; System.Windows.Automation.AutomationProperties.SetName(b, nom); DockPanel.SetDock(b, Dock.Right); haut.Children.Add(b); }
      B("croix", "Fermer la vidéo", Close); B("onglets", "Remettre dans un onglet", Remettre); B("pause", "Pause ou lecture", async () => { try { await o.Vue.CoreWebView2.ExecuteScriptAsync("(v=>{if(v)v.paused?v.play():v.pause()})(" + Navigateur.LaVideo + ")"); } catch (Exception e) { Journal.Note("vidéo", e); } }); var t = UI.Texte(o.Titre, 12, "Gris"); t.Margin = new Thickness(10, 0, 6, 0); t.TextWrapping = TextWrapping.NoWrap; t.TextTrimming = TextTrimming.CharacterEllipsis; haut.Children.Add(t);
      place.Margin = new Thickness(4, 0, 4, 4); d.Children.Add(haut); d.Children.Add(place); Content = d; o.Vue.Visibility = Visibility.Visible; place.Children.Add(o.Vue); Closed += (s, e) => { Programme.Minis.Remove(this); var v = o.Vue; o.Vue = null; place.Children.Clear(); try { v?.Dispose(); } catch (Exception x) { Journal.Note("vidéo", x); } if (Programme.Navigateurs.Count == 0 && Programme.Minis.Count == 0) Profils.I.Oublier(); Programme.FichiersFermes(); Memoire.Alleger(); };
    }
    async void Remettre() {
      double t = 0; try { var r = await o.Vue.CoreWebView2.ExecuteScriptAsync("(v=>v&&isFinite(v.duration)?v.currentTime:0)(" + Navigateur.LaVideo + ")"); double.TryParse(r, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out t); } catch { }
      var u = o.Url; var n = Programme.Navigateurs.Cast<Navigateur>().LastOrDefault(x => x.Est(profil, prive)); if (n == null) { Programme.OuvrirNavigateur(null, true, prive, profil); n = (Navigateur)Programme.Navigateurs.Last(); } n.Recevoir(u, t); Fenetres.Activer(UI.Poignee(n)); Close();
    }
  }
}
