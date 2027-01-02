using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace Limpide {
  /// <summary>Couleurs, icônes et petites briques d'interface.</summary>
  static class UI {
    public static readonly FontFamily Police = new FontFamily("Segoe UI Variable Text, Segoe UI, Inter");
    public static readonly FontFamily Titres = new FontFamily("Segoe UI Variable Display, Segoe UI, Inter");

    // ---- Icônes au trait, sur une grille de 24 ----
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)] struct MINMAX { public int a, b, l, h, x, y, c, d, ml, mh; }
    /// <summary>Une fenêtre sans cadre, agrandie, couvrirait aussi la barre et le Dock : on la garde dans la place libre de son écran.</summary>
    public static void Borner(Window w) => w.SourceInitialized += (s, e) => System.Windows.Interop.HwndSource.FromHwnd(Poignee(w)).AddHook((IntPtr h, int m, IntPtr wp, IntPtr lp, ref bool fait) => {
      if (m != 0x24) return IntPtr.Zero; var i = new Natif.MONITORINFO { cbSize = System.Runtime.InteropServices.Marshal.SizeOf(typeof(Natif.MONITORINFO)) }; if (!Natif.GetMonitorInfo(Natif.MonitorFromWindow(h, 2), ref i)) return IntPtr.Zero; int b = (int)Math.Round(7 * VisualTreeHelper.GetDpi(w).DpiScaleX);
      var z = (MINMAX)System.Runtime.InteropServices.Marshal.PtrToStructure(lp, typeof(MINMAX)); z.x = i.rcWork.Left - i.rcMonitor.Left - b; z.y = i.rcWork.Top - i.rcMonitor.Top - b; z.l = i.rcWork.Right - i.rcWork.Left + 2 * b; z.h = i.rcWork.Bottom - i.rcWork.Top + 2 * b; z.ml = Math.Max(z.ml, z.l); z.mh = Math.Max(z.mh, z.h); System.Runtime.InteropServices.Marshal.StructureToPtr(z, lp, false); return IntPtr.Zero;
    });
    public static Geometry Trace(string nom) => Geometry.Parse(Traces[nom]);
    static readonly Dictionary<string, string> Traces = new Dictionary<string, string> {
      ["magasin"] = "M5,8.5 H19 L18,20.5 H6 Z M8.5,11 V7.5 A3.5,3.5 0 0 1 15.5,7.5 V11",
      ["terminal"] = "M4,5.5 H20 V18.5 H4 Z M7.5,9.5 L10.5,12 L7.5,14.5 M12.5,15 H16.5",
      ["camera"] = "M4,8 H7.5 L9,5.5 H15 L16.5,8 H20 V18.5 H4 Z M12,9.8 A3.2,3.2 0 1 0 12.01,9.8 Z",
      ["horloge"] = "M12,4 A8,8 0 1 0 12.01,4 Z M12,8 V12 L15,14",
      ["micro"] = "M9.5,6.5 A2.5,2.5 0 0 1 14.5,6.5 V11 A2.5,2.5 0 0 1 9.5,11 Z M6.5,11 A5.5,5.5 0 0 0 17.5,11 M12,16.5 V20",
      ["musique"] = "M9,17.5 V6 L18,4.5 V16 M6.8,15.3 A2.2,2.2 0 1 0 6.81,15.3 Z M15.8,13.8 A2.2,2.2 0 1 0 15.81,13.8 Z",
      ["film"] = "M4,5.5 H20 V18.5 H4 Z M10,9 L15,12 L10,15 Z",
      ["courrier"] = "M4,6.5 H20 V17.5 H4 Z M4.5,7 L12,13 L19.5,7",
      ["manette"] = "M7.5,8 H16.5 C20,8 21,17 18.5,17.5 C16.5,17.8 16,14.5 14.5,14.5 H9.5 C8,14.5 7.5,17.8 5.5,17.5 C3,17 4,8 7.5,8 Z M8.5,10 V12.5 M7.25,11.25 H9.75 M15.5,11.2 H15.6",
      ["note"] = "M6,4 H18 V20 H6 Z M9,8 H15 M9,11.5 H15 M9,15 H12.5",
      ["pinceau"] = "M19.5,4.5 L10.5,12.5 L12.5,14.5 L20,5 Z M9.5,13.5 C6.5,13.5 7.5,17.5 4.5,18.5 C8,20.5 12,19 11.5,15.5 Z",
      ["loupe"] = "M10.5,4 A6.5,6.5 0 1 1 10.49,4 M15.5,15.5 L20.5,20.5",
      ["chevron"] = "M6,9.5 L12,15.5 L18,9.5",
      ["centre"] = "M7.5,4 L16.5,4 A3.5,3.5 0 0 1 16.5,11 L7.5,11 A3.5,3.5 0 0 1 7.5,4 M7.5,13 L16.5,13 A3.5,3.5 0 0 1 16.5,20 L7.5,20 A3.5,3.5 0 0 1 7.5,13 M7.5,7.5 L7.6,7.5 M16.5,16.5 L16.6,16.5",
      ["wifi"] = "M3,9.5 A13,13 0 0 1 21,9.5 M6.2,13 A8.3,8.3 0 0 1 17.8,13 M9.3,16.3 A4,4 0 0 1 14.7,16.3 M12,19.4 L12.1,19.4",
      ["cable"] = "M9,3 L9,8 M15,3 L15,8 M6.5,8 L17.5,8 L17.5,11.5 A5.5,5.5 0 0 1 6.5,11.5 Z M12,17 L12,21",
      ["coupe"] = "M3,9.5 A13,13 0 0 1 21,9.5 M6.2,13 A8.3,8.3 0 0 1 17.8,13 M12,19.4 L12.1,19.4 M4,3.5 L20,20.5",
      ["bluetooth"] = "M7,7.5 L17,16.5 L12,21 L12,3 L17,7.5 L7,16.5",
      ["lune"] = "M20,14.2 A8.3,8.3 0 1 1 9.8,4 A6.6,6.6 0 0 0 20,14.2 Z",
      ["soleil"] = "M12,8 A4,4 0 1 1 11.99,8 M12,2.5 L12,4.5 M12,19.5 L12,21.5 M2.5,12 L4.5,12 M19.5,12 L21.5,12 M5.3,5.3 L6.7,6.7 M17.3,17.3 L18.7,18.7 M5.3,18.7 L6.7,17.3 M17.3,6.7 L18.7,5.3",
      ["son"] = "M4,9.5 L7.5,9.5 L12,5.5 L12,18.5 L7.5,14.5 L4,14.5 Z M15.5,9 A4.5,4.5 0 0 1 15.5,15 M18,6.5 A8,8 0 0 1 18,17.5",
      ["capture"] = "M4,8 L4,4 L8,4 M16,4 L20,4 L20,8 M20,16 L20,20 L16,20 M8,20 L4,20 L4,16 M12,9 A3,3 0 1 1 11.99,9",
      ["ecran"] = "M4,5 L20,5 L20,16 L4,16 Z M9,20 L15,20 M12,16 L12,20",
      ["fenetres"] = "M3.5,5 L13.5,5 L13.5,12.5 L3.5,12.5 Z M16.5,9 L20.5,9 L20.5,19 L8,19 L8,15.5",
      ["haut"] = "M6,14.5 L12,8.5 L18,14.5",
      ["imprimante"] = "M7,8.5 L7,3.5 L17,3.5 L17,8.5 M7,17 L4,17 L4,8.5 L20,8.5 L20,17 L17,17 M7,13.5 L17,13.5 L17,20.5 L7,20.5 Z",
      ["acces"] = "M12,3 A1.7,1.7 0 1 1 11.99,3 Z M4.5,8.5 L12,10 L19.5,8.5 M12,10 L12,14.5 L8.5,21 M12,14.5 L15.5,21",
      ["accueil"] = "M4,11 L12,4 L20,11 M6,9.5 L6,19.5 L18,19.5 L18,9.5",
      ["dock"] = "M4,5 L20,5 L20,19 L4,19 Z M7.5,15.5 L16.5,15.5",
      ["balai"] = "M12,3 L13.8,9.2 L20,11 L13.8,12.8 L12,19 L10.2,12.8 L4,11 L10.2,9.2 Z M19,17 L19,21 M17,19 L21,19",
      ["eclair"] = "M13.5,3 L5.5,13.5 L11.5,13.5 L10.5,21 L18.5,10.5 L12.5,10.5 Z",
      ["reglages"] = "M4,7 L13,7 M19,7 L20,7 M16,4.5 A2.5,2.5 0 1 1 15.99,4.5 M4,17 L5,17 M11,17 L20,17 M8,14.5 A2.5,2.5 0 1 1 7.99,14.5",
      ["retour"] = "M8.5,5 L4,9.5 L8.5,14 M4,9.5 L14.5,9.5 A5,5 0 0 1 14.5,19.5 L10,19.5",
      ["grille"] = "M5,5 L9.5,5 L9.5,9.5 L5,9.5 Z M14.5,5 L19,5 L19,9.5 L14.5,9.5 Z M5,14.5 L9.5,14.5 L9.5,19 L5,19 Z M14.5,14.5 L19,14.5 L19,19 L14.5,19 Z",
      ["corbeille"] = "M4.5,6.5 L19.5,6.5 M9,6.5 L9,4 L15,4 L15,6.5 M6.5,6.5 L7.5,20 L16.5,20 L17.5,6.5 M10.3,10 L10.6,16.5 M13.7,10 L13.4,16.5",
      ["calcul"] = "M6,3.5 L18,3.5 L18,20.5 L6,20.5 Z M9,7.5 L15,7.5 M9,12 L9.1,12 M12,12 L12.1,12 M15,12 L15.1,12 M9,16.5 L9.1,16.5 M12,16.5 L12.1,16.5 M15,16.5 L15.1,16.5",
      ["web"] = "M12,3.5 A8.5,8.5 0 1 1 11.99,3.5 M3.5,12 L20.5,12 M12,3.5 C7.5,8 7.5,16 12,20.5 C16.5,16 16.5,8 12,3.5",
      ["fichier"] = "M6.5,3.5 L14,3.5 L18,7.5 L18,20.5 L6.5,20.5 Z M14,3.5 L14,7.5 L18,7.5",
      ["pause"] = "M6,6 L6,18 L13,12 Z M16,6.5 L16,17.5 M19.5,6.5 L19.5,17.5", ["suivant"] = "M6,6 L6,18 L15,12 Z M18,6 L18,18", ["precedent"] = "M18,6 L18,18 L9,12 Z M6,6 L6,18",
      ["palette"] = "M12,3.5 A8.5,8.5 0 1 0 12,20.5 C14,20.5 14.2,19 13.4,17.8 C12.6,16.4 13.4,14.8 15.2,14.8 L17.5,14.8 A3,3 0 0 0 20.5,11.8 C20.5,7 16.7,3.5 12,3.5 M7.6,12 L7.7,12 M9.6,8 L9.7,8 M14.4,8 L14.5,8",
      ["taches"] = "M4,20 L4,14 M9.3,20 L9.3,8 M14.7,20 L14.7,11 M20,20 L20,4",
      ["sante"] = "M3,12 L7.5,12 L10,5.5 L14,18.5 L16.5,12 L21,12",
      ["plume"] = "M20,4 C12,4 7,9 7,16 L7,17 L8,17 C15,17 20,12 20,4 Z M4,20 L13.5,10.5",
      ["bouclier"] = "M12,3 L19,5.8 L19,11.5 C19,16 16,19.3 12,21 C8,19.3 5,16 5,11.5 L5,5.8 Z M8.8,12 L11.2,14.4 L15.3,9.6",
      ["gauche"] = "M14.5,6 L8.5,12 L14.5,18", ["droite"] = "M9.5,6 L15.5,12 L9.5,18", ["bas"] = "M12,4 L12,15 M7.5,11 L12,15.5 L16.5,11 M5,19.5 L19,19.5",
      ["dossier"] = "M3.5,6 L9.5,6 L11.5,8.5 L20.5,8.5 L20.5,18.5 L3.5,18.5 Z M3.5,11.5 L20.5,11.5", ["image"] = "M4,5 L20,5 L20,19 L4,19 Z M4,16 L9,11 L13,15 L15.5,12.5 L20,17 M15.5,8.5 L15.6,8.5", ["film"] = "M4,5.5 L20,5.5 L20,18.5 L4,18.5 Z M10,9 L10,15 L15,12 Z",
      ["eclaircie"] = "M8.5,3 L8.5,4.5 M3,8.5 L4.5,8.5 M4.6,4.6 L5.7,5.7 M12.4,4.6 L11.3,5.7 M5.6,11.2 A3.6,3.6 0 1 1 11.6,6.9 M9,20 A3.5,3.5 0 0 1 9,13 A4.8,4.8 0 0 1 18,12.5 A3.8,3.8 0 0 1 17.6,20 Z",
      ["pluie"] = "M7,14 A4,4 0 0 1 7,6.5 A5.5,5.5 0 0 1 17.5,6 A4,4 0 0 1 17,14 Z M8.5,17 L7.5,20 M12.5,17 L11.5,20 M16.5,17 L15.5,20", ["neige"] = "M7,14 A4,4 0 0 1 7,6.5 A5.5,5.5 0 0 1 17.5,6 A4,4 0 0 1 17,14 Z M8,17.5 L8.1,17.5 M12,17.5 L12.1,17.5 M16,17.5 L16.1,17.5 M10,20.5 L10.1,20.5 M14,20.5 L14.1,20.5",
      ["orage"] = "M7,14 A4,4 0 0 1 7,6.5 A5.5,5.5 0 0 1 17.5,6 A4,4 0 0 1 17,14 M12.8,11.5 L10,16 L13.5,16 L11,20.5", ["brouillard"] = "M7,12.5 A3.8,3.8 0 0 1 7,5.5 A5.5,5.5 0 0 1 17.5,5.3 A3.7,3.7 0 0 1 17,12.5 Z M5,16 L19,16 M8,19.5 L16,19.5",
      ["navigateur"] = "M12,6.5 A5.5,5.5 0 1 1 11.99,6.5 Z M7,14.4 C3.6,16.3 2,18 2.6,18.9 C3.6,20.4 9.6,18 14.6,14.4 C19.6,10.8 22.4,6.6 21.4,5.1 C20.7,4.1 18.6,4.6 16,6.2",
      ["monde"] = "M12,3.5 A8.5,8.5 0 1 1 11.99,3.5 Z M3.5,12 L20.5,12 M12,3.5 C7.5,8 7.5,16 12,20.5 C16.5,16 16.5,8 12,3.5", ["plus"] = "M12,5.5 L12,18.5 M5.5,12 L18.5,12", ["croix"] = "M6.5,6.5 L17.5,17.5 M17.5,6.5 L6.5,17.5", ["points"] = "M5.5,12 L6.5,12 M11.5,12 L12.5,12 M17.5,12 L18.5,12",
      ["etoile"] = "M12,4 L14.4,9.3 L20,9.9 L15.8,13.8 L17,19.4 L12,16.5 L7,19.4 L8.2,13.8 L4,9.9 L9.6,9.3 Z",
      ["nuage"] = "M7,18 A4,4 0 0 1 7,10 A5.5,5.5 0 0 1 17.5,9.5 A4.3,4.3 0 0 1 17,18 Z", ["disque"] = "M4,7 L20,7 L20,17 L4,17 Z M7,13.8 L12,13.8 M16.5,13.8 L16.6,13.8", ["recopie"] = "M11,16.5 L4,16.5 L4,5 L20,5 L20,9 M14.5,12 L20.5,12 L20.5,20 L14.5,20 Z M7,20 L11,20",
      ["tasse"] = "M5,9 L16,9 L16,15 A4,4 0 0 1 12,19 L9,19 A4,4 0 0 1 5,15 Z M16,10.5 L17.5,10.5 A2.5,2.5 0 0 1 17.5,15.5 L16,15.5 M8.5,3.5 L8.5,6 M12.5,3.5 L12.5,6",
      ["epingle"] = "M9,3.5 L15,3.5 L14.5,9.5 L17.5,13.5 L6.5,13.5 L9.5,9.5 Z M12,13.5 L12,20.5",
      ["puce"] = "M7,7 L17,7 L17,17 L7,17 Z M10,10 L14,10 L14,14 L10,14 Z M9.5,3.5 L9.5,7 M14.5,3.5 L14.5,7 M9.5,17 L9.5,20.5 M14.5,17 L14.5,20.5 M3.5,9.5 L7,9.5 M3.5,14.5 L7,14.5 M17,9.5 L20.5,9.5 M17,14.5 L20.5,14.5",
      ["maj"] = "M19.5,12 A7.5,7.5 0 1 1 17,6.4 M17.5,2.8 L17.5,7 L13.3,7 M12,8.5 L12,15 M9.3,12.4 L12,15.1 L14.7,12.4",
      ["clavier"] = "M4,6.5 L20,6.5 A1.5,1.5 0 0 1 21.5,8 L21.5,16 A1.5,1.5 0 0 1 20,17.5 L4,17.5 A1.5,1.5 0 0 1 2.5,16 L2.5,8 A1.5,1.5 0 0 1 4,6.5 M6,10 L6.01,10 M9.5,10 L9.51,10 M13,10 L13.01,10 M16.5,10 L16.51,10 M8,14 L16,14",
      ["main"] = "M12,3.5 A5.5,5.5 0 0 1 17.5,9 L17.5,15 A5.5,5.5 0 0 1 6.5,15 L6.5,9 A5.5,5.5 0 0 1 12,3.5 M12,7 L12,10.5",
      ["cle"] = "M14.5,9.5 m-5,0 a5,5 0 1 0 10,0 a5,5 0 1 0 -10,0 M11,13 L4.5,19.5 M6.5,17.5 L8.5,19.5",
      ["onglets"] = "M4.5,8.5 L15.5,8.5 L15.5,19.5 L4.5,19.5 Z M8.5,8.5 L8.5,4.5 L19.5,4.5 L19.5,15.5 L15.5,15.5",
      ["langue"] = "M4,6 L13,6 M8.5,4 L8.5,6 M11,6 C10.5,10 7.5,13 4.5,14.5 M6.5,9 C7.5,11 9.5,12.8 11.5,13.8 M12,20 L16,10.5 L20,20 M13.4,16.8 L18.6,16.8",
      ["piece"] = "M5,9 L9,9 A2.2,2.2 0 1 1 13,9 L17,9 L17,13 A2.2,2.2 0 1 1 17,17 L17,20 L5,20 L5,16.5 A2.2,2.2 0 1 0 5,12.5 Z",
      ["livre"] = "M12,6.5 C10,5 7,4.6 4,5 L4,18 C7,17.6 10,18 12,19.5 C14,18 17,17.6 20,18 L20,5 C17,4.6 14,5 12,6.5 Z M12,6.5 L12,19.5",
      ["envoi"] = "M7,3 L17,3 L17,21 L7,21 Z M12,16 L12,8 M9,11 L12,8 L15,11",
      ["agenda"] = "M4,6 L20,6 L20,20 L4,20 Z M4,10.5 L20,10.5 M8.5,3.5 L8.5,7.5 M15.5,3.5 L15.5,7.5 M8.5,15 L11,17.2 L15.5,13",
      ["crayon"] = "M4,20 L5.2,15.5 L16,4.7 L19.3,8 L8.5,18.8 Z M13.8,6.9 L17.1,10.2",
      ["surligner"] = "M8,13 L15,4 L20,8 L13,17 Z M8,13 L7,17 L9,18.7 L13,17 M3.5,21 L14,21",
      ["fleche"] = "M5,19 L19,5 M10,5 L19,5 L19,14",
      ["cadre"] = "M4,6 L20,6 L20,18 L4,18 Z",
      ["texte"] = "M5,7 L5,4.5 L19,4.5 L19,7 M12,4.5 L12,19.5 M9,19.5 L15,19.5",
      ["cacher"] = "M4,7 L20,7 L20,17 L4,17 Z M4,13 L10,7 M6.5,17 L16.5,7 M13.5,17 L20,10.5",
      ["recadrer"] = "M7,2.5 L7,17 L21.5,17 M2.5,7 L17,7 L17,21.5",
      ["signer"] = "M3,16 C6,8 9,5 10,7 C11,9.5 6,17 8,17.5 C10,18 12,11.5 13.5,12 C15,12.5 12.5,17 14.5,17 C16.5,17 17,14.5 21,14.5 M3,21 L21,21",
      ["tourner"] = "M19,12 A7,7 0 1 1 15.5,6 M15.5,2.5 L15.5,6.2 L11.8,6.2",
      ["sauvegarde"] = "M4.5,12 A7.5,7.5 0 1 1 7,17.6 M4,8 L4.5,12.3 L8.5,11 M12,8 L12,12.5 L15,14.5",
      ["piles"] = "M5,13 L19,13 L19,20 L5,20 Z M6.5,10 L17.5,10 M8,7 L16,7 M9.5,4 L14.5,4",
      ["concentration"] = "M12,4 A8,8 0 1 1 11.99,4 M12,8.5 A3.5,3.5 0 1 1 11.99,8.5",
      ["raccourcis"] = "M5,4.5 L10,4.5 L10,9.5 L5,9.5 Z M14,14.5 L19,14.5 L19,19.5 L14,19.5 Z M10,7 L16.5,7 L16.5,14.5",
      ["pouvoir"] = "M12,3 L12,11 M7,5.8 A8,8 0 1 0 17,5.8",
      ["goutte"] = "M12,3 C15.5,7.5 18.5,10.8 18.5,14.5 A6.5,6.5 0 0 1 5.5,14.5 C5.5,10.8 8.5,7.5 12,3 Z",
    };

    public static bool Existe(string nom) => Traces.ContainsKey(nom);
    public static FrameworkElement Icone(string nom, double taille = 18, string couleur = "Texte", double trait = 1.7, bool plein = false) {
      var p = new Path { Data = Geometry.Parse(Traces[nom]), StrokeThickness = trait, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round };
      if (couleur == "Blanc") p.Stroke = Brushes.White; else if (couleur == "Herite") p.SetBinding(Shape.StrokeProperty, new System.Windows.Data.Binding { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(Control), 1), Path = new PropertyPath("Foreground") });
      else p.SetResourceReference(Shape.StrokeProperty, couleur);
      if (plein) p.SetBinding(Shape.FillProperty, new System.Windows.Data.Binding("Stroke") { Source = p });
      var c = new Canvas { Width = 24, Height = 24 };
      if (double.IsNaN(taille)) c.Children.Add(new Path { Data = p.Data, Stroke = Brushes.Black, Fill = plein ? Brushes.Black : null, StrokeThickness = trait, StrokeLineJoin = PenLineJoin.Round, Opacity = .22, RenderTransform = new TranslateTransform(.5, 1.2) });
      c.Children.Add(p);
      return new Viewbox { Width = taille, Height = taille, Child = c };
    }

    /// <summary>Le logo : gris au repos, et sa couleur par-dessus, allumée au survol.</summary>
    public static FrameworkElement Logo(out FrameworkElement eclat, double taille = double.NaN, string couleur = "Goutte", string repos = "GoutteGrise") {
      eclat = Icone("goutte", taille, couleur, 1, true); eclat.Opacity = 0;
      return new Grid { Children = { Icone("goutte", taille, repos, 1, true), eclat } };
    }
    public static void Eclairer(UIElement e, bool oui, double repos = 0) => Animer(e, UIElement.OpacityProperty, oui ? 1 : repos, !SystemParameters.ClientAreaAnimation ? 0 : oui ? 110 : 300);

    public static Border Arrondir(this Border b, int coin) { b.SetResourceReference(Border.CornerRadiusProperty, "Coin" + coin); return b; }

    public static TextBlock Texte(string t, double taille = 13, string couleur = "Texte", bool gras = false) {
      var b = new TextBlock { Text = t, FontSize = taille, FontWeight = gras ? FontWeights.SemiBold : FontWeights.Normal, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
      if (couleur != "Herite") b.SetResourceReference(TextBlock.ForegroundProperty, couleur);
      return b;
    }
    public static Button Bouton(object contenu, Action clic, string style = "Plat") {
      var b = new Button { Content = contenu, FontFamily = Police, FontSize = 13 };
      b.SetResourceReference(FrameworkElement.StyleProperty, style);
      if (style == "Touche" || style == "Second") b.Resources.MergedDictionaries.Add(Theme.SurTouche);
      b.Click += (s, e) => clic();
      return b;
    }
    public static CheckBox Inter(bool oui, Action<bool> change, string nom) {
      var c = new CheckBox { IsChecked = oui, VerticalAlignment = VerticalAlignment.Center };
      c.SetResourceReference(FrameworkElement.StyleProperty, "Inter");
      System.Windows.Automation.AutomationProperties.SetName(c, nom);
      // Checked plutôt que Click : les lecteurs d'écran basculent sans cliquer.
      c.Checked += (s, e) => { if (!fixe) change(true); }; c.Unchecked += (s, e) => { if (!fixe) change(false); };
      return c;
    }
    static bool fixe;
    /// <summary>Remet un interrupteur sur l'état réel, sans déclencher son action.</summary>
    public static void Fixer(CheckBox c, bool oui) { fixe = true; try { c.IsChecked = oui; } finally { fixe = false; } }
    public static Slider Curseur(double min, double max, double v, Action<double> change, string nom) {
      var s = new Slider { Minimum = min, Maximum = max, Value = v, SmallChange = (max - min) / 20, LargeChange = (max - min) / 10 };
      s.SetResourceReference(FrameworkElement.StyleProperty, "Curseur");
      System.Windows.Automation.AutomationProperties.SetName(s, nom);
      s.ValueChanged += (o, e) => change(e.NewValue);
      return s;
    }
    public static Border Carte(UIElement contenu, double marge = 16) {
      var b = new Plaque { Padding = new Thickness(marge), Child = contenu, BorderThickness = new Thickness(1) }.Arrondir(10);
      b.SetResourceReference(Border.BackgroundProperty, "Carte"); b.SetResourceReference(Border.BorderBrushProperty, "Bord");
      return b;
    }
    /// <summary>Ligne : image, titre et détail à gauche, commande à droite.</summary>
    public static Grid Ligne(UIElement image, string titre, string detail, UIElement droite) {
      var g = new Grid { MinHeight = 44 };
      g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
      if (image != null) { if (image is FrameworkElement f) f.Margin = new Thickness(0, 0, 12, 0); g.Children.Add(image); }
      var s = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 4, 18, 4) };
      s.Children.Add(Texte(titre, 14));
      if (!string.IsNullOrEmpty(detail)) { var d = Texte(detail, 12.5, "Gris"); d.Margin = new Thickness(0, 3, 0, 0); d.LineHeight = 17; s.Children.Add(d); }
      Grid.SetColumn(s, 1); g.Children.Add(s);
      if (droite != null) { Grid.SetColumn(droite, 2); if (droite is FrameworkElement f) f.VerticalAlignment = VerticalAlignment.Center; g.Children.Add(droite); }
      return g;
    }
    /// <summary>Lignes groupées dans une carte, séparées par un trait.</summary>
    public static Border Groupe(IEnumerable<UIElement> lignes) {
      var s = new StackPanel(); bool premier = true;
      foreach (var l in lignes) {
        if (!premier) { var t = new Border { Height = 1, Margin = new Thickness(0, 6, 0, 6), Opacity = .7 }; t.SetResourceReference(Border.BackgroundProperty, "Bord"); s.Children.Add(t); }
        s.Children.Add(l); premier = false;
      }
      var c = Carte(s, 0); c.Padding = new Thickness(18, 10, 16, 10); return c;
    }
    /// <summary>Un choix parmi quelques-uns : des touches rangées dans une même rainure, une seule relevée.</summary>
    public static Border Choix(IEnumerable<(string nom, string dit, bool ici, Action clic)> l, double haut = 34) {
      var p = new WrapPanel(); foreach (var x in l) { var b = Bouton(x.dit, x.clic, x.ici ? "Principal" : "Nav"); b.Height = haut; b.Padding = new Thickness(14, 0, 14, 0); b.FontWeight = x.ici ? FontWeights.SemiBold : FontWeights.Normal; System.Windows.Automation.AutomationProperties.SetName(b, x.nom); p.Children.Add(b); }
      var c = new Rainure { Child = p, Padding = new Thickness(3), HorizontalAlignment = HorizontalAlignment.Left }.Arrondir(10); c.SetResourceReference(Border.BackgroundProperty, "Creux"); return c;
    }

    public static void Animer(UIElement e, DependencyProperty p, double vers, int ms, Action fin = null) {
      var a = new DoubleAnimation(vers, TimeSpan.FromMilliseconds(ms)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
      if (fin != null) a.Completed += (s, x) => fin();
      e.BeginAnimation(p, a);
    }

    public static MenuItem Entree(string t, Action a, string touche = null, bool actif = true) { var m = new MenuItem { Header = new TextBlock { Text = t, MaxWidth = 340, TextTrimming = TextTrimming.CharacterEllipsis }, InputGestureText = touche ?? "", IsEnabled = actif }; m.Click += (s, e) => a(); return m; }

    /// <summary>Un clic ailleurs la fait partir. Un instant après seulement : se cacher pendant que Windows livre encore ce clic le fait perdre au bouton visé.</summary>
    public static void Ailleurs(Window f, Action a) => f.Deactivated += (s, e) => f.Dispatcher.BeginInvoke(new Action(() => { if (!f.IsActive) a(); }));

    /// <summary>Fenêtre sans cadre, transparente, absente d'Alt+Tab. inerte : elle ne prend jamais le focus au clic.</summary>
    public static Window Calque(bool inerte, bool opaque = false) {
      var w = new Window { WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, AllowsTransparency = !opaque, Background = Brushes.Transparent, ShowInTaskbar = false, Topmost = true, ShowActivated = !inerte, FontFamily = Police, FontSize = 13, UseLayoutRounding = true, Left = -4000, Top = -4000, Width = 10, Height = 10 }; w.SetValue(Touche.VerreProperty, !Config.I.Relief);
      w.SourceInitialized += (s, e) => { var h = Poignee(w); Natif.SetWindowLong(h, -20, Natif.GetWindowLong(h, -20) | 0x80 | (inerte ? 0x08000000 : 0)); };
      return w;
    }
    /// <summary>Passe tout le bureau du verre aux touches de clavier, sans rien rouvrir.</summary>
    public static void Habiller() { foreach (Window w in Application.Current.Windows) if (w.AllowsTransparency) w.SetValue(Touche.VerreProperty, !Config.I.Relief); Programme.ChaqueDock(d => d.Placer()); }
    /// <summary>L'ombre d'un panneau : dessinée autour pour le verre, qu'une ombre dessous salirait.</summary>
    public static Plaque Porter(this Plaque p) { if (Config.I.Relief) { p.Ombre = 0; p.Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 18, ShadowDepth = 4, Direction = 270, Opacity = .3 }; } else { p.Ombre = 9; p.Epais = true; } return p; }
    /// <summary>Coins arrondis. Windows 11 les fait lui-même, bien lisses ; avant lui, ou sans carte graphique, on découpe la fenêtre.</summary>
    public static void Coins(Window w) {
      bool seul = Reglage.Windows11 && RenderCapability.Tier >> 16 > 0; int dl = 0, dh = 0;
      void Couper() {
        var h = Poignee(w); if (h == IntPtr.Zero || w.WindowState == WindowState.Minimized) return; if (w.WindowState == WindowState.Maximized) { if (dl != -1) Natif.SetWindowRgn(h, IntPtr.Zero, true); dl = -1; return; }
        Natif.GetWindowRect(h, out var r); int x = r.Right - r.Left, y = r.Bottom - r.Top; if (x == dl && y == dh) return; dl = x; dh = y; int c = (int)Math.Round(20 * VisualTreeHelper.GetDpi(w).DpiScaleX); Natif.SetWindowRgn(h, Natif.CreateRoundRectRgn(0, 0, x + 1, y + 1, c, c), true);       // Windows garde la découpe, il la libère lui-même
      }
      w.SourceInitialized += (s, e) => { if (seul) { int v = 2; try { Natif.DwmSetWindowAttribute(Poignee(w), 33, ref v, 4); } catch { } } else Couper(); };
      if (!seul) { w.SizeChanged += (s, e) => Couper(); w.StateChanged += (s, e) => w.Dispatcher.BeginInvoke(new Action(Couper)); w.ContentRendered += (s, e) => { dl = 0; Couper(); }; }
    }
    public static IntPtr Poignee(Window w) => new WindowInteropHelper(w).Handle;

    /// <summary>Place une fenêtre en coordonnées de l'écran principal (unités à 100 %).</summary>
    public static void Placer(Window w, double x, double y, double l, double h) {
      Placer(w, Moniteurs.Principal, x, y, l, h);
    }
    /// <summary>Pareil, sur l'écran donné. On y va d'abord : changer d'écran peut changer d'échelle, et Windows retaille alors la fenêtre.</summary>
    public static void Placer(Window w, Moniteur m, double x, double y, double l, double h) {
      var e = m.R; var k = m.K; var p = Poignee(w); if (Natif.MonitorFromWindow(p, 2) != m.M) Natif.SetWindowPos(p, IntPtr.Zero, e.Left + (int)Math.Round(x * k), e.Top + (int)Math.Round(y * k), 10, 10, 0x14);
      w.Width = l; w.Height = h;
      Natif.SetWindowPos(Poignee(w), IntPtr.Zero, e.Left + (int)Math.Round(x * k), e.Top + (int)Math.Round(y * k), (int)Math.Round(l * k), (int)Math.Round(h * k), 0x14);
    }
    public static Size Ecran() { var e = Natif.EcranPrincipal(out var k); return new Size(e.L / k, e.H / k); }
  }
}
