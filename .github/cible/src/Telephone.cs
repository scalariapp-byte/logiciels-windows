using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Windows;

namespace Limpide {
  /// <summary>Reçoit l'appli Android « Limpide mobile » : l'écran, le son, les fichiers et les textes. Tout est chiffré ; le QR code donne au téléphone l'empreinte de ce PC et un secret,
  /// et sans eux rien n'entre. N'écoute que le réseau local, et seulement si la page Recopie l'a activé.</summary>
  static class Telephone {
    const int MAX = 4 << 20; public const int PORT = 8431, APPEL = 8432;
    static TcpListener ecoute; static UdpClient appels; static X509Certificate2 carte; static string secret, repere; static EcranTelephone fenetre; static int ouverts;
    public static int Port; public static string Dossier => Envoi.Dossier; public static event Action Change; internal static Action<string, string, Action> Dire = Annonce.Dire;
    static string Fichier => Path.Combine(Config.Dossier, "telephone.dat");
    public static bool Actif => ecoute != null; public static bool Occupe => Volatile.Read(ref ouverts) > 0;

    // ---- Identité ----
    /// <summary>Un certificat et un secret faits sur ce PC, gardés sous la protection du compte Windows.</summary>
    static void Identite() {
      if (carte != null) return; var sel = Encoding.ASCII.GetBytes("Limpide mobile");
      try { if (File.Exists(Fichier)) { var b = ProtectedData.Unprotect(File.ReadAllBytes(Fichier), sel, DataProtectionScope.CurrentUser); secret = Encoding.ASCII.GetString(b, 0, 16); carte = new X509Certificate2(b.Skip(16).ToArray(), "", X509KeyStorageFlags.UserKeySet); } } catch (Exception e) { Journal.Note("téléphone", e); carte = null; }
      if (carte == null) {
        byte[] p; using (var r = new RSACng(2048)) { var q = new CertificateRequest("CN=Limpide", r, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1); using (var c = q.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-2), DateTimeOffset.UtcNow.AddYears(30))) p = c.Export(X509ContentType.Pfx, ""); }
        var h = new byte[12]; using (var g = RandomNumberGenerator.Create()) g.GetBytes(h); secret = Convert.ToBase64String(h).Replace('+', '-').Replace('/', '_');
        Directory.CreateDirectory(Config.Dossier); File.WriteAllBytes(Fichier, ProtectedData.Protect(Encoding.ASCII.GetBytes(secret).Concat(p).ToArray(), sel, DataProtectionScope.CurrentUser)); carte = new X509Certificate2(p, "", X509KeyStorageFlags.UserKeySet);
      }
      repere = string.Concat(Empreinte().Take(8).Select(x => x.ToString("x2")));
    }
    static byte[] Empreinte() { using (var s = SHA256.Create()) return s.ComputeHash(carte.RawData); }
    /// <summary>Le contenu du QR code. Il tient dans 134 caractères : au besoin, une seule adresse et un nom raccourci.</summary>
    public static string Code(string nom, IList<string> adresses) {
      Identite(); string e = Convert.ToBase64String(Empreinte()).TrimEnd('=').Replace('+', '-').Replace('/', '_');
      for (int combien = Math.Min(2, adresses.Count); ; combien = 1) for (int l = Math.Min(nom.Length, combien > 1 ? 15 : 24); l > 0; l--) { var u = "limpide://pc?n=" + Uri.EscapeDataString(nom.Substring(0, l)) + "&a=" + string.Join(",", adresses.Take(combien)) + "&p=" + Port + "&e=" + e + "&s=" + secret; if (u.Length <= 134) return u; if (l < 9 && combien > 1) break; }
    }
    public static string Code() { var l = Envoi.Adresses(); return l.Count == 0 || !Actif ? null : Code(Environment.MachineName, l); }
    /// <summary>Les téléphones déjà reliés ne le sont plus.</summary>
    public static void Oublier() { bool la = Actif; Arreter(); carte = null; secret = null; try { File.Delete(Fichier); } catch (Exception e) { Journal.Note("téléphone", e); } if (la) Demarrer(); }

    // ---- Écoute ----
    public static bool Demarrer() {
      if (ecoute != null) return true;
      try {
        Identite(); TcpListener l = null; foreach (var p in new[] { PORT, 8433, 8434, 0 }) try { l = new TcpListener(IPAddress.Any, p) { ExclusiveAddressUse = true }; l.Start(8); break; } catch (SocketException) when (p != 0) { }
        ecoute = l; Port = ((IPEndPoint)l.LocalEndpoint).Port; Fil(() => Accueillir(l), "téléphone");
        try { var u = new UdpClient(new IPEndPoint(IPAddress.Any, APPEL)); appels = u; Fil(() => Repondre(u, Port), "téléphone, appels"); } catch (SocketException e) { Aspiration.Noter("téléphone : appels occupés, " + e.Message); }
      } catch (Exception e) { Journal.Note("téléphone", e); Arreter(); } Change?.Invoke(); return ecoute != null;
    }
    public static void Arreter() { var l = ecoute; ecoute = null; l?.Stop(); appels?.Close(); appels = null; lock (liens) foreach (var c in liens.ToArray()) try { c.Close(); } catch { } Change?.Invoke(); }
    static readonly List<TcpClient> liens = new List<TcpClient>();
    static void Fil(Action a, string nom) => new Thread(() => { try { a(); } catch (Exception e) { Journal.Note(nom, e); } }) { IsBackground = true, Name = nom }.Start();

    static void Accueillir(TcpListener l) {
      while (ecoute == l) {
        TcpClient c; try { c = l.AcceptTcpClient(); } catch { if (ecoute != l) return; Thread.Sleep(200); continue; }
        bool trop; lock (liens) { trop = liens.Count >= 12; if (!trop) liens.Add(c); } if (trop || !Relais.Local(((IPEndPoint)c.Client.RemoteEndPoint).Address)) { c.Close(); lock (liens) liens.Remove(c); continue; }
        Fil(() => { try { using (c) Servir(c); } catch (IOException) { } catch (AuthenticationException) { } catch (ObjectDisposedException) { } finally { lock (liens) liens.Remove(c); } }, "téléphone relié");
      }
    }
    /// <summary>La box a changé l'adresse du PC : le téléphone appelle sur tout le réseau, et seul le PC dont il donne le repère répond.</summary>
    static void Repondre(UdpClient u, int port) {
      while (appels == u) try { IPEndPoint qui = null; var b = u.Receive(ref qui); if (b.Length == 25 && Relais.Local(qui.Address) && Encoding.ASCII.GetString(b) == "LIMPIDE? " + repere) { var r = Encoding.ASCII.GetBytes("LIMPIDE! " + repere + " " + port); u.Send(r, r.Length, qui); } } catch (SocketException) { if (appels == u) Thread.Sleep(50); } catch (ObjectDisposedException) { return; }
    }

    // ---- Un téléphone ----
    internal sealed class Fil2 {
      readonly Stream s; readonly object verrou = new object(); public char Type; public byte[] Contenu; public int N;
      public Fil2(Stream s) { this.s = s; }
      static bool Remplir(Stream s, byte[] b, int n) { for (int i = 0, k; i < n; i += k) if ((k = s.Read(b, i, n - i)) <= 0) return false; return true; }
      public bool Lire(int max = MAX) { var t = new byte[5]; if (!Remplir(s, t, 5)) return false; int n = t[1] << 24 | t[2] << 16 | t[3] << 8 | t[4]; if (n < 0 || n > max) throw new IOException("message trop long"); if (Contenu == null || Contenu.Length < n) Contenu = new byte[Math.Max(n, 4096)]; N = n; Type = (char)t[0]; return Remplir(s, Contenu, n); }
      public void Dire(char type, byte[] d = null) { int n = d?.Length ?? 0; var t = new byte[5 + n]; t[0] = (byte)type; t[1] = (byte)(n >> 24); t[2] = (byte)(n >> 16); t[3] = (byte)(n >> 8); t[4] = (byte)n; d?.CopyTo(t, 5); lock (verrou) { s.Write(t, 0, t.Length); s.Flush(); } }
      public void Dire(char type, string t) => Dire(type, Encoding.UTF8.GetBytes(t));
      public string Texte => Encoding.UTF8.GetString(Contenu, 0, N);
      public int Entier(int i) => Contenu[i] << 24 | Contenu[i + 1] << 16 | Contenu[i + 2] << 8 | Contenu[i + 3];
      public bool Salut() { var m = new byte[5]; return Remplir(s, m, 5) && m[0] == 'L' && m[1] == 'I' && m[2] == 'M' && m[3] == 'P' && m[4] == 1; }
    }
    static bool Egal(string a, string b) { int d = a.Length ^ b.Length; for (int i = 0; i < a.Length && i < b.Length; i++) d |= a[i] ^ b[i]; return d == 0; }

    static void Servir(TcpClient c) {
      c.NoDelay = true; c.ReceiveTimeout = c.SendTimeout = 10000;
      using (var s = new SslStream(new BufferedStream2(c.GetStream()), false)) {
        s.AuthenticateAsServer(carte, false, SslProtocols.Tls12, false); var f = new Fil2(s); if (!f.Salut() || !f.Lire(4096) || f.Type != 'H') return;
        var m = f.Texte.Split('\n'); if (m.Length != 3 || !Egal(m[0], secret)) { Thread.Sleep(300); f.Dire('N', "Ce code n'est plus valable. Scanne celui affiché sur le PC."); return; }
        var nom = new string(m[2].Where(x => !char.IsControl(x)).Take(40).ToArray()).Trim(); if (nom == "") nom = "Téléphone"; Interlocked.Increment(ref ouverts);
        try { if (m[1] == "ecran") Ecran(f, c, nom); else if (m[1] == "envoi") Recevoir(f, c, nom); else f.Dire('N', "Mets Limpide à jour sur le PC."); } finally { Interlocked.Decrement(ref ouverts); }
      }
    }
    /// <summary>SslStream lit par petits morceaux : on en demande plus d'un coup au réseau.</summary>
    sealed class BufferedStream2 : Stream {
      readonly Stream s; readonly byte[] b = new byte[65536]; int d, n; public BufferedStream2(Stream s) { this.s = s; }
      public override int Read(byte[] o, int i, int l) { if (d == n) { if (l >= b.Length) return s.Read(o, i, l); d = 0; n = s.Read(b, 0, b.Length); } int k = Math.Min(l, n - d); Buffer.BlockCopy(b, d, o, i, k); d += k; return k; }
      public override void Write(byte[] o, int i, int l) => s.Write(o, i, l); public override void Flush() => s.Flush(); public override bool CanRead => true; public override bool CanWrite => true; public override bool CanSeek => false; public override long Length => throw new NotSupportedException(); public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); } public override long Seek(long a, SeekOrigin o) => throw new NotSupportedException(); public override void SetLength(long v) => throw new NotSupportedException(); protected override void Dispose(bool x) { if (x) s.Dispose(); }
    }
    static void Ici(Action a) => Application.Current?.Dispatcher.BeginInvoke(a);

    static void Ecran(Fil2 f, TcpClient c, string nom) {
      Video film; try { film = new Video(); } catch (Exception e) { Journal.Note("téléphone, image", e); f.Dire('N', "Ce Windows ne sait pas lire la vidéo. Ajoute le « pack de fonctionnalités multimédias » dans ses paramètres."); return; }
      EcranTelephone w = null; bool fini = false; Haut haut = null; using (film) using (var pret = new ManualResetEvent(false)) {
        Application.Current.Dispatcher.Invoke(() => { if (fenetre != null) { w = fenetre; w.Changer(nom); } else { w = fenetre = new EcranTelephone(nom); w.Closed += (s, e) => { if (fenetre == w) fenetre = null; }; w.Show(); } w.Qui = f; w.Couper = () => { fini = true; try { f.Dire('S'); } catch { } try { c.Close(); } catch { } }; });
        f.Dire('O', Environment.MachineName); film.Image = w.Montrer; var battement = new Timer(_ => { try { f.Dire('P'); } catch { } }, null, 2000, 2000); bool pleure = false; int sons = 0;
        try {
          while (f.Lire()) switch (f.Type) {
            case 'F': if (f.N != 8) return; int l = f.Entier(0), h = f.Entier(4); if (l < 16 || h < 16 || l > 4096 || h > 4096) return; film.Taille(l, h); w.Taille(l, h); pleure = false; break;
            case 'C': film.Regler(f.Contenu, f.N); break; case 'Z': break;
            case 'V': if (f.N < 10) break; if (!film.Lire(f.Contenu, 9, f.N - 9, f.Contenu[0] == 1)) { if (!pleure) f.Dire('K'); pleure = true; } else pleure = false; break;       // image abîmée : on en redemande une complète
            case 'A': if (++sons % 100 == 0) Aspiration.Noter("téléphone mesure : fil réseau et décodeur " + Video.Cpu() + " ms cpu"); if (haut == null) haut = new Haut(); haut.Jouer(f.Contenu, f.N); break;
            case 'S': return;
          }
        } catch (Exception e) when (fini || e is IOException) { if (!fini) Aspiration.Noter("téléphone : coupé, " + e.Message); } finally { battement.Dispose(); haut?.Dispose(); film.Image = null; Ici(() => w.Finir(f)); }
      }
    }

    static void Recevoir(Fil2 f, TcpClient c, string nom) {
      f.Dire('O', Environment.MachineName); c.ReceiveTimeout = 60000; FileStream sortie = null; string cible = null, tmp = null; long date = 0; var recus = new List<string>(); string texte = null;
      try {
        while (f.Lire()) switch (f.Type) {
          case 'D':
            if (sortie != null) return; var d = f.Texte.Split('\n'); if (d.Length != 3) return; long.TryParse(d[1], out var taille); long.TryParse(d[2], out date);
            if (taille > 0 && new DriveInfo(Path.GetPathRoot(Path.GetFullPath(Dossier))).AvailableFreeSpace < taille + (200L << 20)) { f.Dire('N', "Il n'y a plus assez de place sur le PC."); return; }
            cible = Relais.Cible(Dossier, d[0]); tmp = cible + ".part"; sortie = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1 << 17); break;
          case 'd': if (sortie == null) return; sortie.Write(f.Contenu, 0, f.N); break;
          case 'f':
            if (sortie == null) return; sortie.Dispose(); sortie = null; File.Move(tmp, cible); tmp = null; if (date > 0) try { File.SetLastWriteTimeUtc(cible, new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMilliseconds(date)); } catch { } Relais.Marquer(cible); recus.Add(cible); f.Dire('R'); break;       // comme un téléchargement : Windows se méfie des programmes reçus
          case 'T': texte = f.Texte; var t = texte; Ici(() => { try { Clipboard.SetText(t); } catch (Exception e) { Journal.Note("téléphone, texte", e); } }); f.Dire('R'); break;
          case 'P': break; default: return;
        }
      } catch (Exception e) when (e is UnauthorizedAccessException || e is IOException && sortie != null && !(e.InnerException is SocketException)) { Journal.Note("téléphone, fichier", e); try { f.Dire('N', "Le PC n'a pas pu enregistrer ce fichier."); } catch { } }
      finally {
        sortie?.Dispose(); if (tmp != null) try { File.Delete(tmp); } catch { }
        if (recus.Count > 0) { var p = recus[0]; int n = recus.Count; Ici(() => Dire(n == 1 ? "Reçu de " + nom : n + " fichiers reçus de " + nom, n == 1 ? Path.GetFileName(p) : "Dans Téléchargements", () => Montrer(p))); }
        else if (texte != null) { bool lien = Uri.TryCreate(texte.Trim(), UriKind.Absolute, out var u) && (u.Scheme == "http" || u.Scheme == "https"); var court = texte.Length > 120 ? texte.Substring(0, 120) + "…" : texte; Ici(() => Dire("Texte reçu, et copié", court, lien ? () => Applis.Lancer(u.AbsoluteUri) : (Action)null)); }
      }
    }
    /// <summary>On ouvre le dossier, jamais le fichier reçu.</summary>
    static void Montrer(string p) { try { System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + p + "\""); } catch (Exception e) { Journal.Note("téléphone", e); } }
  }
}
