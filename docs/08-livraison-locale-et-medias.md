# UltimateTalent — Livraison locale, serveur de groupe et ressources médias

Ce guide accompagne le [plan de travail](04-plan-de-travail.md), les [règles du classement](07-classement.md) et les [prompts vidéo](07-prompts-videos-demonstration.md). Toute la livraison reste strictement locale, sans publication externe ni ouverture réseau automatique.

## 1. Démarrer PostgreSQL et l'API sur un poste local

Le script `scripts/demarrer-serveur-demo.ps1` démarre une instance PostgreSQL 16 locale sur `127.0.0.1:5432` (même lorsque Docker Desktop est absent), enregistre les User Secrets de développement, applique les quatre migrations EF Core sur la base `ultimatetalent_demo`, peuple sans doublon les 3 équipes, 33 joueurs, 6 matchs, 132 participations et 3 clips, puis ouvre l'API sur `http://localhost:5080` :

```powershell
# Démarrage standard (conserve les saisies déjà enregistrées)
powershell -ExecutionPolicy Bypass -File scripts/demarrer-serveur-demo.ps1

# Repartir d'une base PostgreSQL vierge pour répéter la démonstration depuis zéro
powershell -ExecutionPolicy Bypass -File scripts/demarrer-serveur-demo.ps1 -ReinitialiserBaseVierge
```

Avec Docker Desktop installé, `scripts/init-db.ps1` reste également utilisable.

## 2. Préparer le paquet Windows local du client Avalonia

Une fois les vues Avalonia compilées, générer le dossier client local (non publié à l'extérieur) :

```powershell
powershell -ExecutionPolicy Bypass -File scripts/preparer-paquet-local.ps1
```

Le dossier produit est `artifacts/paquet-client-win-x64/` et contient :
- `UltimateTalent.Desktop.exe` (avec `<RollForward>Major</RollForward>` compatible .NET 8 et .NET 10) ;
- `api-url.txt` (contient `http://localhost:5080` par défaut ; modifier cette ligne ou définir `ULTIMATETALENT_API_URL` pour viser le serveur commun du groupe) ;
- `Lancer-UltimateTalent.cmd` pour lancer l'application d'un double-clic.

## 3. Procédure pour un serveur commun au groupe (réseau interne uniquement)

Avant toute exposition de l'API hors de `127.0.0.1`, définir obligatoirement une clé d'écriture côté serveur (`ControleAccesEcriture` refuse en `403 Forbidden` toute écriture distante sans clé) :

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Production"
$env:ConnectionStrings__Default = "Host=127.0.0.1;Port=5432;Database=ultimatetalent_demo;Username=ultimatetalent;Password=MOT_DE_PASSE_FORT"
$env:BaseDeDonnees__Initialiser = "true"
$env:BaseDeDonnees__PeuplerDemonstration = "true"
$env:Securite__CleEcritureEntraineur = "CLE_PARTAGEE_ENTRAINEUR"
```

Sur le poste de l'entraîneur autorisé à saisir les matchs ou valider les annotations, renseigner `$env:ULTIMATETALENT_API_KEY = "CLE_PARTAGEE_ENTRAINEUR"`. Les postes recruteurs en lecture seule n'ont besoin que de l'adresse `api-url.txt` (ou `ULTIMATETALENT_API_URL`).

## 4. Médias inclus pour la démonstration

- **33 portraits fictifs générés**, un par profil. Les fichiers PNG sont nommés d'après les identifiants stables des joueurs. Le serveur les installe automatiquement au démarrage en mode démonstration, et le paquet Windows les utilise également hors ligne.
- **Six animations tactiques MP4** de huit secondes, identifiées par la mention « Simulation tactique ». Les fiches proposent le centre de Nolan Avelis, l'interception d'Ilyas Vernac, l'arrêt de Milan Orsel, la passe verticale de Joël Denari, le pressing de Rayan Solven et le tir contré par Jules Ardel. Les [prompts](07-prompts-videos-demonstration.md) permettent aussi de produire des variantes photoréalistes.
- **Annotations**. Les suggestions sont simulées localement et restent soumises à validation humaine. Le branchement réel de Gemini reste à réaliser.

Les ressources intégrées sont versionnées dans `src/UltimateTalent.Api/MediasDemonstration`. En mode démonstration, l'API copie les fichiers manquants dans le stockage configuré par `Medias:DossierStockage`, par défaut `App_Data/medias` sous sa racine de contenu. Un fichier déjà personnalisé est conservé au redémarrage. Les vidéos sont servies avec les requêtes HTTP par plage pour permettre le positionnement temporel.
