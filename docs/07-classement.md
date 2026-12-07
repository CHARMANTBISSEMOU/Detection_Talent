# UltimateTalent — Règles du classement par rôle

Le calcul est écrit en C# dans `src/UltimateTalent.Application/Classement/CalculateurClassement.cs`. Il ne dépend pas de la base de données : l'API lit les participations, les convertit en `ReleveMatch` puis appelle le calculateur. Les tests sont dans `tests/UltimateTalent.UnitTests/Application/CalculateurClassementTests.cs`.

## Route

`GET /api/v1/classements` — filtres facultatifs : `equipeId`, `poste` (ex. `RightWinger`), `saison`, `competition`, `categorie`, `du`, `au`.

- Avec `equipeId` : portée `Interne` (joueurs ayant joué pour cette équipe, sur les matchs joués pour elle).
- Sans `equipeId` : portée `Interclubs`.
- Les deux portées utilisent les mêmes critères et pondérations. Erreurs : 400 si `du` > `au` ou si `poste` est inconnu, 404 si l'équipe n'existe pas.
- Seuls les profils publics adultes sont classés (même règle que les fiches).

## Règles de calcul

1. **Taux par 90 minutes** : `total × 90 ÷ minutes`, calculé uniquement sur les matchs où l'indicateur est relevé (les minutes des matchs sans relevé ne comptent pas).
2. **Pourcentage** : `total des réussites ÷ total des tentatives`, jamais une moyenne de pourcentages. Aucune tentative → valeur inconnue (≠ 0 %).
3. **Valeur inconnue** (`null`) ≠ **zéro mesuré** : un zéro mesuré donne une note de 0, un inconnu est ignoré.
4. **Note d'un critère** : valeur ramenée sur 0–100 entre deux bornes fixes (`bas` → 0, `haut` → 100, au-delà écrêté).
5. **Score** : moyenne pondérée des notes des critères mesurés (pondérations renormalisées). **Couverture** = poids mesuré ÷ poids total. Sous 50 % de couverture : pas de score (`Indisponible`).
6. **Temps de jeu nul** : `Indisponible`, sans rang et sans division par zéro.
7. **Poste** : sans filtre `poste`, le poste le plus joué du joueur est retenu ; les grilles ne sont comparables qu'entre joueurs d'une même famille, donc préférer un filtre de poste.

### Statuts, ordre et égalités

- `Definitif` : au moins 270 minutes (3 matchs complets), seuil configurable `Classement:MinutesMinimumDefinitif`. Sur les six matchs de démonstration, un titulaire joue 4 matchs (≈ 360 min) : il est définitif.
- `Provisoire` : moins de minutes ; il est classé après tous les définitifs.
- Ordre : statut, score décroissant, minutes décroissantes, puis nom. Même score, même statut et mêmes minutes → même rang (1, 2, 2, 4).

### Grilles (borne basse → borne haute, poids)

| Famille | Critères |
|---|---|
| Gardien | taux d'arrêts % (50→90, 5) · arrêts/90 (0→6, 3) · précision de passe % (50→90, 2) |
| Défenseur | duels gagnés % (40→75, 4) · précision de passe % (65→92, 3) · passes décisives/90 (0→0,3, 1) |
| Milieu | précision de passe % (65→92, 3) · duels gagnés % (40→70, 2) · passes décisives/90 (0→0,5, 3) · buts/90 (0→0,4, 2) |
| Attaquant (ailiers, avant-centre) | buts/90 (0→1, 5) · tirs cadrés/90 (0→3, 3) · passes décisives/90 (0→0,5, 3) · duels gagnés % (35→60, 1) |

**Limites connues.** Le modèle ne distingue pas encore les penaltys : « buts hors penalty » du plan n'est pas disponible, `buts/90` est utilisé. Les bornes sont des valeurs de démonstration, à calibrer sur de vraies données. L'évaluation vidéo n'entre pas dans le score.

## Exemple métier (à l'oral)

Nolan Avelis (ailier droit) joue 2 matchs de 90 min : 1 but et 0 but, 2 puis 1 tirs cadrés, 0 puis 1 passe décisive, 10 duels sur 20 entre les deux matchs dont 4 + 6 gagnés.
Buts/90 = 0,5 → 50 (poids 5) ; tirs cadrés/90 = 1,5 → 50 (poids 3) ; passes décisives/90 = 0,5 → 100 (poids 3) ; duels 50 % → 60 (poids 1). Score = (250 + 150 + 300 + 60) ÷ 12 = **63,33**, statut provisoire (180 min < 270).
Trajet des données : PostgreSQL (`ParticipationMatch`) → `ClassementsController` → `ReleveMatch` → `CalculateurClassement` → `ReponseClassement` (JSON) → Avalonia.
