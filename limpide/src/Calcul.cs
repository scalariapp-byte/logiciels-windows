using System;
using System.Globalization;
using System.Linq;

namespace Limpide {
  /// <summary>Petite calculatrice de la recherche : + - × ÷ ^ % et parenthèses.</summary>
  class Calcul {
    readonly string s; int i;
    Calcul(string t) { s = t; }

    public static bool Essayer(string texte, out double r) {
      r = 0;
      var t = (texte ?? "").ToLowerInvariant().Replace("×", "*").Replace("÷", "/").Replace("% de ", "%*").Replace("x", "*").Replace(',', '.').Replace(" ", "").Replace("\u00a0", "").TrimEnd('=');
      if (!t.Any(char.IsDigit) || !t.Skip(1).Any(c => "+-*/^%".IndexOf(c) >= 0) || t.Any(c => !char.IsDigit(c) && "+-*/^%().".IndexOf(c) < 0)) return false;
      try { var c = new Calcul(t); r = c.Somme(); return c.i == t.Length && !double.IsNaN(r) && !double.IsInfinity(r); } catch (FormatException) { return false; }
    }
    bool Mange(char c) { if (i < s.Length && s[i] == c) { i++; return true; } return false; }
    double Somme() { var v = Produit(); while (true) { if (Mange('+')) v += Produit(); else if (Mange('-')) v -= Produit(); else return v; } }
    double Produit() { var v = Signe(); while (true) { if (Mange('*')) v *= Signe(); else if (Mange('/')) v /= Signe(); else return v; } }
    double Signe() => Mange('-') ? -Signe() : Mange('+') ? Signe() : Puissance();
    double Puissance() { var v = Atome(); return Mange('^') ? Math.Pow(v, Signe()) : v; }
    double Atome() {
      double v;
      if (Mange('(')) { v = Somme(); if (!Mange(')')) throw new FormatException(); }
      else { int d = i; while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.')) i++; v = double.Parse(s.Substring(d, i - d), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture); }
      while (Mange('%')) v /= 100;
      return v;
    }
  }
}
