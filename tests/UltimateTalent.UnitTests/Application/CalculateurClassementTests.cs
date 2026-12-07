using UltimateTalent.Application.Classement; // Fournit le calcul testé.
using UltimateTalent.Domain.Common; // Fournit l'exception métier.
using UltimateTalent.Domain.Entities; // Fournit la participation à valider.
using UltimateTalent.Domain.Enums; // Fournit les postes.

namespace UltimateTalent.UnitTests.Application; // Regroupe les tests de l'application.

public sealed class CalculateurClassementTests // Vérifie le classement avec des chiffres calculés à la main.
{
    private static readonly Guid EquipeMavelle = Guid.Parse("00000000-0000-0000-0000-0000000000a1"); // Équipe fictive A.
    private static readonly Guid EquipeNoria = Guid.Parse("00000000-0000-0000-0000-0000000000a2"); // Équipe fictive B.

    private static ReleveMatch Releve(Guid joueurId, string nom, Guid equipeId, int numeroMatch, int minutes, int? buts, int? tirsCadres, int? passesDecisives, int? duelsTentes, int? duelsGagnes, PlayerPosition poste = PlayerPosition.RightWinger) // Fabrique un relevé d'attaquant.
        => new(joueurId, "Prénom", nom, "Seniors", equipeId, equipeId == EquipeMavelle ? "Étoile de Mavelle FC" : "Racing de Noria", poste, // Identité et équipe.
            Guid.NewGuid(), new DateTime(2026, 10, 1, 15, 0, 0, DateTimeKind.Utc).AddDays(numeroMatch * 7), "2026/2027", "Championnat de démonstration", // Contexte du match.
            minutes, buts, passesDecisives, null, tirsCadres, duelsTentes, duelsGagnes, null, null, null, null); // Indicateurs : tirs, passes et arrêts non relevés.

    private static List<ReleveMatch> NolanSurDeuxMatchs(Guid identifiant) => new() // Exemple métier : un ailier sur deux matchs complets.
    {
        Releve(identifiant, "Avelis", EquipeMavelle, 0, 90, 1, 2, 0, 10, 4), // Match 1 : 1 but, 2 tirs cadrés, 4 duels sur 10.
        Releve(identifiant, "Avelis", EquipeMavelle, 1, 90, 0, 1, 1, 10, 6), // Match 2 : 0 but, 1 tir cadré, 1 passe décisive, 6 duels sur 10.
    };

    [Fact] // Vérifie la formule complète.
    public void Score_ailier_correspond_au_calcul_a_la_main() // Chiffres : voir le détail ci-dessous.
    {
        var identifiant = Guid.NewGuid(); // Identifiant du joueur testé.
        var ligne = CalculateurClassement.Calculer(NolanSurDeuxMatchs(identifiant), new FiltreClassement()).Single(); // Calcule le classement d'un seul joueur.

        // Buts/90 = 0,5 → 50 (poids 5) ; tirs cadrés/90 = 1,5 → 50 (poids 3) ; passes décisives/90 = 0,5 → 100 (poids 3) ; duels 10/20 = 50 % → 60 (poids 1).
        // Score = (250 + 150 + 300 + 60) / 12 = 63,33.
        Assert.Equal(63.33, ligne.Score); // Compare au résultat calculé à la main.
        Assert.Equal(180, ligne.Minutes); // Deux matchs de 90 minutes.
        Assert.Equal(CalculateurClassement.StatutProvisoire, ligne.Statut); // 180 min < 270 min : échantillon trop faible.
        Assert.Equal(1, ligne.Rang); // Seul joueur : premier rang.
    }

