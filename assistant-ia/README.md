<p align="center">
<img src="assistant-1024.png" width="96" alt="Logo de Assistant IA">
</p>

<h1 align="center">Assistant IA</h1>

<p align="center">Le tableau de bord de tes projets avec Claude Code et des IA locales.</p>

<p align="center">
<a href="https://github.com/scalariapp-byte/logiciels-windows/raw/main/assistant-ia/Assistant-IA.zip"><img src="../docs/readme/bouton-windows.svg" width="440" alt="Télécharger pour Windows"></a>
</p>

<p align="center"><sub>Gratuit · Windows 10 et 11 · Tout reste sur ton PC</sub></p>

<p align="center">
<a href="https://scalariapp-byte.github.io/demo/"><img src="../docs/readme/bouton-essayer.svg" width="440" alt="Essayer en ligne"></a>
</p>

<p align="center"><sub>Aperçu avec des données d'exemple</sub></p>

<p align="center">
<a href="https://discord.gg/JAg7dEp3c"><img src="../docs/readme/bouton-discord.svg" width="440" alt="Rejoindre le Discord"></a>
</p>

<br>

<p align="center">
<img src="../docs/readme/assistant-ia.webp" width="820" alt="Tableau de bord d'Assistant IA">
</p>

<h3 align="center">Tous tes projets dans une fenêtre</h3>

<p align="center">Objectif, réalisations et soucis réglés de chaque projet. Tu suis Claude Code pendant qu'il travaille, avec les tokens consommés.</p>

<br>

<h3 align="center">Une équipe d'IA sur ton PC</h3>

<p align="center">Des IA locales (Ollama) à qui tu donnes chacune un rôle. Un interrupteur les coupe toutes.</p>

<br>

<h3 align="center">GitHub et ton téléphone</h3>

<p align="center">Connexion à GitHub en un clic, et installation d'APK sur un téléphone Android branché en USB.</p>

## Installer

<p align="center">
<a href="https://github.com/scalariapp-byte/logiciels-windows/raw/main/assistant-ia/Assistant-IA.zip"><img src="../docs/readme/bouton-windows.svg" width="440" alt="Télécharger pour Windows"></a>
</p>

1. Télécharge [Assistant-IA.zip](https://github.com/scalariapp-byte/logiciels-windows/raw/main/assistant-ia/Assistant-IA.zip) et décompresse-le où tu veux.
2. Double-clique sur **Installer Assistant IA.cmd**. Il ajoute ce qui manque et crée le raccourci **Assistant IA** sur le Bureau.
3. Ouvre un terminal et tape `claude` une fois pour connecter ton compte Claude.
4. Connecte GitHub avec le bouton en haut de l'appli.

Il faut **winget**, déjà présent sur Windows 11.

## Tes données

Le journal, les projets et les conversations sont rangés dans `journal/`, sur ton PC uniquement. Ce dossier n'est jamais envoyé sur GitHub (voir `.gitignore`).

Option : pour partager le journal entre deux PC via un serveur SSH (un Raspberry Pi par exemple), règle la variable d'environnement `ASSISTANT_PI` (`utilisateur@adresse`).

## En savoir plus

<details>
<summary><b>Toutes les fonctions</b></summary>
<br>

Assistant IA réunit au même endroit tes projets, leur journal (réalisations et soucis réglés), tes conversations avec Claude Code et une équipe d'IA qui tourne sur ton PC. Tout reste sur ton ordinateur : l'appli est un petit serveur local (`127.0.0.1`) ouvert dans une fenêtre Chrome.

- **Projets et journal** : Chaque projet a son objectif, ses branches, ses réalisations, ses soucis réglés et une carte visuelle.
- **En direct** : Suis Claude Code pendant qu'il travaille : demandes, fichiers modifiés, tokens consommés.
- **Équipe d'IA** : Des IA locales (Ollama) à qui tu donnes chacune un rôle. Un interrupteur les coupe toutes, et seul le mot de passe du PC peut les rallumer.
- **GitHub** : Connexion en un clic (code à copier), envoi d'un projet sur GitHub, liens vers les fichiers de chaque étape.
- **Skills et connecteurs** : Installe et range les skills et serveurs MCP de Claude Code.
- **Téléphone Android** : Installe et gère des APK sur un téléphone branché en USB.
- **Tokens** : Consommation du jour et de la semaine, avec conseils pour en dépenser moins.

</details>

<details>
<summary><b>Ce que l'installateur ajoute</b></summary>
<br>

- **Python 3.12 + modules (`requirements.txt`)** : Le moteur de l'appli
- **Google Chrome** : La fenêtre de l'appli
- **Claude Code** : Le travail sur tes projets
- **Git et GitHub CLI** : L'envoi des projets sur GitHub
- **Node.js** : Certains outils de Claude Code

Avec `-Tout`, il ajoute aussi **Ollama** (IA locales), les **outils Android** (adb) et **Blender** (3D).

</details>

<details>
<summary><b>Installer avec Git</b></summary>
<br>

```powershell
git clone https://github.com/scalariapp-byte/logiciels-windows.git
cd logiciels-windows/assistant-ia
powershell -ExecutionPolicy Bypass -File installer.ps1
```

</details>

## Licence

Usage personnel gratuit, redistribution et usage commercial interdits sans autorisation : voir [LICENSE](LICENSE).

---

<p align="center">
Fait par <b>MyBlackWhite</b> · <a href="https://scalariapp-byte.github.io/">Site</a> · <a href="https://scalariapp-byte.github.io/applis.html">Toutes les applis</a>
</p>
