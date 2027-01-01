<h1 align="center">Skills Claude Code</h1>

<p align="center">Quatre kits de commandes prêtes à l'emploi : applis Android, sites web, idées et README.</p>

<p align="center">
<a href="#installer"><img src="../docs/readme/bouton-kit.svg" width="440" alt="Installer un kit"></a>
</p>

<p align="center"><sub>Gratuit · Windows, Mac, Linux et appli Claude</sub></p>

<p align="center">
<a href="https://discord.gg/JAg7dEp3c"><img src="../docs/readme/bouton-discord.svg" width="440" alt="Rejoindre le Discord"></a>
</p>

<br>

<p align="center">
<img src="../docs/readme/skills.webp" width="820" alt="Exemples de commandes des kits">
</p>

<h3 align="center">Tape / et choisis</h3>

<p align="center">Chaque kit ajoute ses commandes à Claude Code. Relancer l'installation les met à jour.</p>

<br>

<h3 align="center">Kit Appli Android</h3>

<p align="center">Développer, vérifier, traduire et publier une appli, du premier test à la fiche Google Play.</p>

<br>

<h3 align="center">Kit Site Éco</h3>

<p align="center">Faire évoluer un site statique en dépensant peu de tokens.</p>

<br>

<h3 align="center">Kit Idées</h3>

<p align="center">Une commande, <code>/idea</code>, pour trouver des idées réalisables et en tirer un cahier des charges.</p>

<br>

<h3 align="center">Kit README</h3>

<p align="center">Une commande, <code>/readme</code>, qui te pose des questions de plus en plus précises et crée une page GitHub à ton image.</p>

## Installer

À lancer dans le dossier de ton projet (ajoute `--global` pour tous tes projets).

**Kit Appli Android**
```bash
curl -fsSL https://raw.githubusercontent.com/scalariapp-byte/logiciels-windows/main/skills-claude/install.sh | bash -s -- android
```

**Kit Site Éco**
```bash
curl -fsSL https://raw.githubusercontent.com/scalariapp-byte/logiciels-windows/main/skills-claude/install.sh | bash -s -- site
```

**Kit Idées**
```bash
curl -fsSL https://raw.githubusercontent.com/scalariapp-byte/logiciels-windows/main/skills-claude/install.sh | bash -s -- idees
```

**Kit README**
```bash
curl -fsSL https://raw.githubusercontent.com/scalariapp-byte/logiciels-windows/main/skills-claude/install.sh | bash -s -- readme
```

**Tous les kits** : remplace `android` par `tout`.

Windows (PowerShell) :
```powershell
$env:KIT='android'; irm https://raw.githubusercontent.com/scalariapp-byte/logiciels-windows/main/skills-claude/install.ps1 | iex
```

**Android et iOS** (appli Claude, onglet Code, sur le dépôt de ton projet) : envoie ce message à Claude.
```
Installe le Kit Appli Android dans ce dépôt : lance curl -fsSL https://raw.githubusercontent.com/scalariapp-byte/logiciels-windows/main/skills-claude/install.sh | bash -s -- android puis commit et pousse le dossier .claude/skills.
```
Le kit est alors enregistré dans le dépôt et disponible dans chaque nouvelle session.

Relance Claude Code puis tape `/`. Relancer la même commande met les skills à jour.

**Comme plugin Claude Code** (autre méthode) :
```
/plugin marketplace add scalariapp-byte/logiciels-windows
/plugin install appli-android@scalari-skills
```
(`site-eco@scalari-skills` pour l'autre kit ; les commandes s'appellent alors `/appli-android:release`, etc.)

## Les commandes

<details>
<summary><b>Kit Appli Android</b></summary>
<br>

