using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Limpide {
  /// <summary>Un bouton qu'on peut poser où l'on veut : barre du haut, centre de contrôle ou Dock.</summary>
  class Piece {
    public string Id, Nom, Ic; public Func<string> Icone; public Func<string> Detail = () => ""; public Func<bool> Allume = () => false; public Action Lancer; public Func<Task> Basculer;       // Basculer : change un état sans quitter le centre de contrôle
    public bool BarreSeule, Garde;       // Garde : ne se retire pas, sinon on perdrait le menu qui permet de tout régler
    public bool Presente => Fonctions.ParId(Id) == null || Id == "Captures" || Fonctions.Active(Id); public string Dessin => Icone?.Invoke() ?? Ic;
  }

  static class Disposition {
    static Piece P(string id, string nom, string ic, Action lancer, Func<string> detail = null, Func<bool> allume = null, bool barre = false, bool garde = false, Func<Task> basculer = null, Func<string> icone = null) => new Piece { Id = id, Nom = nom, Ic = ic, Lancer = lancer, Detail = detail ?? (() => "Ouvrir"), Allume = allume ?? (() => false), BarreSeule = barre, Garde = garde, Basculer = basculer, Icone = icone };
    static string Court(string t, int n) => t.Length > n ? t.Substring(0, n - 1) + "…" : t; static bool Fenetre => Fenetres.Ouvertes.Any(x => x.H == Fenetres.Active);
    static List<Piece> tous;
    public static List<Piece> Tous => tous ?? (tous = new List<Piece> {
      P("pc", "Menu du PC", "goutte", null, barre: true, garde: true), P("fenetre", "Fenêtre active", "fenetres", null, barre: true), P("heure", "Date et heure", "agenda", null, barre: true), P("batterie", "Batterie", "eclair", null, barre: true), P("icones", "Petites icônes", "chevron", () => Programme.OuvrirFleche(null), barre: true), P("centre", "Centre de contrôle", "centre", Programme.OuvrirCentre, barre: true),
      P("reseau", "Réseau", "wifi", () => Programme.OuvrirReseau(null), () => { var r = Centre.TypeReseau(); return r == "wifi" ? "Wi-Fi" : r == "cable" ? "Câble" : "Hors ligne"; }, () => Centre.TypeReseau() != "coupe", icone: Centre.TypeReseau),
      P("loupe", "Rechercher", "loupe", Programme.OuvrirRecherche, () => "Applis, fichiers"), P("applis", "Applications", "grille", Programme.OuvrirLanceur, () => "Toutes"), P("bluetooth", "Bluetooth", "bluetooth", () => Programme.OuvrirReseau(null), () => PanneauReseau.bleuOui == false ? "Éteint" : "Appareils", () => PanneauReseau.bleuOui == true),
      P("sombre", "Mode sombre", "lune", null, () => Reglage.Sombre ? "Activé" : "Désactivé", () => Reglage.Sombre, basculer: () => { Programme.Sombre(!Reglage.Sombre); return Task.CompletedTask; }),
      P("Captures", "Capture", "capture", async () => { await Task.Delay(200); if (Fonctions.Active("Captures")) Captures.Viser(); else Natif.Touches(0x5B, 0x10, 0x53); }, () => "Photo, texte, vidéo"), P("projeter", "Projeter", "ecran", () => Natif.Touches(0x5B, 0x50), () => "Autre écran"), P("fenetres", "Toutes les fenêtres", "fenetres", () => Natif.Touches(0x5B, 0x09), () => "Tout voir"), P("bureau", "Montrer le bureau", "dock", () => Natif.Touches(0x5B, 0x44), () => "Tout réduire"),
      P("eveil", "Rester éveillé", "tasse", null, () => Eveil.Actif ? "Veille empêchée" : "Désactivé", () => Eveil.Actif, basculer: () => { Eveil.Mettre(!Eveil.Actif); return Task.CompletedTask; }),
      P("devant", "Toujours devant", "epingle", null, () => Fenetre ? Court(Fenetres.NomActif, 15) : "Aucune fenêtre", () => Fenetre && Fenetres.Devant(Fenetres.Active), basculer: () => { Fenetres.Epingler(Fenetres.Active); return Task.CompletedTask; }),
      P("Recopie", "Recopie", "recopie", null, () => AirPlay.Actif ? "Visible : " + Court(AirPlay.Nom, 9) : "Désactivé", () => AirPlay.Actif, basculer: async () => { if (AirPlay.Actif) AirPlay.Arreter(); else if (AirPlay.Chemin() == null || !await AirPlay.Demarrer()) Programme.OuvrirPrincipal("Recopie"); }),
      P("Envoi", "Envoi", "envoi", () => Fonctions.Ouvrir("Envoi"), () => "Téléphone et PC"), P("Agenda", "Agenda", "agenda", () => Fonctions.Ouvrir("Agenda", "Calendrier"), () => Memo.Prochain(DateTime.Now.AddMinutes(-5), 12) is (Moment, DateTime) v ? v.t.ToString("H:mm") + " " + Court(v.m.Titre, 11) : "Rien de prévu"), P("Apercu", "Aperçu", "signer", () => Fonctions.Ouvrir("Apercu"), () => "PDF et images"), P("Sauvegarde", "Sauvegarde", "sauvegarde", () => Fonctions.Ouvrir("Sauvegarde")), P("Piles", "Piles", "piles", () => Fonctions.Ouvrir("Piles"), () => "Ranger le bureau"),
      P("Taches", "Tâches", "taches", Taches.Ouvrir, () => "Ce qui ralentit"), P("Magasin", "Magasin", "magasin", () => Fonctions.Ouvrir("Magasin"), () => "Trouver une appli"), P("Concentration", "Concentration", "concentration", () => Fonctions.Ouvrir("Concentration"), () => Calme.E.Actif ?? "Désactivée", () => Calme.E.Actif != null), P("Raccourcis", "Raccourcis", "raccourcis", () => Fonctions.Ouvrir("Raccourcis")), P("Fichiers", "Fichiers", "dossier", () => Programme.OuvrirFichiers(null, true)), P("Navigateur", "Navigateur", "monde", () => Programme.OuvrirNavigateur()), P("Meteo", "Météo", "eclaircie", () => Programme.OuvrirMeteo(), () => Config.I.LaVille?.Nom ?? "Choisir la ville"),
      P("Parametres", "Paramètres", "reglages", () => Programme.OuvrirParametres(), () => "Tout Windows"), P("Entretien", "Entretien", "sante", () => Programme.OuvrirPrincipal("Problèmes"), () => "Réparer, alléger"), P("verrou", "Verrouiller", "cle", () => Natif.LockWorkStation(), () => "Mot de passe au retour"),
    });
    public static Piece ParId(string id) => Tous.FirstOrDefault(p => p.Id == id);
    public static void Activer(Piece p) { if (p.Basculer != null) _ = p.Basculer(); else p.Lancer?.Invoke(); }

    // ---- Les noms dans le Dock ----
    public static string DockId(string id) => id == "Fichiers" ? ":fichiers" : id == "Navigateur" ? ":navigateur" : id == "applis" ? ":applis" : ":b:" + id;
    public static Piece ParDock(string d) => d == ":fichiers" ? ParId("Fichiers") : d == ":navigateur" ? ParId("Navigateur") : d == ":applis" ? ParId("applis") : d.StartsWith(":b:") ? ParId(d.Substring(3)) : null;

    // ---- Les endroits ----
    public static readonly (string id, string nom, string aide)[] Zones = { ("gauche", "Barre du haut, à gauche", ""), ("milieu", "Barre du haut, au milieu", ""), ("droite", "Barre du haut, à droite", ""), ("centre", "Centre de contrôle", ""), ("dock", "Dock", "Tes applis épinglées restent autour : leur ordre se change dans le Dock, en les glissant.") };
    static readonly Dictionary<string, string> Depart = new Dictionary<string, string> { ["gauche"] = "pc,fenetre", ["milieu"] = "", ["droite"] = "eveil,icones,batterie,reseau,loupe,centre,Agenda,heure", ["centre"] = "reseau,bluetooth,sombre,Captures,projeter,fenetres,eveil,devant,Recopie,Envoi,Fichiers,Meteo" };
    public static List<string> De(string zone) {
      if (zone == "dock") return (Config.I.Dock ?? new List<string>()).Select(ParDock).Where(p => p != null).Select(p => p.Id).ToList();
      var t = Config.I.Boutons != null && Config.I.Boutons.TryGetValue(zone, out var v) && v != null ? v : Depart[zone]; var l = t.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Where(x => ParId(x) != null).Distinct().ToList();
      if (zone == "gauche" && !l.Contains("pc") && !De("milieu").Contains("pc") && !De("droite").Contains("pc")) l.Insert(0, "pc"); return l;
    }
    static bool Barre(string zone) => zone == "gauche" || zone == "milieu" || zone == "droite";
    public static bool Accepte(string zone, Piece p) => p != null && (Barre(zone) || !p.BarreSeule) && (zone != "dock" || Config.I.Dock != null);
    /// <summary>Pose un bouton dans un endroit, au rang voulu. Dans la barre, il n'existe qu'une fois.</summary>
    public static bool Poser(string id, string zone, int rang = -1, string dou = null) {
      var p = ParId(id); if (!Accepte(zone, p)) return false; var l = De(zone); int av = l.IndexOf(id); if (av >= 0) { l.RemoveAt(av); if (rang > av) rang--; } l.Insert(rang < 0 || rang > l.Count ? l.Count : rang, id); Noter(zone, l);
      if (Barre(zone)) foreach (var z in new[] { "gauche", "milieu", "droite" }) if (z != zone && De(z).Contains(id)) Noter(z, De(z).Where(x => x != id).ToList()); if (dou != null && dou != zone && !p.Garde && De(dou).Contains(id)) Noter(dou, De(dou).Where(x => x != id).ToList()); Appliquer(); return true;
    }
    public static void Retirer(string id, string zone) { if (ParId(id)?.Garde != false) return; Noter(zone, De(zone).Where(x => x != id).ToList()); Appliquer(); }
    static void Noter(string zone, List<string> l) {
      var c = Config.I; if (zone != "dock") { (c.Boutons = c.Boutons ?? new Dictionary<string, string>())[zone] = string.Join(",", l); return; }
      var d = c.Dock; var places = d.Select((x, i) => (x, i)).Where(x => ParDock(x.x) != null).Select(x => x.i).ToList(); var neuf = new List<string>(); int k = 0; for (int i = 0; i < d.Count; i++) if (places.Contains(i)) { if (k < l.Count) neuf.Add(DockId(l[k++])); } else neuf.Add(d[i]); while (k < l.Count) neuf.Add(DockId(l[k++])); c.Dock = neuf;       // les autres applis gardent leur rang
    }
    public static void Remettre() { Config.I.Boutons = null; Appliquer(); }
    static void Appliquer() { Config.I.Ecrire(); Programme.ChaqueDock(d => d.Relire()); Programme.RangerBarre(); }

    // ---- La page ----
    public static void Page(StackPanel s, Action refaire) {
      var x = UI.Texte("Glisse un bouton d'un endroit à l'autre, ou clique dessus pour choisir. Le changement est immédiat." + (Config.I.BureauActif ? "" : " Tu le verras quand le bureau Limpide sera activé."), 13.5, "Gris"); x.Margin = new Thickness(0, -6, 0, 10); x.LineHeight = 20; s.Children.Add(x); var poses = new HashSet<string>();
      foreach (var z in Zones) { if (z.id == "dock" && Config.I.Dock == null) continue; var l = De(z.id).Select(ParId).Where(p => p.Presente).ToList(); foreach (var p in l) poses.Add(p.Id); s.Children.Add(Atelier.Rubrique(z.nom, 16)); s.Children.Add(Bande(z.id, l, refaire, "Rien ici. Dépose un bouton.")); if (z.aide != "") { var a = UI.Texte(z.aide, 12, "Gris"); a.Margin = new Thickness(4, 6, 4, 0); s.Children.Add(a); } }
      s.Children.Add(Atelier.Rubrique("Pas affichés", 16)); s.Children.Add(Bande(null, Tous.Where(p => p.Presente && !poses.Contains(p.Id)).ToList(), refaire, "Tout est affiché. Dépose un bouton ici pour le retirer."));
      var b = UI.Bouton("Remettre comme au début", () => { Remettre(); refaire(); }, "Second"); b.HorizontalAlignment = HorizontalAlignment.Left; b.Margin = new Thickness(0, 20, 0, 0); s.Children.Add(b);
    }
    static UIElement Bande(string zone, List<Piece> l, Action refaire, string vide) {
      var w = new WrapPanel(); var fond = new Rainure { Padding = new Thickness(7, 7, 2, 2), MinHeight = 50, Child = w, AllowDrop = true }.Arrondir(8); fond.SetResourceReference(Border.BackgroundProperty, "Champ"); if (l.Count == 0) { var t = UI.Texte(vide, 12.5, "Gris"); t.Margin = new Thickness(6, 8, 0, 8); w.Children.Add(t); }
      foreach (var p in l) {
        var c = new StackPanel { Orientation = Orientation.Horizontal }; c.Children.Add(UI.Icone(p.Dessin, 16, "Herite")); var n = UI.Texte(p.Nom, 12.5, "Herite"); n.Margin = new Thickness(7, 0, 0, 0); c.Children.Add(n); Button b = null; b = UI.Bouton(c, () => Menu(b, p, zone, refaire), "Touche"); b.Height = 34; b.Padding = new Thickness(9, 0, 11, 0); b.Margin = new Thickness(0, 0, 5, 5); System.Windows.Automation.AutomationProperties.SetName(b, p.Nom); System.Windows.Automation.AutomationProperties.SetHelpText(b, zone == null ? "Pas affiché" : Zones.First(q => q.id == zone).nom); w.Children.Add(b);
        Point? d = null; b.PreviewMouseLeftButtonDown += (s, e) => d = e.GetPosition(w); b.PreviewMouseLeftButtonUp += (s, e) => d = null; b.PreviewMouseMove += (s, e) => { if (d == null || e.LeftButton != MouseButtonState.Pressed || (e.GetPosition(w) - d.Value).Length < 6) return; d = null; b.Opacity = .4; try { DragDrop.DoDragDrop(b, new DataObject("Limpide.Bouton", (zone ?? "") + "|" + p.Id), DragDropEffects.Move); } finally { b.Opacity = 1; if (b.IsMouseCaptured) b.ReleaseMouseCapture(); } };
      }
      (string dou, string id)? Tenu(DragEventArgs e) { var q = (e.Data.GetData("Limpide.Bouton") as string)?.Split('|'); return q == null || q.Length != 2 ? ((string, string)?)null : (q[0] == "" ? null : q[0], q[1]); }
      bool Peut(DragEventArgs e) => Tenu(e) is (string, string) t && (zone == null ? t.Item1 != null && ParId(t.Item2)?.Garde == false : Accepte(zone, ParId(t.Item2)));
      fond.DragOver += (s, e) => { e.Effects = Peut(e) ? DragDropEffects.Move : DragDropEffects.None; e.Handled = true; };
      fond.Drop += (s, e) => { e.Handled = true; if (!Peut(e)) return; var t = Tenu(e).Value; if (zone == null) Retirer(t.id, t.dou); else { int r = 0; var pt = e.GetPosition(w); foreach (FrameworkElement f in w.Children) { var o = f.TranslatePoint(new Point(), w); if (pt.Y < o.Y || pt.Y < o.Y + f.ActualHeight + 5 && pt.X < o.X + f.ActualWidth / 2) break; r++; } Poser(t.id, zone, l.Count == 0 ? -1 : r < l.Count ? De(zone).IndexOf(l[r].Id) : -1, t.dou); } w.Dispatcher.BeginInvoke(refaire); };
      return fond;
    }
    static void Menu(Button b, Piece p, string zone, Action refaire) {
      var m = new ContextMenu(); void A(string t, Action a, bool coche = false, bool actif = true) { var e = UI.Entree(t, () => { a(); refaire(); }, null, actif); e.IsChecked = coche; m.Items.Add(e); }
      foreach (var z in Zones) if (Accepte(z.id, p)) { bool la = De(z.id).Contains(p.Id); A(z.nom, () => { if (!la) Poser(p.Id, z.id); else if (!p.Garde) Retirer(p.Id, z.id); }, la, !(la && p.Garde)); }
      if (zone != null) { int r = De(zone).IndexOf(p.Id); m.Items.Add(new Separator()); A("Plus à gauche", () => Poser(p.Id, zone, r - 1), false, r > 0); A("Plus à droite", () => Poser(p.Id, zone, r + 2), false, r < De(zone).Count - 1); if (!p.Garde) A("Retirer d'ici", () => Retirer(p.Id, zone)); }
      m.PlacementTarget = b; m.Placement = PlacementMode.Bottom; m.IsOpen = true;
    }
  }
}
