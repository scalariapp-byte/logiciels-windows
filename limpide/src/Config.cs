using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace Limpide {
  /// <summary>Préférences, dans %LOCALAPPDATA%\Limpide\config.json.</summary>
  [DataContract]
  class Config {
    [DataMember] public bool BureauActif;
    [DataMember] public bool DockAuto = true;      // masque le Dock tant que la souris n'est pas en bas
    [DataMember] public bool DockAutoPose = true;  // déjà masqué une fois depuis la 1.1.1 : ensuite, le choix de l'utilisateur compte
    [DataMember] public bool IconesVives;          // petites icônes en couleur même sans la souris
    [DataMember] public bool Relief;               // touches de clavier sur le bureau ; sinon, du verre
    [DataMember] public bool Loupe = true;
    [DataMember] public bool Aspirer = true;       // la fenêtre réduite est aspirée par le Dock
    [DataMember] public bool Miniatures = true;    // les fenêtres réduites restent visibles dans le Dock
    [DataMember] public bool Apercu = true;        // Espace dans l'Explorateur
    [DataMember] public bool Accents = true;       // appui long sur une lettre
    [DataMember] public bool AltGlisser = true;    // déplacer une fenêtre de n'importe où
    [DataMember] public string Coins = CoinsDeDepart;      // haut gauche, haut droite, bas gauche, bas droite
    [DataMember] public List<string> ConseilsNon = new List<string>();  // les applis qu'on ne veut plus se voir proposer
    [DataMember] public List<string> Coupees = new List<string>();      // les fonctions éteintes
    [DataMember] public bool Deguiser = true;      // les applis de Windows prennent l'allure de Limpide
    [DataMember] public List<string> Masquees = new List<string>();     // ni dans le Dock, ni dans la liste, ni dans la recherche
    [DataMember] public Dictionary<string, string> Boutons;              // où va chaque bouton ; null = comme au début
    [DataMember] public bool NosFichiers = true;   // Win + E et les dossiers du Dock ouvrent notre explorateur
    [DataMember] public bool FichiersPoses;        // déjà proposé une fois dans le Dock
    [DataMember] public bool NavigateurPose;       // pareil pour le navigateur
    [DataMember] public bool Telephone;            // reçoit l'appli Android Limpide mobile
    [DataMember] public Ville LaVille;             // pour la météo ; null = pas encore choisie
    [DataMember] public double TailleDock = 58;
    [DataMember] public string Theme = "confetti";
    [DataMember] public bool Couleurs = true;      // icônes en couleur
    [DataMember] public double BarreClaire;        // transparence de la barre du haut, de 0 à 100
    [DataMember] public bool Accueilli;            // les premiers choix ont été proposés
    [DataMember] public bool Joie = true;          // le passage aux couleurs de la 1.2 est fait : ensuite, le choix de l'utilisateur compte
    [DataMember] public Dictionary<string, Clavier> Claviers = new Dictionary<string, Clavier>();       // couleur et lumière des touches, par thème
    [DataMember] public bool FondAssorti;          // le fond d'écran change avec le thème
    [DataMember] public string FondAvant;          // celui de l'utilisateur ; null = intact
    [DataMember] public bool Repos = true;         // les gros logiciels oubliés dépensent moins
    [DataMember] public List<string> Eveilles = new List<string>();     // ceux à ne jamais mettre au repos
    [DataMember] public bool MajAuto = true;       // remplace Limpide quand une nouvelle version sort
    [DataMember] public bool Leger = true;         // le moins de mémoire possible
    [DataMember] public string Raccourci = "alt";  // alt+espace ou ctrl+espace
    [DataMember] public List<string> Dock;         // null = jamais configuré
    [DataMember] public bool EcransTous = true;    // barre et Dock sur chaque écran
    [DataMember] public bool DockParEcran;         // chaque Dock ne montre que les applis de son écran
    [DataMember] public List<string> SousFleche = new List<string>();   // les petites icônes qu'on ne veut pas dans la barre
    [DataMember] public bool PetitesIcones = true, CentreNotifs = true;
    [DataMember] public long AvisVus;              // la dernière notification déjà vue
    [DataMember] public int EtatBarre = -1;        // état d'origine de la barre des tâches ; -1 = intacte
    [DataMember] public Dictionary<string, string> Origines = new Dictionary<string, string>();

    // Le désérialiseur n'appelle pas le constructeur : sans ceci, un fichier incomplet donnerait des zéros.
    [OnDeserializing] void Defauts(StreamingContext c) { Accueilli = true; ConseilsNon = new List<string>(); SousFleche = new List<string>(); PetitesIcones = CentreNotifs = true; EcransTous = true; Claviers = new Dictionary<string, Clavier>(); Repos = true; Eveilles = new List<string>(); Deguiser = true; Masquees = new List<string>(); Loupe = true; NosFichiers = true; Aspirer = true; Miniatures = true; Apercu = true; Accents = true; AltGlisser = true; Coins = CoinsDeDepart; Leger = true; MajAuto = true; TailleDock = 58; Theme = "toile"; Couleurs = true; Joie = false; Raccourci = "alt"; EtatBarre = -1; Origines = new Dictionary<string, string>(); Coupees = new List<string>(); }

    const string CoinsDeDepart = "rien,rien,fenetres,bureau";       // rien en haut : la barre des menus y est
    public string[] LesCoins { get { var c = (Coins ?? "").Split(','); return c.Length == 4 ? c : CoinsDeDepart.Split(','); } }

    public static string Dossier = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Limpide");
    static string Fichier => Path.Combine(Dossier, "config.json");
    [IgnoreDataMember] string avant = "confetti"; static Config _i;
    public static Config I => _i ?? (_i = Lire());

    static DataContractJsonSerializer Json() => new DataContractJsonSerializer(typeof(Config), new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true });

    public static Config Lire() {
      foreach (var f in new[] { Fichier, Fichier + ".avant" })
        try { using (var s = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(File.ReadAllText(f)))) { var c = (Config)Json().ReadObject(s); if (c != null) { c.Claviers = c.Claviers ?? new Dictionary<string, Clavier>(); if (!c.DockAutoPose) c.DockAuto = c.DockAutoPose = true; c.ConseilsNon = c.ConseilsNon ?? new List<string>(); if (!c.Joie) { c.Joie = true; if (c.Theme == "toile" && !c.Claviers.ContainsKey("toile")) c.Theme = "confetti"; c.Boutons?.Remove("centre"); } c.avant = c.Theme; c.SousFleche = c.SousFleche ?? new List<string>();  c.Eveilles = c.Eveilles ?? new List<string>(); c.Origines = c.Origines ?? new Dictionary<string, string>(); return c; } } } catch { }
      return new Config();
    }
    public static void Oublier() => _i = null;
    /// <summary>Paramètres.exe et Limpide notent tous deux les valeurs d'origine de Windows : on repart toujours de celles du disque, pour n'en perdre aucune.</summary>
    public void Relire() { var d = Lire().Origines; if (d.Count > 0 || Origines.Count == 0) Origines = d; }

    /// <summary>Écrit à côté puis remplace : une coupure ne peut pas laisser un fichier à moitié écrit.</summary>
    public void Ecrire(bool origines = false) {
      try {
        if (!origines) Relire();
        Directory.CreateDirectory(Dossier);
        var tmp = Fichier + ".tmp";
        var c = this; if (Programme.Seul != null) { c = Lire(); c.LaVille = LaVille; c.MajAuto = MajAuto; c.Origines = Origines; if (Theme != avant) c.Theme = avant = Theme; }       // une appli seule ne touche qu'à ses affaires : le reste est à Limpide
        using (var s = File.Create(tmp)) Json().WriteObject(s, c);
        if (File.Exists(Fichier)) File.Replace(tmp, Fichier, Fichier + ".avant"); else File.Move(tmp, Fichier);
      } catch (Exception e) { Journal.Note("config", e); }
    }
  }

  static class Journal {
    public static void Note(string ou, Exception e) {
      try {
        Directory.CreateDirectory(Config.Dossier);
        var f = Path.Combine(Config.Dossier, "erreurs.log");
        if (File.Exists(f) && new FileInfo(f).Length > 200000) File.Delete(f);
        File.AppendAllText(f, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{ou}] {e}\r\n");
      } catch { }
    }
  }
}