    [Fact] // Vérifie le cas d'un joueur resté sur le banc.
    public void Temps_de_jeu_nul_donne_un_statut_indisponible_sans_division_par_zero() // Aucun score ni rang.
    {
        var releves = new List<ReleveMatch> { Releve(Guid.NewGuid(), "Remplaçant", EquipeMavelle, 0, 0, 0, 0, 0, 0, 0) }; // Zéro minute jouée.
        var ligne = CalculateurClassement.Calculer(releves, new FiltreClassement()).Single(); // Calcule la ligne.
        Assert.Null(ligne.Score); // Pas de score.
        Assert.Null(ligne.Rang); // Pas de rang.
        Assert.Equal(CalculateurClassement.StatutIndisponible, ligne.Statut); // Statut explicite.
    }

    [Fact] // Vérifie la différence entre inconnu et zéro.
    public void Valeur_inconnue_est_ignoree_et_zero_mesure_est_conserve() // Les duels absents réduisent la couverture sans pénaliser.
    {
        var releves = new List<ReleveMatch> // Un joueur sans relevé de duels.
        {
            Releve(Guid.NewGuid(), "Avelis", EquipeMavelle, 0, 90, 1, 2, 0, null, null), // Match 1.
            Releve(Guid.NewGuid(), "Zero", EquipeNoria, 0, 90, 0, 0, 0, 5, 0), // Joueur mesuré à zéro partout.
        };
        var lignes = CalculateurClassement.Calculer(releves, new FiltreClassement()); // Calcule les deux joueurs.
        var sansDuels = lignes.Single(ligne => ligne.Nom == "Avelis"); // Joueur dont les duels sont inconnus.
        var zero = lignes.Single(ligne => ligne.Nom == "Zero"); // Joueur dont tout est mesuré à zéro.

        Assert.Equal(0.917, sansDuels.Couverture); // Poids mesuré 11 sur 12.
        Assert.Null(sansDuels.Details.Single(detail => detail.Code == "duelsGagnes").SousScore); // Inconnu reste null.
        // Buts/90 = 1 → 100 (×5) ; tirs cadrés/90 = 2 → 66,67 (×3) ; passes décisives = 0 → 0 : (500 + 200,01 + 0) / 11 = 63,64.
        Assert.Equal(63.64, sansDuels.Score); // Score renormalisé sur les critères mesurés.
        Assert.Equal(0.0, zero.Score); // Un zéro mesuré donne bien une note nulle, pas « inconnu ».
    }

    [Fact] // Vérifie qu'un score ne repose pas sur trop peu de critères.
    public void Couverture_insuffisante_donne_un_statut_indisponible() // Seuls les duels (poids 1 sur 12) sont mesurés.
    {
        var releves = new List<ReleveMatch> { Releve(Guid.NewGuid(), "Partiel", EquipeMavelle, 0, 90, null, null, null, 10, 5) }; // Un seul indicateur renseigné.
        var ligne = CalculateurClassement.Calculer(releves, new FiltreClassement()).Single(); // Calcule la ligne.
        Assert.Null(ligne.Score); // Couverture 8 % < 50 %.
        Assert.Equal(CalculateurClassement.StatutIndisponible, ligne.Statut); // Pas de score affiché.
    }

    [Fact] // Vérifie les égalités.
    public void Scores_egaux_partagent_le_meme_rang() // Rangs attendus : 1, 1, 3.
    {
        var releves = new List<ReleveMatch>(); // Accumule trois joueurs.
        releves.AddRange(NolanSurDeuxMatchs(Guid.Parse("00000000-0000-0000-0000-000000000001")).Select(r => r with { Nom = "Aaron" })); // Premier joueur.
        releves.AddRange(NolanSurDeuxMatchs(Guid.Parse("00000000-0000-0000-0000-000000000002")).Select(r => r with { Nom = "Bastien" })); // Même performance.
        releves.Add(Releve(Guid.Parse("00000000-0000-0000-0000-000000000003"), "Cyril", EquipeNoria, 0, 90, 0, 0, 0, 10, 2)); // Joueur plus faible.
        var lignes = CalculateurClassement.Calculer(releves, new FiltreClassement()); // Calcule le classement.
        Assert.Equal(new int?[] { 1, 1, 3 }, lignes.Select(ligne => ligne.Rang).ToArray()); // Égalité puis saut de rang.
        Assert.Equal(new[] { "Aaron", "Bastien", "Cyril" }, lignes.Select(ligne => ligne.Nom).ToArray()); // Ordre alphabétique stable entre égaux.
    }

