using UltimateTalent.Domain.Enums; // Fournit les postes pour regrouper les joueurs par rôle.

namespace UltimateTalent.Application.Classement; // Regroupe le calcul du classement, indépendant de la base de données.

public enum FamilleRole { Gardien, Defenseur, Milieu, Attaquant } // Détermine la grille de critères appliquée à un joueur.

public sealed record ReleveMatch( // Faits bruts d'un joueur pour un match, tels que lus dans la base.
    Guid JoueurId, string Prenom, string Nom, string Categorie, // Identité du joueur et catégorie d'âge pour le filtre.
    Guid EquipeId, string NomEquipe, PlayerPosition PosteJoue, // Équipe représentée et poste réellement joué ce jour-là.
    Guid MatchId, DateTime DateUtc, string Saison, string Competition, // Contexte du match pour les filtres de période.
    int MinutesJouees, // Temps de jeu en minutes, base des taux par 90 minutes.
    int? Buts, int? PassesDecisives, int? Tirs, int? TirsCadres, // Indicateurs offensifs ; null signifie non relevé.
    int? DuelsTentes, int? DuelsGagnes, int? PassesTentees, int? PassesReussies, // Indicateurs de volume et de réussite.
    int? ArretsEffectues, int? TirsCadresSubis); // Indicateurs de gardien.

public sealed record FiltreClassement( // Critères de sélection communs au classement interne et interclubs.
    Guid? EquipeId = null, // Renseigné : classement interne à l'équipe ; vide : interclubs.
    PlayerPosition? Poste = null, // Limite aux matchs joués à ce poste.
    string? Saison = null, string? Competition = null, string? Categorie = null, // Filtres de contexte facultatifs.
    DateTime? DebutUtc = null, DateTime? FinUtc = null); // Période facultative, bornes incluses.

public sealed record ParametresClassement( // Seuils configurables du classement.
    int MinutesMinimumDefinitif = 270, // Sous ce total (3 matchs complets), le classement reste provisoire.
    double CouvertureMinimale = 0.5); // Part minimale du poids des critères mesurés pour calculer un score.

public sealed record DetailCritere( // Explique la contribution d'un critère au score.
    string Code, string Libelle, double Poids, // Identité et pondération du critère.
    double? Valeur, double? SousScore); // Valeur mesurée (null si inconnue) et note ramenée sur 100.

public sealed record LigneClassement( // Résultat pour un joueur.
    int? Rang, Guid JoueurId, string Prenom, string Nom, // Rang vide si aucun score n'est calculable.
    Guid EquipeId, string NomEquipe, PlayerPosition Poste, // Équipe (la plus récente) et poste principal sur la période.
    int Matchs, int Minutes, double? Score, string Statut, // Volume de données, score sur 100 et statut.
    double Couverture, IReadOnlyList<DetailCritere> Details); // Part de poids mesurée et détail du calcul.

public static class CalculateurClassement // Calcule les scores et les rangs à partir des relevés.
{
    public const string StatutDefinitif = "Definitif"; // Échantillon de minutes suffisant.
    public const string StatutProvisoire = "Provisoire"; // Échantillon trop faible : score à interpréter avec prudence.
    public const string StatutIndisponible = "Indisponible"; // Temps de jeu nul ou données insuffisantes : pas de score.

    private sealed record Critere(string Code, string Libelle, double Poids, double Bas, double Haut, Func<IReadOnlyList<ReleveMatch>, double?> Mesure); // Définition d'un critère : bornes de normalisation sur 100.

    public static FamilleRole FamillePour(PlayerPosition poste) => poste switch // Associe un poste à sa famille de rôle.
    {
        PlayerPosition.Goalkeeper => FamilleRole.Gardien, // Le gardien a sa propre grille.
        PlayerPosition.CenterBack or PlayerPosition.LeftBack or PlayerPosition.RightBack => FamilleRole.Defenseur, // Défenseurs.
        PlayerPosition.DefensiveMidfielder or PlayerPosition.CentralMidfielder or PlayerPosition.AttackingMidfielder => FamilleRole.Milieu, // Milieux.
        _ => FamilleRole.Attaquant, // Ailiers, avant-centres et poste non précisé.
    };

    private static double? Par90(IReadOnlyList<ReleveMatch> matchs, Func<ReleveMatch, int?> indicateur) // Taux par 90 minutes sur les matchs où l'indicateur est relevé.
    {
        var releves = matchs.Where(match => indicateur(match).HasValue).ToList(); // Écarte les matchs sans relevé : leurs minutes ne comptent pas.
        var minutes = releves.Sum(match => match.MinutesJouees); // Minutes réellement observées pour cet indicateur.
        if (minutes <= 0) return null; // Temps de jeu nul : taux indéfini, jamais zéro ni division par zéro.
        return releves.Sum(match => indicateur(match)!.Value) * 90.0 / minutes; // Exemple : 2 buts en 180 min donnent 1,0 but par 90.
    }

