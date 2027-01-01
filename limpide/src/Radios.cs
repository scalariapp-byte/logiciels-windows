using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Windows.Devices.Radios;

namespace Limpide {
  /// <summary>Allume ou coupe le Wi-Fi et le Bluetooth.</summary>
  static class Ondes {
    public static async Task<List<(string genre, bool oui)>> Lister() { var l = new List<(string, bool)>(); foreach (var r in await Radio.GetRadiosAsync()) { var g = r.Kind == RadioKind.WiFi ? "Wi-Fi" : r.Kind == RadioKind.Bluetooth ? "Bluetooth" : null; if (g != null && l.All(x => x.Item1 != g)) l.Add((g, r.State == RadioState.On)); } return l; }
    public static async Task<bool> Mettre(string genre, bool oui) { if (await Radio.RequestAccessAsync() != RadioAccessStatus.Allowed) return false; bool ok = false; foreach (var r in await Radio.GetRadiosAsync()) if (r.Kind == (genre == "Wi-Fi" ? RadioKind.WiFi : RadioKind.Bluetooth)) ok |= await r.SetStateAsync(oui ? RadioState.On : RadioState.Off) == RadioAccessStatus.Allowed; return ok; }
  }
}
