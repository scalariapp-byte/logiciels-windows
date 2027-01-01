using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Windows.Media;

namespace Limpide {
  /// <summary>Un profil du navigateur : ses comptes, ses favoris, son historique et ses mots de passe, séparés des autres. L'adresse mail n'est qu'une étiquette, et sert à préremplir la connexion.</summary>
  [DataContract] sealed class Profil {
    [DataMember] public string Cle = ""; [DataMember] public string Nom; [DataMember] public string Mail; [DataMember] public int Teinte; [DataMember] public List<Extension> Extensions; [DataMember] public DateTime VuExtensions;
    /// <summary>Le premier profil garde l'emplacement d'origine.</summary>
    public string Dossier => Cle == "" ? Moteur.Dossier : Path.Combine(Moteur.Dossier, "Profils", Cle);
    public Carnet Carnet => carnet ?? (carnet = Carnet.Lire(Dossier)); Carnet carnet; public Coffre Coffre => coffre ?? (coffre = new Coffre(Dossier)); Coffre coffre;
    public void Oublier() { carnet = null; coffre = null; }
    public string Lettre => string.IsNullOrWhiteSpace(Nom) ? "?" : Nom.Trim().Substring(0, 1).ToUpperInvariant();
    /// <summary>La page de connexion de son service de messagerie, avec l'adresse déjà mise quand le service l'accepte.</summary>
    public string Connexion { get {
      var m = (Mail ?? "").Trim(); int i = m.LastIndexOf('@'); if (i < 1) return null; var d = m.Substring(i + 1).ToLowerInvariant(); var e = Uri.EscapeDataString(m);
      if (d == "gmail.com" || d == "googlemail.com") return "https://accounts.google.com/AccountChooser?Email=" + e; if (new[] { "outlook.com", "outlook.fr", "hotmail.com", "hotmail.fr", "live.com", "live.fr", "msn.com" }.Contains(d)) return "https://login.live.com/login.srf?username=" + e;
      if (d.StartsWith("yahoo.")) return "https://login.yahoo.com/"; if (d == "icloud.com" || d == "me.com") return "https://www.icloud.com/"; if (d == "proton.me" || d == "protonmail.com") return "https://account.proton.me/login"; if (d == "orange.fr" || d == "wanadoo.fr") return "https://login.orange.fr/"; if (d == "free.fr") return "https://webmail.free.fr/"; if (d == "laposte.net") return "https://www.laposte.net/accueil"; return null;
    } }
  }

  [DataContract] sealed class Profils {
    [DataMember] public List<Profil> Liste = new List<Profil>(); [DataMember] public string Dernier = ""; [DataMember] public List<string> AEffacer = new List<string>();
    public static readonly Color[] Teintes = new[] { 0xFF8AB4F8, 0xFFF28B82, 0xFFFDD663, 0xFF81C995, 0xFFFF8BCB, 0xFFC58AF9, 0xFF78D9EC, 0xFFFCAD70, 0xFFBDC1C6 }.Select(x => Color.FromArgb(255, (byte)(x >> 16), (byte)(x >> 8), (byte)x)).ToArray();
    public static Color Teinte(int i) => Teintes[((i % Teintes.Length) + Teintes.Length) % Teintes.Length];
    static Profils un; public static Profils I => un ?? (un = Lire()); static string Fichier => Path.Combine(Moteur.Dossier, "profils.json");
    static Profils Lire() {
      Profils p = null; foreach (var f in new[] { Fichier, Fichier + ".avant" }) try { using (var s = File.OpenRead(f)) p = (Profils)new DataContractJsonSerializer(typeof(Profils)).ReadObject(s); break; } catch { }
      p = p ?? new Profils(); p.Liste = (p.Liste ?? new List<Profil>()).Where(x => x != null && Bonne(x.Cle)).GroupBy(x => x.Cle).Select(g => g.First()).ToList(); p.AEffacer = (p.AEffacer ?? new List<string>()).Where(x => Bonne(x) && x != "").ToList(); if (!p.Liste.Any(x => x.Cle == "")) p.Liste.Insert(0, new Profil { Nom = "Moi" }); return p;
    }
    /// <summary>La clé sert de nom de dossier : rien d'autre que ce que Limpide fabrique.</summary>
    public static bool Bonne(string c) => c == "" || c != null && c.Length == 9 && c[0] == 'p' && c.Skip(1).All(x => x >= '0' && x <= '9' || x >= 'a' && x <= 'f');
    public void Ecrire() { try { Directory.CreateDirectory(Moteur.Dossier); var t = Fichier + ".tmp"; using (var s = File.Create(t)) new DataContractJsonSerializer(typeof(Profils)).WriteObject(s, this); if (File.Exists(Fichier)) File.Replace(t, Fichier, Fichier + ".avant"); else File.Move(t, Fichier); } catch (Exception e) { Journal.Note("profils", e); } }
    public Profil Courant => Liste.FirstOrDefault(x => x.Cle == Dernier) ?? Liste[0];
    public Profil Creer(string nom, string mail, int teinte) { var p = new Profil { Cle = "p" + Guid.NewGuid().ToString("N").Substring(0, 8), Nom = nom, Mail = mail, Teinte = teinte }; Liste.Add(p); Ecrire(); return p; }
    /// <summary>Le premier profil ne se supprime pas. Les données du moteur partent au prochain démarrage de celui-ci : il les tient ouvertes.</summary>
    public void Supprimer(Profil p) { if (p.Cle == "" || !Bonne(p.Cle) || !Liste.Remove(p)) return; if (Dernier == p.Cle) Dernier = ""; AEffacer.Add(p.Cle); Ecrire(); p.Oublier(); try { if (Directory.Exists(p.Dossier)) Directory.Delete(p.Dossier, true); } catch (Exception e) { Journal.Note("profil", e); } }
    /// <summary>À appeler avant de lancer le moteur.</summary>
    public void Balayer() {
      if (AEffacer.Count == 0) return; foreach (var c in AEffacer.ToList()) { bool reste = false; foreach (var d in new[] { Path.Combine(Moteur.Dossier, "Profils", c), Path.Combine(Moteur.Dossier, "Donnees", "EBWebView", "WV2Profile_" + c) }) try { if (Directory.Exists(d)) Directory.Delete(d, true); } catch (Exception e) { reste = true; Journal.Note("profil", e); } if (!reste) AEffacer.Remove(c); } Ecrire();
    }
    public void Oublier() { foreach (var p in Liste) p.Oublier(); }
  }
}