    private static double? Pourcentage(IReadOnlyList<ReleveMatch> matchs, Func<ReleveMatch, int?> reussites, Func<ReleveMatch, int?> tentatives) // Total des réussites divisé par le total des tentatives.
    {
        var releves = matchs.Where(match => reussites(match).HasValue && tentatives(match).HasValue).ToList(); // Exige les deux valeurs pour éviter un biais.
        var total = releves.Sum(match => tentatives(match)!.Value); // Somme des tentatives (jamais une moyenne de pourcentages).
        if (total <= 0) return null; // Aucune tentative : pourcentage indisponible, différent de 0 %.
        return releves.Sum(match => reussites(match)!.Value) * 100.0 / total; // Exemple : 30 duels gagnés sur 50 donnent 60 %.
    }

    private static IReadOnlyList<Critere> GrillePour(FamilleRole famille) => famille switch // Pondérations par rôle (documentées dans docs/07-classement.md).
    {
        FamilleRole.Gardien => new[] // Grille du gardien.
        {
            new Critere("tauxArrets", "Taux d'arrêts (%)", 5, 50, 90, m => Pourcentage(m, x => x.ArretsEffectues, x => x.TirsCadresSubis)), // Critère principal.
            new Critere("arrets90", "Arrêts par 90 min", 3, 0, 6, m => Par90(m, x => x.ArretsEffectues)), // Volume d'intervention.
            new Critere("precisionPasse", "Précision de passe (%)", 2, 50, 90, m => Pourcentage(m, x => x.PassesReussies, x => x.PassesTentees)), // Relance.
        },
        FamilleRole.Defenseur => new[] // Grille des défenseurs.
        {
            new Critere("duelsGagnes", "Duels gagnés (%)", 4, 40, 75, m => Pourcentage(m, x => x.DuelsGagnes, x => x.DuelsTentes)), // Mission défensive.
            new Critere("precisionPasse", "Précision de passe (%)", 3, 65, 92, m => Pourcentage(m, x => x.PassesReussies, x => x.PassesTentees)), // Relance.
            new Critere("passesDecisives90", "Passes décisives par 90 min", 1, 0, 0.3, m => Par90(m, x => x.PassesDecisives)), // Apport offensif.
        },
        FamilleRole.Milieu => new[] // Grille des milieux.
        {
            new Critere("precisionPasse", "Précision de passe (%)", 3, 65, 92, m => Pourcentage(m, x => x.PassesReussies, x => x.PassesTentees)), // Circulation du ballon.
            new Critere("duelsGagnes", "Duels gagnés (%)", 2, 40, 70, m => Pourcentage(m, x => x.DuelsGagnes, x => x.DuelsTentes)), // Récupération.
            new Critere("passesDecisives90", "Passes décisives par 90 min", 3, 0, 0.5, m => Par90(m, x => x.PassesDecisives)), // Création.
            new Critere("buts90", "Buts par 90 min", 2, 0, 0.4, m => Par90(m, x => x.Buts)), // Finition.
        },
        _ => new[] // Grille des attaquants (ailiers et avant-centres).
        {
            new Critere("buts90", "Buts par 90 min", 5, 0, 1.0, m => Par90(m, x => x.Buts)), // Le modèle ne sépare pas encore les penaltys : limite notée dans la documentation.
            new Critere("tirsCadres90", "Tirs cadrés par 90 min", 3, 0, 3, m => Par90(m, x => x.TirsCadres)), // Qualité d'occasion.
            new Critere("passesDecisives90", "Passes décisives par 90 min", 3, 0, 0.5, m => Par90(m, x => x.PassesDecisives)), // Création.
            new Critere("duelsGagnes", "Duels gagnés (%)", 1, 35, 60, m => Pourcentage(m, x => x.DuelsGagnes, x => x.DuelsTentes)), // Activité sans ballon.
        },
    };

    private static double NormaliserSur100(double valeur, double bas, double haut) // Ramène une valeur sur 0 à 100 entre deux bornes fixes.
        => Math.Clamp((valeur - bas) / (haut - bas), 0.0, 1.0) * 100.0; // Exemple : 0,5 but/90 entre 0 et 1 donne 50.