    [Fact] // Vérifie classement interne et interclubs pour les mêmes joueurs.
    public void Classement_interne_et_interclubs_utilisent_les_memes_criteres() // Le filtre d'équipe restreint seulement la population.
    {
        var nolan = Guid.Parse("00000000-0000-0000-0000-000000000001"); // Ailier de Mavelle.
        var rayan = Guid.Parse("00000000-0000-0000-0000-000000000002"); // Ailier de Noria.
        var releves = NolanSurDeuxMatchs(nolan).Concat(NolanSurDeuxMatchs(rayan).Select(r => r with { Nom = "Solven", EquipeId = EquipeNoria, NomEquipe = "Racing de Noria" })).ToList(); // Deux équipes.
        var interclubs = CalculateurClassement.Calculer(releves, new FiltreClassement(Poste: PlayerPosition.RightWinger)); // Tous les clubs.
        var interne = CalculateurClassement.Calculer(releves, new FiltreClassement(EquipeId: EquipeMavelle, Poste: PlayerPosition.RightWinger)); // Mavelle seulement.
        Assert.Equal(2, interclubs.Count); // Deux joueurs comparés.
        Assert.Single(interne); // Un seul joueur dans l'équipe.
        Assert.Equal(interclubs.Single(l => l.JoueurId == nolan).Score, interne.Single().Score); // Même score dans les deux vues.
    }

    [Fact] // Vérifie le recalcul après modification.
    public void Modifier_un_match_change_le_score_au_recalcul() // Corriger un but modifie le classement.
    {
        var identifiant = Guid.NewGuid(); // Joueur testé.
        var avant = CalculateurClassement.Calculer(NolanSurDeuxMatchs(identifiant), new FiltreClassement()).Single().Score; // Score initial.
        var corrige = NolanSurDeuxMatchs(identifiant); // Copie à corriger.
        corrige[1] = corrige[1] with { Buts = 2 }; // Correction : 2 buts au lieu de 0 au deuxième match.
        var apres = CalculateurClassement.Calculer(corrige, new FiltreClassement()).Single().Score; // Score recalculé.
        // Buts/90 passe à 1,0 → 100 : (500 + 150 + 300 + 60) / 12 = 84,17.
        Assert.Equal(84.17, apres); // Résultat calculé à la main.
        Assert.True(apres > avant); // Le classement reflète la correction.
    }

    [Fact] // Vérifie les filtres de contexte.
    public void Filtre_de_saison_exclut_les_autres_matchs() // Un filtre sans correspondance vide le classement.
    {
        var lignes = CalculateurClassement.Calculer(NolanSurDeuxMatchs(Guid.NewGuid()), new FiltreClassement(Saison: "2025/2026")); // Saison absente des données.
        Assert.Empty(lignes); // Aucun joueur retenu.
    }

    [Fact] // Vérifie la validation de saisie du domaine.
    public void Participation_refuse_des_tirs_cadres_superieurs_aux_tirs() // Incohérence de saisie.
    {
        var match = new MatchFootball { Id = Guid.NewGuid(), EquipeDomicileId = EquipeMavelle, EquipeExterieureId = EquipeNoria }; // Rencontre fictive.
        var participation = new ParticipationMatch(match, Guid.NewGuid(), EquipeMavelle, PlayerPosition.Striker, 90) { Tirs = 2, TirsCadres = 3 }; // 3 cadrés pour 2 tirs.
        Assert.Throws<DomainException>(() => participation.VerifierCoherence()); // La cohérence est refusée.
    }
}
