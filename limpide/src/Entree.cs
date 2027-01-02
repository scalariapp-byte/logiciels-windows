using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Limpide {
  /// <summary>
  /// Le tout premier code exécuté. Le gardien (le petit Limpide invisible qui rend la barre des tâches après un plantage) ne va pas plus loin :
  /// il ne charge ni l'interface ni les réglages tant qu'il n'a rien à réparer, et reste donc minuscule.
  /// </summary>
  static class Entree {
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint a, bool b, uint pid);
    [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr h, uint ms);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
    [DllImport("kernel32.dll")] static extern bool SetProcessWorkingSetSize(IntPtr p, IntPtr min, IntPtr max);

    [STAThread]
    static int Main(string[] a) {
      if (a.Length > 1 && a[0] == "--gardien") {
        if (a.Length > 3) Taches.Garder(a[2] == "oui", a[3]); var h = OpenProcess(0x100000, false, uint.Parse(a[1])); if (h != IntPtr.Zero) { SetProcessWorkingSetSize(GetCurrentProcess(), (IntPtr)(-1), (IntPtr)(-1)); WaitForSingleObject(h, 0xFFFFFFFF); CloseHandle(h); }
        Reparer(); if (a.Length > 3) Taches.Attendre(); return 0;
      }
      if (a.Length > 0 && a[0] == "--taches") return Taches.Seule(a.Length > 1 ? a[1] : null);
      if (typeof(Entree).Assembly.GetName().Name == "Taches") return Taches.Seule(null);
      return Fin.Sortir(Programme.Lancer(a));
    }
    [MethodImpl(MethodImplOptions.NoInlining)] static void Reparer() => BarreWindows.Reparer();
  }

  /// <summary>Le lecteur de PDF de Windows et l'affichage des fenêtres se gênent quand un programme se termine : il plantait en se fermant. Une fois tout enregistré, on s'arrête donc net.</summary>
  static class Fin {
    public static volatile bool Net;
    [DllImport("kernel32.dll")] static extern bool TerminateProcess(IntPtr p, int code);
    [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
    public static int Sortir(int code) { if (Net) { Console.Out.Flush(); TerminateProcess(GetCurrentProcess(), code); } return code; }
  }
}
