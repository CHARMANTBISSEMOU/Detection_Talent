# Phase 3 — Base de données PostgreSQL

Mapping EF Core : `src/UltimateTalent.Infrastructure/Persistence/`.
Les énumérations sont stockées en texte lisible (ex. `Striker`), les dates en `timestamptz` (UTC).

## Tables
| Table | Clé | Points clés |
|---|---|---|
| Roles | `Id` (int) | 6 lignes injectées par la migration (Player…Admin). |
| Users | `Id` (guid) | `NormalizedEmail` **unique** ; `RoleId` → Roles (Restrict) ; statut, verrouillage, certification. |
| PlayerProfiles / ScoutProfiles / CoachProfiles / AgentProfiles / ClubProfiles | `Id` | `UserId` **unique** → Users (Cascade) : un profil par compte. |
| PlayerStatistics | `Id` | Unique (`PlayerProfileId`, `Season`) ; valeurs ≥ 0. |
| Media | `Id` | Métadonnées + `StoragePath` unique ; taille > 0 ; index (`PlayerProfileId`, date). |
| Favorites | `Id` | Unique (`OwnerUserId`, `PlayerProfileId`). |
| ProspectLists / ProspectListItems | `Id` / (liste, joueur) | Nom unique par propriétaire ; pas de doublon joueur dans une liste. |
| ScoutingNotes | `Id` | Notes privées de l'auteur. |
| Opportunities | `Id` | Contrôles : âge min ≤ âge max, date limite ≥ publication ; éditeur en Restrict. |
| Applications | `Id` | Unique (`OpportunityId`, `PlayerProfileId`). |
| Proposals | `Id` | Recrutement / essai / représentation ; expéditeur en Restrict. |
| Conversations / ConversationParticipants / Messages | … | Participants (clé composite) ; lecture via `LastReadAtUtc` ; expéditeur en Restrict ; corps non vide. |
| Notifications | `Id` | Index (`UserId`, `IsRead`, date). |
| EmailVerifications / PasswordResetTokens / RefreshTokens | `Id` | Empreintes uniquement ; expiration ; essais limités. |
| Reports | `Id` | Cible polymorphe (`TargetType`, `TargetId`) ; auteur/résolveur en SetNull. |
| AuditLogs | `Id` (bigint) | `DetailsJson` en jsonb ; acteur en SetNull ; ajout seul. |

## Index de recherche joueurs
(`IsPublic`, `PrimaryPosition`), `Nationality`, (`CountryOfResidence`, `City`), `CurrentClub`, `DateOfBirth`.
La recherche textuelle insensible à la casse (extension `pg_trgm`) sera ajoutée en Phase 9.

## Créer la base de développement

Avec Docker Desktop ouvert, lancez `powershell -ExecutionPolicy Bypass -File scripts/init-db.ps1` à la racine du projet. Le script applique la migration initiale incluse, qui crée les tables et insère les rôles. Les lancements suivants appliquent les migrations encore en attente.

Après une modification du modèle EF Core, créez une migration avec `powershell -ExecutionPolicy Bypass -File scripts/add-migration.ps1 NomDuChangement`, puis relancez `init-db.ps1`.
