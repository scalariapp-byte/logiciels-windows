using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;
using Windows.Devices.Radios;

namespace Limpide {
  /// <summary>Allume ou coupe le Wi-Fi et le Bluetooth.</summary>
  static class Ondes {
    public static async Task<List<(string genre, bool oui)>> Lister() { var l = new List<(string, bool)>(); foreach (var r in await Radio.GetRadiosAsync()) { var g = r.Kind == RadioKind.WiFi ? "Wi-Fi" : r.Kind == RadioKind.Bluetooth ? "Bluetooth" : null; if (g != null && l.All(x => x.Item1 != g)) l.Add((g, r.State == RadioState.On)); } return l; }
    public static async Task<bool> Mettre(string genre, bool oui) { if (await Radio.RequestAccessAsync() != RadioAccessStatus.Allowed) return false; bool ok = false; foreach (var r in await Radio.GetRadiosAsync()) if (r.Kind == (genre == "Wi-Fi" ? RadioKind.WiFi : RadioKind.Bluetooth)) ok |= await r.SetStateAsync(oui ? RadioState.On : RadioState.Off) == RadioAccessStatus.Allowed; return ok; }
  }
  /// <summary>Ce qui joue en ce moment, dans n'importe quelle appli.</summary>
  static class Morceau {
    public static async Task<(string titre, string artiste, bool joue)?> Lire() {
      var s = (await Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager.RequestAsync())?.GetCurrentSession(); if (s == null) return null; var m = await s.TryGetMediaPropertiesAsync();
      return string.IsNullOrWhiteSpace(m?.Title) ? null : ((string, string, bool)?)(m.Title, m.Artist ?? "", s.GetPlaybackInfo()?.PlaybackStatus == Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing);
    }
  }
  /// <summary>Les appareils Bluetooth déjà jumelés, ceux qui sont reliés d'abord.</summary>
  static class Bleu {
    public static async Task<List<(string nom, bool relie)>> Lister() {
      var l = new List<(string nom, bool relie)>(); void Mettre(string n, bool oui) { if (string.IsNullOrWhiteSpace(n)) return; int i = l.FindIndex(x => x.nom == n); if (i < 0) l.Add((n, oui)); else if (oui) l[i] = (n, true); }
      foreach (var d in await DeviceInformation.FindAllAsync(BluetoothDevice.GetDeviceSelectorFromPairingState(true))) try { using (var b = await BluetoothDevice.FromIdAsync(d.Id)) Mettre(d.Name, b?.ConnectionStatus == BluetoothConnectionStatus.Connected); } catch { Mettre(d.Name, false); }
      foreach (var d in await DeviceInformation.FindAllAsync(BluetoothLEDevice.GetDeviceSelectorFromPairingState(true))) try { using (var b = await BluetoothLEDevice.FromIdAsync(d.Id)) Mettre(d.Name, b?.ConnectionStatus == BluetoothConnectionStatus.Connected); } catch { Mettre(d.Name, false); }
      return l.OrderByDescending(x => x.relie).ThenBy(x => x.nom).ToList();
    }
  }
}