Pour développer et publier une appli Android (Kotlin, Jetpack Compose), écrit pour le [Gestionnaire de fichiers](https://github.com/scalariapp-byte/Gestionnaire-de-fichiers-android).

- **`/release`** : Nouvelle version : versionCode/versionName, README, aide, commit, tag → release GitHub. Exemple : `/release minor`
- **`/verif-android`** : Compile, tests, lint (en local ou via la CI) et explique les erreurs. Exemple : `/verif-android complet`
- **`/audit-permissions`** : Passe en revue le manifeste et les règles du Play Store. Exemple : `/audit-permissions play-store`
- **`/audit-securite-fichiers`** : Audit ciblé : archives, Wi-Fi, coffre, mises à jour, vie privée. Exemple : `/audit-securite-fichiers diff`
- **`/captures`** : Captures d'écran Roborazzi pour le README, le site ou le Play Store. Exemple : `/captures site`
- **`/aide-integree`** : Met à jour l'écran Aide de l'appli et le README. Exemple : `/aide-integree depuis v1.28.0`
- **`/traduction`** : Sort les textes en dur vers `strings.xml` et traduit l'appli. Exemple : `/traduction en es`
- **`/play-store`** : Fiche Google Play, confidentialité, sécurité des données, déclarations, AAB. Exemple : `/play-store fiche`
- **`/perf-android`** : Démarrage, listes Compose, thread principal, mémoire, batterie, taille de l'APK. Exemple : `/perf-android listes`
- **`/accessibilite`** : TalkBack, contrastes, zones tactiles, texte agrandi. Exemple : `/accessibilite audit`

</details>

<details>
<summary><b>Kit Site Éco</b></summary>
<br>

Pour faire évoluer un site statique avec Claude Code en dépensant le moins de tokens possible. Écrit pour [MyBlackWhite](https://scalariapp-byte.github.io) : adapte le « Mémo projet » de `/eco` à ton site.

- **`/eco`** : Mode économie : réponses courtes, plus petite modif, lecture ciblée. Exemple : `/eco`
- **`/appli`** : Ajoute une appli : liste, page dédiée, sitemap. Exemple : `/appli Bloc-notes : appli Android`
- **`/tuto`** : Écrit un tuto pas à pas et l'ajoute à la liste. Exemple : `/tuto installer un APK`
- **`/style`** : Change l'apparence en respectant le design. Exemple : `/style boutons plus arrondis`
- **`/fix`** : Corrige un bug avec la plus petite modif. Exemple : `/fix le bouton déborde sur mobile`
- **`/publier`** : Prépare une pull request prête à fusionner. Exemple : `/publier`
- **`/question`** : Répond sans toucher au code. Exemple : `/question combien d'applis ?`

</details>

<details>
<summary><b>Kit Idées</b></summary>
<br>

Une seule commande, `/idea`, pour trouver des idées d'applis et de logiciels originales et réalisables, puis les transformer en cahier des charges.

- **`/idea all`** : 12 idées : une par plateforme (Android, iOS, Windows, Mac, Linux, web, extension, terminal, jeu, IA, bot, montre)
- **`/idea android`** : 5 idées d'applis Android
- **`/idea jeu facile 3`** : 3 jeux faisables en un week-end
- **`/idea web sans-serveur argent`** : sites sans serveur qui peuvent rapporter
- **`/idea extension vie privée`** : extensions de navigateur sur un thème
- **`/idea approfondir 2`** : cahier des charges complet de l'idée n° 2
- **`/idea garder 2`** : note l'idée dans `IDEES.md`
- **`/idea complement`** : idées qui complètent le projet ouvert

Plateformes : `all`, `android`, `ios`, `mobile`, `windows`, `mac`, `linux`, `pc`, `web`, `pwa`, `extension`, `cli`, `jeu`, `ia`, `bot`, `widget`, `montre`, `tv`, `auto`, `plugin`, `dev`, `domotique`, `api`, `saas`. Filtres : `facile`, `moyen`, `ambitieux`, `hors-ligne`, `sans-serveur`, `gratuit`, `open-source`, `argent`, `niche`, `fun`, un nombre. Tout autre mot est pris comme thème.

</details>

<details>
<summary><b>Kit README</b></summary>
<br>

Quatre séries de questions, du large au précis : l'essentiel, ta personnalité, les inspirations, les détails. Claude regarde de vrais README sur GitHub, te propose trois directions, puis fabrique la page avec ses boutons et ses visuels. Tes choix sont gardés pour tes prochains dépôts.

- **`/readme`** : Crée ou refait le README du projet ouvert
- **`/readme profil`** : Ta page de profil GitHub
- **`/readme <lien>`** : Part d'un README qui te plaît
- **`/readme rapide`** : Une seule série de questions, Claude choisit le reste

Les boutons demandent Python ; les grandes images et l'aperçu demandent Node et Playwright.

</details>

<details>
<summary><b>Structure du dossier</b></summary>
<br>

```
install.sh, install.ps1          installation en une commande
../.claude-plugin/marketplace.json  les kits comme plugins (à la racine du dépôt)
kits/<kit>/skills/<nom>/SKILL.md
```

</details>

## Licence

[Licence d'usage personnel MyBlackWhite](LICENSE) : tu peux installer et utiliser ces skills dans tes projets (ce que tu crées avec reste à toi), mais pas les republier, les revendre ni en publier une version modifiée sans autorisation.

---

<p align="center">
Fait par <b>MyBlackWhite</b> · <a href="https://scalariapp-byte.github.io/">Site</a> · <a href="https://scalariapp-byte.github.io/applis.html">Toutes les applis</a> · <a href="https://scalariapp-byte.github.io/skills.html">Page des skills</a>
</p>
