using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Limpide {
  /// <summary>Appels à l'API Windows.</summary>
  static class Natif {
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; public int L => Right - Left; public int H => Bottom - Top; }
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] public struct APPBARDATA { public int cbSize; public IntPtr hWnd; public uint uCallbackMessage; public uint uEdge; public RECT rc; public IntPtr lParam; }
    [StructLayout(LayoutKind.Sequential)] public struct MONITORINFO { public int cbSize; public RECT rcMonitor, rcWork; public uint dwFlags; }
    [StructLayout(LayoutKind.Sequential)] public struct MEMOIRE { public uint dwLength, dwMemoryLoad; public ulong Total, Libre, a, b, c, d, e; }
    [StructLayout(LayoutKind.Sequential)] public struct ENERGIE { public byte Secteur, Drapeau, Pourcent, Economie; public int Restant, Plein; }
    [StructLayout(LayoutKind.Sequential)] public struct CORBEILLE { public int cbSize; public long Taille, Nombre; }
    [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int cx, cy; }
    [StructLayout(LayoutKind.Sequential)] public struct BITMAPINFO { public int biSize, biWidth, biHeight; public short biPlanes, biBitCount; public int biCompression, biSizeImage, biX, biY, biClrUsed, biClrImportant; public int couleur; }
    [StructLayout(LayoutKind.Sequential)] public struct BITMAP { public int bmType, bmWidth, bmHeight, bmWidthBytes; public short bmPlanes, bmBitsPixel; public IntPtr bmBits; }
    [StructLayout(LayoutKind.Sequential, Pack = 4)] public struct PROPERTYKEY { public Guid fmtid; public uint pid; }
    [StructLayout(LayoutKind.Sequential)] public struct PROPVARIANT { public ushort vt; public ushort r1, r2, r3; public IntPtr p; public IntPtr p2; }

    public delegate bool EnumFenetre(IntPtr h, IntPtr l);
    public delegate void EvenementWin(IntPtr hook, uint evt, IntPtr h, int objet, int enfant, uint thread, uint temps);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string t);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);
    [DllImport("user32.dll")] public static extern bool ShowWindowAsync(IntPtr h, int c);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumFenetre f, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h, uint c);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("shell32.dll")] public static extern void SHChangeNotify(int quoi, int f, IntPtr a, IntPtr b);
    [DllImport("user32.dll")] public static extern bool AllowSetForegroundWindow(int pid);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr apres, int x, int y, int l, int ht, uint f);
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr parent, IntPtr apres, string classe, string titre);
    [DllImport("user32.dll")] public static extern IntPtr MonitorFromPoint(POINT p, uint f);
    [DllImport("user32.dll")] public static extern IntPtr MonitorFromWindow(IntPtr h, uint f);
    [DllImport("user32.dll")] public static extern bool GetMonitorInfo(IntPtr m, ref MONITORINFO i);
    [DllImport("shcore.dll")] public static extern int GetDpiForMonitor(IntPtr m, int t, out uint x, out uint y);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern uint RegisterWindowMessage(string s);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, string l, uint f, uint t, out IntPtr r);
    [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint f, UIntPtr x);
    [DllImport("user32.dll")] public static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr mod, EvenementWin f, uint pid, uint tid, uint flags);
    [DllImport("user32.dll")] public static extern bool UnhookWinEvent(IntPtr h);
    [DllImport("user32.dll")] public static extern uint MapVirtualKey(uint c, uint t);
    [DllImport("user32.dll")] public static extern bool LockWorkStation();
    [DllImport("user32.dll")] public static extern bool SystemParametersInfo(uint a, uint p, IntPtr v, uint f);
    [DllImport("powrprof.dll")] public static extern bool SetSuspendState(bool hiberner, bool force, bool sansReveil);
    [DllImport("shell32.dll")] public static extern IntPtr SHAppBarMessage(uint m, ref APPBARDATA d);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern int SHQueryRecycleBin(string r, ref CORBEILLE c);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern int SHEmptyRecycleBin(IntPtr h, string r, uint f);
    [DllImport("user32.dll")] public static extern bool SetWindowDisplayAffinity(IntPtr h, uint a);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT v, int t);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int t);
    [DllImport("user32.dll")] public static extern int SetWindowRgn(IntPtr h, IntPtr r, bool redessiner); [DllImport("gdi32.dll")] public static extern IntPtr CreateRoundRectRgn(int x, int y, int x2, int y2, int l, int h);
    [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int t);
    [DllImport("kernel32.dll")] public static extern bool GlobalMemoryStatusEx(ref MEMOIRE m);
    [DllImport("kernel32.dll")] public static extern bool GetSystemPowerStatus(out ENERGIE e);
    [DllImport("kernel32.dll")] public static extern IntPtr OpenProcess(uint a, bool b, uint pid);
    [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern bool QueryFullProcessImageName(IntPtr p, uint f, StringBuilder s, ref int n);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr h);
    [DllImport("gdi32.dll")] public static extern int GetObject(IntPtr h, int n, out BITMAP b);
    [DllImport("gdi32.dll")] public static extern int GetDIBits(IntPtr dc, IntPtr bmp, uint d, uint n, byte[] bits, ref BITMAPINFO i, uint u);
    [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("ole32.dll")] public static extern int PropVariantClear(ref PROPVARIANT v);
    [DllImport("shell32.dll")] public static extern int SHGetPropertyStoreForWindow(IntPtr h, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore s);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern int SHCreateItemFromParsingName(string n, IntPtr bc, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory f);

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IPropertyStore {
      [PreserveSig] int GetCount(out uint n);
      [PreserveSig] int GetAt(uint i, out PROPERTYKEY k);
      [PreserveSig] int GetValue(ref PROPERTYKEY k, out PROPVARIANT v);
      [PreserveSig] int SetValue(ref PROPERTYKEY k, ref PROPVARIANT v);
      [PreserveSig] int Commit();
    }
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IShellItemImageFactory { [PreserveSig] int GetImage(SIZE s, int f, out IntPtr hbm); }

    public static string Titre(IntPtr h) { var s = new StringBuilder(512); GetWindowText(h, s, 512); return s.ToString(); }
    public static string Classe(IntPtr h) { var s = new StringBuilder(256); GetClassName(h, s, 256); return s.ToString(); }

    public static string CheminProcessus(uint pid) {
      var p = OpenProcess(0x1000, false, pid);
      if (p == IntPtr.Zero) return "";
      try { int n = 1024; var s = new StringBuilder(n); return QueryFullProcessImageName(p, 0, s, ref n) ? s.ToString() : ""; }
      finally { CloseHandle(p); }
    }

    /// <summary>Identifiant d'application (AppUserModelID) que porte une fenêtre, ou "".</summary>
    public static string IdAppli(IntPtr h) {
      try {
        var iid = typeof(IPropertyStore).GUID;
        if (SHGetPropertyStoreForWindow(h, ref iid, out var s) != 0 || s == null) return "";
        var k = new PROPERTYKEY { fmtid = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), pid = 5 };
        try {
          if (s.GetValue(ref k, out var v) != 0) return "";
          var r = v.vt == 31 ? Marshal.PtrToStringUni(v.p) : "";
          PropVariantClear(ref v);
          return r ?? "";
        } finally { Marshal.ReleaseComObject(s); }
      } catch { return ""; }
    }

    /// <summary>Simule un raccourci clavier (toutes les touches enfoncées, puis relâchées).</summary>
    public static void Touches(params byte[] t) {
      foreach (var k in t) keybd_event(k, 0, 0, UIntPtr.Zero);
      for (int i = t.Length - 1; i >= 0; i--) keybd_event(t[i], 0, 2, UIntPtr.Zero);
    }

    /// <summary>Écran principal : rectangle en pixels et échelle (1 = 100 %).</summary>
    public static RECT EcranPrincipal(out double echelle) {
      var m = MonitorFromPoint(new POINT(), 1);
      var i = new MONITORINFO { cbSize = Marshal.SizeOf(typeof(MONITORINFO)) };
      GetMonitorInfo(m, ref i);
      echelle = 1;
      try { if (GetDpiForMonitor(m, 0, out var x, out _) == 0 && x > 0) echelle = x / 96.0; } catch { }
      return i.rcMonitor;
    }

    /// <summary>Prévient les programmes ouverts qu'un réglage a changé.</summary>
    public static void Diffuser(string quoi) => SendMessageTimeout((IntPtr)0xffff, 0x1A, IntPtr.Zero, quoi, 2, 300, out _);
  }
}
