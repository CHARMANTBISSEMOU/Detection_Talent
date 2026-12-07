# UltimateTalent

*Discover Talent. Create Opportunities. Shape Football.*

Plateforme de détection, de promotion et de recrutement de talents footballistiques
(joueurs, scouts, entraîneurs, agents, clubs/académies, administrateurs).

## État d'avancement

Le [plan de travail et de reprise](docs/04-plan-de-travail.md) détaille la démonstration avec trois équipes, le classement et l’analyse vidéo.

| Phase | Contenu | État |
|---|---|---|
| 1 | Cahier des charges | Livré (`docs/01-cahier-des-charges.md`) |
| 2 | Architecture | Livré (`docs/02-architecture.md`) |
| 3 | Base de données | Modèle, configuration EF Core et migration initiale inclus. Initialisation automatique avec `scripts/init-db.ps1`. |
| socle | API (Swagger, `/api/v1/health`), fenêtre Desktop sombre, tests unitaires | Livré |
| 4 à 15 | Interfaces, authentification, profils, médias, messagerie, offres, administration, installateur… | À venir |

## Prérequis (Windows 10/11)
- .NET SDK 8 (https://dotnet.microsoft.com/download/dotnet/8.0)
- Docker Desktop (PostgreSQL + MailHog en développement)
- Git, Visual Studio Code (extension C# Dev Kit) ou Visual Studio 2022

## Démarrage rapide (terminal VS Code, à la racine du projet)

Ouvrez Docker Desktop avant de lancer le script.

```powershell
# 1. Créer la base PostgreSQL et configurer l'API
powershell -ExecutionPolicy Bypass -File scripts/init-db.ps1

# 2. Lancer l'API (Swagger sur http://localhost:5080/swagger)
dotnet run --project src/UltimateTalent.Api

# 3. Lancer l'application Desktop dans un second terminal
dotnet run --project src/UltimateTalent.Desktop
```

Une fois l’API démarrée, le terminal affiche le lien complet vers Swagger. Si le port 5080 est déjà occupé par UltimateTalent, l’instance active répond sur [Swagger](http://localhost:5080/swagger).

`init-db.ps1` génère un mot de passe aléatoire au premier lancement, démarre PostgreSQL, applique les migrations incluses et configure la connexion dans les User Secrets de l'API. Vous pouvez relancer le script pour appliquer les nouvelles migrations. Il réutilise le fichier `.env` et le volume PostgreSQL existants.

### Démonstration et base commune au groupe

Sur le serveur du groupe, fournir un serveur PostgreSQL joignable et configurer `ConnectionStrings__Default` avec une base dédiée, par exemple `ultimatetalent_demo`. Activer `BaseDeDonnees__Initialiser=true` pour appliquer les migrations avant l'ouverture de l'API. Le compte PostgreSQL doit pouvoir créer la base si elle est absente, ou modifier le schéma d'une base déjà créée. Activer `BaseDeDonnees__PeuplerDemonstration=true` pour ajouter les trois équipes fictives, leurs 33 profils et six matchs.

Chaque membre utilisera la même adresse API via `ULTIMATETALENT_API_URL`. Configurer l'adresse HTTPS et l'accès réseau sur le serveur commun. Le paquet d'installation du poste client pourra fournir cette adresse. Les réglages PostgreSQL restent sur le serveur.

Le mode démonstration inclut un portrait fictif pour chacun des 33 joueurs et six animations tactiques MP4. Le client Windows embarque les mêmes ressources pour sa démonstration hors ligne. [Guide de livraison et des médias](docs/08-livraison-locale-et-medias.md)

Sur le poste Windows qui héberge la démonstration avec PostgreSQL local, `powershell -ExecutionPolicy Bypass -File scripts/demarrer-serveur-demo.ps1 -ArrierePlan` lance le serveur, attend qu’il réponde sur le port 5080 et l’y laisse actif après la fermeture du terminal. Le script affiche le journal de démarrage et réutilise la base existante.

Dans la fenêtre Desktop, le bouton « Vérifier la connexion à l'API » interroge `GET /api/v1/health`.
Pour pointer vers une autre API : variable d'environnement `ULTIMATETALENT_API_URL`.

`dotnet test UltimateTalent.sln` lance les tests. Pour démarrer aussi MailHog, utilisez `scripts/start-db.ps1`. Les e-mails de développement (Phase 5) seront visibles sur http://localhost:8025.

## Structure

```
UltimateTalent.sln
├── src/
│   ├── UltimateTalent.Domain          Entités, énumérations, règles métier
│   ├── UltimateTalent.Application     Interfaces et cas d'usage
│   ├── UltimateTalent.Infrastructure  EF Core / PostgreSQL, services techniques
│   ├── UltimateTalent.Api             ASP.NET Core Web API + Swagger
│   ├── UltimateTalent.Shared          Contrats partagés API ↔ Desktop
│   └── UltimateTalent.Desktop         Avalonia UI (MVVM, thème sombre)
├── tests/UltimateTalent.UnitTests
├── scripts/  docs/  docker-compose.yml  .env.example
```

## Sécurité
- Aucun secret dans le dépôt : `.env` et les User Secrets sont ignorés par Git.
- En production : chaîne de connexion et clés JWT via variables d'environnement
  (`ConnectionStrings__Default`, …), HTTPS obligatoire, Swagger désactivé.
- Mots de passe : hachage ASP.NET Core Identity (Phase 5). Codes e-mail et jetons : stockés sous forme d'empreinte.

## Dépannage
- `dotnet ef` introuvable : exécutez `dotnet tool restore` à la racine du projet.
- Connexion refusée à PostgreSQL : vérifiez `docker compose ps` et que les User Secrets correspondent au `.env`.
- Si `dotnet restore` échoue sur Avalonia ou Npgsql, envoyez-moi le message complet.
