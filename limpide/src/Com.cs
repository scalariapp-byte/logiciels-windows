using System;
using System.Reflection;

namespace Limpide {
  /// <summary>Appels aux objets d'automatisation de Windows (Shell.Application, WScript.Shell).</summary>
  static class Com {
    public static object Creer(string id) => Activator.CreateInstance(Type.GetTypeFromProgID(id));
    public static object Appel(this object o, string nom, params object[] a) => o.GetType().InvokeMember(nom, BindingFlags.InvokeMethod, null, o, a);
    public static object Lire(this object o, string nom) => o.GetType().InvokeMember(nom, BindingFlags.GetProperty, null, o, null);
    public static void Poser(this object o, string nom, object v) => o.GetType().InvokeMember(nom, BindingFlags.SetProperty, null, o, new[] { v });
  }
}