    public static IReadOnlyList<LigneClassement> Calculer(IEnumerable<ReleveMatch> releves, FiltreClassement filtre, ParametresClassement? parametres = null) // Point d'entrée du calcul.
    {
        var reglages = parametres ?? new ParametresClassement(); // Applique les seuils par défaut si rien n'est fourni.
        var retenus = releves.Where(releve => // Applique tous les filtres demandés.
            (filtre.EquipeId is null || releve.EquipeId == filtre.EquipeId) // Classement interne : seulement les matchs pour cette équipe.
            && (filtre.Poste is null || releve.PosteJoue == filtre.Poste) // Seulement le poste demandé.
            && (filtre.Saison is null || releve.Saison == filtre.Saison) // Saison demandée.
            && (filtre.Competition is null || releve.Competition == filtre.Competition) // Compétition demandée.
            && (filtre.Categorie is null || releve.Categorie == filtre.Categorie) // Catégorie d'âge demandée.
            && (filtre.DebutUtc is null || releve.DateUtc >= filtre.DebutUtc) // Début de période inclus.
            && (filtre.FinUtc is null || releve.DateUtc <= filtre.FinUtc)).ToList(); // Fin de période incluse.

        var lignes = new List<LigneClassement>(); // Accumule une ligne par joueur.
        foreach (var groupe in retenus.GroupBy(releve => releve.JoueurId)) // Un joueur est évalué sur tous ses matchs filtrés.
        {
            var matchs = groupe.OrderBy(releve => releve.DateUtc).ToList(); // Ordre chronologique pour retrouver l'équipe la plus récente.
            var posteRetenu = matchs.GroupBy(releve => releve.PosteJoue).OrderByDescending(poste => poste.Sum(releve => releve.MinutesJouees)).ThenBy(poste => (int)poste.Key).First().Key; // Poste le plus joué.
            var matchsDuPoste = matchs.Where(releve => releve.PosteJoue == posteRetenu).ToList(); // La grille ne mélange pas deux postes.
            var minutes = matchsDuPoste.Sum(releve => releve.MinutesJouees); // Temps de jeu total sur la période.
            var grille = GrillePour(FamillePour(posteRetenu)); // Critères et pondérations du rôle.
            var details = new List<DetailCritere>(); // Détail affichable du calcul.
            double sommePonderee = 0, poidsMesure = 0; // Cumuls pour la moyenne pondérée.
            foreach (var critere in grille) // Évalue chaque critère de la grille.
            {
                var valeur = minutes > 0 ? critere.Mesure(matchsDuPoste) : null; // Temps de jeu nul : aucune valeur calculable.
                double? sousScore = valeur.HasValue ? Math.Round(NormaliserSur100(valeur.Value, critere.Bas, critere.Haut), 2) : null; // Note sur 100 ou inconnue.
                if (sousScore.HasValue) { sommePonderee += sousScore.Value * critere.Poids; poidsMesure += critere.Poids; } // Seuls les critères mesurés comptent.
                details.Add(new DetailCritere(critere.Code, critere.Libelle, critere.Poids, valeur.HasValue ? Math.Round(valeur.Value, 3) : null, sousScore)); // Conserve le détail.
            }

            var couverture = Math.Round(poidsMesure / grille.Sum(critere => critere.Poids), 3); // Part du poids total réellement mesurée.
            var scoreCalculable = minutes > 0 && couverture >= reglages.CouvertureMinimale && poidsMesure > 0; // Évite un score fondé sur trop peu de critères.
            double? score = scoreCalculable ? Math.Round(sommePonderee / poidsMesure, 2) : null; // Moyenne pondérée renormalisée sur les critères mesurés.
            var statut = score is null ? StatutIndisponible : minutes < reglages.MinutesMinimumDefinitif ? StatutProvisoire : StatutDefinitif; // Détermine la fiabilité.
            var derniere = matchsDuPoste[^1]; // Match le plus récent pour afficher l'équipe actuelle.
            lignes.Add(new LigneClassement(null, groupe.Key, derniere.Prenom, derniere.Nom, derniere.EquipeId, derniere.NomEquipe, posteRetenu, matchsDuPoste.Count, minutes, score, statut, couverture, details)); // Ajoute la ligne sans rang.
        }

        var ordonnees = lignes // Trie : définitifs avant provisoires, puis score, minutes et nom.
            .OrderBy(ligne => ligne.Statut == StatutDefinitif ? 0 : ligne.Statut == StatutProvisoire ? 1 : 2) // Un score fondé sur peu de minutes ne passe pas devant un score fiable.
            .ThenByDescending(ligne => ligne.Score ?? -1) // Meilleur score d'abord.
            .ThenByDescending(ligne => ligne.Minutes) // À score égal, l'échantillon le plus large précède.
            .ThenBy(ligne => ligne.Nom, StringComparer.Ordinal).ThenBy(ligne => ligne.Prenom, StringComparer.Ordinal).ThenBy(ligne => ligne.JoueurId) // Ordre stable et reproductible.
            .ToList(); // Matérialise la liste triée.

        var resultat = new List<LigneClassement>(); // Liste finale avec les rangs.
        for (var indice = 0; indice < ordonnees.Count; indice++) // Attribue les rangs en conservant les égalités.
        {
            var ligne = ordonnees[indice]; // Ligne en cours.
            if (ligne.Score is null) { resultat.Add(ligne); continue; } // Sans score, pas de rang.
            var precedente = indice > 0 ? resultat[indice - 1] : null; // Ligne précédemment classée.
            var egalite = precedente?.Rang is not null && precedente.Score == ligne.Score && precedente.Statut == ligne.Statut && precedente.Minutes == ligne.Minutes; // Même score, statut et minutes : même rang.
            resultat.Add(ligne with { Rang = egalite ? precedente!.Rang : indice + 1 }); // Rang « 1, 2, 2, 4 » en cas d'égalité.
        }

        return resultat; // Retourne le classement complet.
    }
}
