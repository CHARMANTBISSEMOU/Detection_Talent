# UltimateTalent — Répartition entre Cline et Codex

Cette fiche complète le [plan de travail](04-plan-de-travail.md). Les deux lots peuvent avancer en parallèle. Le raccordement à l’API intervient après validation du contrat de lecture.

## Démarrage du lot interface

Le premier point de contrôle est le branchement des écrans **Joueurs** et **Fiche joueur** sur les routes ci-dessous. Le module de classement peut rester sur la structure de présentation pendant ce travail. L’interface utilise `ULTIMATETALENT_API_URL`, comme le client de vérification de la connexion. La démonstration locale peut utiliser `http://localhost:5080/`. Le format JSON envoyé par l’API est en camelCase et le poste utilise les valeurs de l’énumération existante.

Avec une base PostgreSQL de développement vierge et Docker Desktop ouvert, ces commandes préparent les données et démarrent l’API. Pour conserver une base locale existante, configurer en premier lieu une chaîne de connexion distincte réservée à la démonstration, selon le [README](../README.md#démonstration-et-base-commune-au-groupe).

```powershell
powershell -ExecutionPolicy Bypass -File scripts/init-db.ps1 # Configure PostgreSQL et applique les migrations sur la base de développement.
$env:BaseDeDonnees__PeuplerDemonstration = 'true' # Active l'insertion du championnat fictif dans la base configurée.
dotnet run --project src/UltimateTalent.Api # Démarre le service de lecture sur le port local prévu.
```

Le parcours de référence affiche les trois équipes et les 33 joueurs, puis filtre sur Étoile de Mavelle et le poste `RightWinger`. La liste réduit le résultat à Nolan Avelis. Sa fiche montre quatre matchs. Le travail sur la navigation et les états d’écran peut aussi avancer avec une source locale tant que l’API est indisponible.

Le parcours de référence a été vérifié via HTTP sur PostgreSQL 16. Une relance de l’API a conservé les trois équipes, 33 joueurs, six matchs et 132 participations. La tâche Avalonia a été lancée dans Cline avec `src/UltimateTalent.Desktop/` comme périmètre d’écriture.

## Lot Cline — interface Windows Avalonia

Le périmètre d’écriture est `src/UltimateTalent.Desktop/`. Cline prépare quatre vues en français avec le modèle MVVM. Le client de vérification de la connexion existant reste accessible depuis l’interface.

1. **Navigation et tableau de bord.** Créer la fenêtre principale et sa navigation vers Joueurs, Classements et Comparaison. Afficher le chargement, une liste vide et une erreur de connexion.
2. **Classement.** Ajouter les filtres par équipe et poste, puis afficher le rang, le joueur, son équipe, ses minutes et son score si disponible. La sélection ouvre la fiche du joueur. L’interface affiche le classement fourni par sa source de données.
3. **Fiche joueur.** Afficher le portrait ou un espace réservé, le nom, le poste, le numéro, le club, le pied fort et l’historique des matchs. Préparer un emplacement pour les annotations vidéo avec le minutage et un état vide.
4. **Comparaison.** Afficher deux joueurs du même poste côte à côte, avec les minutes, les statistiques disponibles et la période. Représenter les valeurs absentes par un tiret et garder les zéros visibles.

Le premier lot peut utiliser des données de rendu temporaires isolées derrière une interface locale au Desktop, sur un sous-ensemble des joueurs fictifs du plan. Les équipes de référence sont Étoile de Mavelle FC, Racing de Noria et Union de Belrive. Le service local sera remplacé par la lecture HTTP une fois le contrat publié. Les profils de démonstration portent une indication visible.

**Critères de livraison.** Le projet Desktop compile, la navigation fonctionne, un filtre change les résultats, un joueur ouvre sa fiche et deux joueurs du même rôle peuvent être comparés. Le compte rendu indique les fichiers principaux, la commande de lancement et trois points à expliquer oralement sur le fonctionnement des vues.

## Lot Codex — données, calcul et API

Le périmètre d’écriture couvre `Domain`, `Application`, `Infrastructure`, `Api`, `Shared`, les migrations, les scripts, les tests et la documentation commune.

1. Vérifier la création de la base et du jeu des trois équipes à partir d’une installation seule, ainsi que la relance sans doublons.
2. Ajouter les indicateurs par match et le calcul du classement par rôle à partir des participations, avec un traitement explicite des données absentes et des temps de jeu insuffisants.
3. Publier les contrats de lecture dans `Shared` et les routes API pour les listes, fiches, historiques et classements. Documenter les réponses, les filtres et les erreurs. Garder les règles de calcul côté serveur.
4. Après raccordement, vérifier un parcours complet depuis l’application Windows jusqu’à PostgreSQL sur une base de démonstration.

## Raccordement et règles communes

### Routes de lecture livrées

- `GET /api/v1/equipes` retourne les identifiants et les noms des équipes.
- `GET /api/v1/joueurs` retourne les joueurs publics adultes. Les paramètres facultatifs `equipeId` et `poste` filtrent sur l’équipe représentée dans un match et le poste principal du profil. Exemple de valeur pour `poste` `RightWinger`.
- `GET /api/v1/joueurs/{joueurId}` retourne l’identité, le pied fort, la taille, la biographie et les matchs du plus récent au plus ancien. Le serveur renvoie 404 pour une fiche indisponible. Les valeurs de statistiques absentes sont `null`. Le portrait est `null` en attendant la publication des images.

Les contrats sont dans [Effectifs.cs](../src/UltimateTalent.Shared/Contracts/Effectifs.cs). Les écrans de liste et de fiche peuvent utiliser ces routes. Le classement par rôle et son score feront l’objet du prochain contrat.

- Cline modifie le Desktop. Codex modifie le serveur et le contrat partagé. Toute modification qui traverse cette frontière peut être décrite dans le compte rendu en attendant le raccordement.
- L’identifiant stable du joueur sert à la sélection et à la comparaison. Les données d’écran requises sont le nom, l’équipe, le rôle, le numéro, le portrait facultatif, les matchs, les minutes, les statistiques facultatives et le score facultatif. Le contrat définitif indiquera les propriétés exactes.
- Variables et paramètres descriptifs en français, avec un commentaire en français sur chaque ligne de code écrite à la main qui contient une déclaration ou une instruction. Les conventions du plan s’appliquent aux deux lots.
- Chaque compte rendu précise ce qui fonctionne, les tests effectivement passés et le travail restant. Pour permettre la présentation, chaque étape inclut un exemple métier concret et le trajet des données dans le code.
