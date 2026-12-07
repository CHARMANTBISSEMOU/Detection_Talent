using Microsoft.EntityFrameworkCore; // Permet d'inspecter le modèle EF Core sans serveur externe.
using UltimateTalent.Application.Classement; // Fournit le calculateur de classement par famille de rôle.
using UltimateTalent.Domain.Common; // Fournit DomainException pour vérifier les rejets métier.
using UltimateTalent.Domain.Entities; // Fournit MatchFootball, ParticipationMatch, ClipVideo et AnnotationVideo.
using UltimateTalent.Domain.Enums; // Fournit les postes sportifs.
using UltimateTalent.Infrastructure.Persistence; // Fournit UltimateTalentDbContext pour les contrôles d'intégrité.

namespace UltimateTalent.UnitTests.Domain; // Regroupe les tests métier de saisie de match et d'analyse vidéo.

public sealed class MatchEtVideoTests // Couvre la saisie entraîneur, les grilles de gardien/défenseur et la validation vidéo.
{
    private static readonly Guid EquipeMavelle = Guid.Parse("00000000-0000-0000-0000-000000000101"); // Étoile de Mavelle FC.
    private static readonly Guid EquipeNoria = Guid.Parse("00000000-0000-0000-0000-000000000102"); // Racing de Noria.
    private static readonly Guid EquipeBelrive = Guid.Parse("00000000-0000-0000-0000-000000000103"); // Union de Belrive (hors du match Mavelle-Noria).

    [Fact] // Vérifie qu'un entraîneur peut corriger la durée et le poste sur une équipe engagée.
    public void Correction_participation_met_a_jour_les_minutes_et_refuse_une_equipe_absente_du_match() // Règle d'appartenance au match.
    {
        var match = new MatchFootball { Id = Guid.NewGuid(), EquipeDomicileId = EquipeMavelle, EquipeExterieureId = EquipeNoria }; // Rencontre Mavelle - Noria.
        var participation = new ParticipationMatch(match, Guid.NewGuid(), EquipeMavelle, PlayerPosition.RightWinger, 75); // Sortie initialement notée à la 75e.

        participation.MettreAJourParticipation(match, EquipeMavelle, PlayerPosition.LeftWinger, 90); // L'entraîneur corrige : match complet à gauche.
        Assert.Equal(90, participation.MinutesJouees); // La durée corrigée est bien conservée.
        Assert.Equal(PlayerPosition.LeftWinger, participation.PosteJoue); // Le poste réellement joué est mis à jour.

        Assert.Throws<DomainException>(() => participation.MettreAJourParticipation(match, EquipeBelrive, PlayerPosition.LeftWinger, 90)); // Belrive ne joue pas ce match.
        Assert.Throws<DomainException>(() => participation.MettreAJourParticipation(match, EquipeMavelle, PlayerPosition.LeftWinger, -5)); // Une durée négative est interdite.
    }

    [Fact] // Vérifie toutes les contraintes entre réussites et tentatives avant enregistrement.
    public void Coherence_indicateurs_distingue_null_zero_et_rejette_les_depassements() // Garantit des pourcentages compris entre 0 et 100 %.
    {
        var match = new MatchFootball { Id = Guid.NewGuid(), EquipeDomicileId = EquipeMavelle, EquipeExterieureId = EquipeNoria }; // Rencontre support.
        var ficheValide = new ParticipationMatch(match, Guid.NewGuid(), EquipeNoria, PlayerPosition.CenterBack, 90) // Défenseur central observé partiellement.
        {
            Buts = 0, PassesDecisives = null, // Zéro but mesuré, passes décisives non relevées.
            DuelsTentes = 8, DuelsGagnes = 6, // 6 duels gagnés sur 8 tentés : cohérent.
            PassesTentees = 45, PassesReussies = 40, // 40 passes réussies sur 45 : cohérent.
        };
        ficheValide.VerifierCoherence(); // Aucune exception ne doit être levée.

        ficheValide.DuelsGagnes = 9; // 9 duels gagnés pour 8 tentés : incohérent.
        Assert.Throws<DomainException>(() => ficheValide.VerifierCoherence()); // Le domaine bloque l'enregistrement.

        ficheValide.DuelsGagnes = 6; ficheValide.ArretsEffectues = 4; ficheValide.TirsCadresSubis = 3; // Plus d'arrêts que de tirs cadrés subis.
        Assert.Throws<DomainException>(() => ficheValide.VerifierCoherence()); // Le domaine bloque aussi cette incohérence gardien.
    }

    [Fact] // Vérifie le score d'un gardien (Milan Orsel) et le passage au statut définitif dès 270 minutes.
    public void Score_gardien_sur_trois_matchs_atteint_le_statut_definitif_et_correspond_au_calcul_manuel() // Grille Gardien.
    {
        var milan = Guid.NewGuid(); // Identifiant fictif de Milan Orsel.
        var releves = Enumerable.Range(0, 3).Select(numero => new ReleveMatch( // Trois matchs complets = 270 minutes exactes.
            milan, "Milan", "Orsel", "Seniors", EquipeBelrive, "Union de Belrive", PlayerPosition.Goalkeeper, // Identité de gardien.
            Guid.NewGuid(), new DateTime(2026, 10, 3, 15, 0, 0, DateTimeKind.Utc).AddDays(numero * 7), "2026/2027", "Championnat de démonstration", // Dates espacées.
            90, 0, 0, null, null, null, null, 20, 14, 3, 4)).ToList(); // 3 arrêts sur 4 tirs cadrés par match (75 %) et 14/20 passes (70 %).

        var ligne = CalculateurClassement.Calculer(releves, new FiltreClassement(Poste: PlayerPosition.Goalkeeper)).Single(); // Calcule la note du gardien.

        // Taux d'arrêts = 9/12 = 75 % → entre 50 et 90 donne 62,5 (poids 5) ; Arrêts/90 = 3 → entre 0 et 6 donne 50 (poids 3) ; Passes = 70 % → entre 50 et 90 donne 50 (poids 2).
        // Score = (62,5×5 + 50×3 + 50×2) / 10 = (312,5 + 150 + 100) / 10 = 56,25.
        Assert.Equal(56.25, ligne.Score); // Vérifie l'exactitude arithmétique.
        Assert.Equal(270, ligne.Minutes); // Seuil atteint pile à 270 minutes.
        Assert.Equal(CalculateurClassement.StatutDefinitif, ligne.Statut); // Le statut passe de provisoire à définitif.
    }

    [Fact] // Vérifie le cycle complet d'un brouillon d'analyse vidéo jusqu'à la validation ou au rejet humain.
    public void Annotation_video_conserve_le_modele_en_brouillon_puis_accepte_correction_et_validation() // Règle de validation humaine obligatoire.
    {
        var clipId = Guid.NewGuid(); // Extrait vidéo de Nolan Avelis.
        Assert.Throws<DomainException>(() => new AnnotationVideo(clipId, -1, "Centre", "Humaine", AnnotationVideo.StatutValidee)); // Refuse un minutage négatif.
        Assert.Throws<DomainException>(() => new AnnotationVideo(clipId, 4, "   ", "Humaine", AnnotationVideo.StatutValidee)); // Refuse une description vide.

        var brouillon = new AnnotationVideo(clipId, 6, "Passe vers la surface", "SuggestionIa", AnnotationVideo.StatutBrouillon, identiteIncertaine: true, modeleIa: "simulation-locale-v1"); // Proposition IA initiale.
        Assert.Equal(AnnotationVideo.StatutBrouillon, brouillon.StatutValidation); // Reste en brouillon tant qu'un humain n'a pas statué.
        Assert.True(brouillon.IdentiteIncertaine); // Conserve le signalement d'incertitude visuelle.
        Assert.Equal("simulation-locale-v1", brouillon.ModeleIa); // Conserve le modèle pour audit.

        brouillon.AppliquerDecisionHumaine(AnnotationVideo.StatutValidee, "Centre en retrait précis du pied droit", 4); // Le recruteur corrige la seconde et valide.
        Assert.Equal(AnnotationVideo.StatutValidee, brouillon.StatutValidation); // L'annotation devient validée.
        Assert.Equal(4, brouillon.InstantSecondes); // Le minutage corrigé remplace l'estimation initiale.
        Assert.Equal("Centre en retrait précis du pied droit", brouillon.ActionObservee); // Le texte revu est enregistré.
    }

    [Fact] // Vérifie dans EF Core l'unicité (MatchId, JoueurId) et le mappage des tables de clips et d'annotations.
    public void Modele_ef_core_garantit_une_seule_participation_par_joueur_et_mappe_les_clips() // Contrôle structurel PostgreSQL.
    {
        var options = new DbContextOptionsBuilder<UltimateTalentDbContext>().UseNpgsql("Host=localhost;Database=verification_modele;Username=test").Options; // Contexte hors connexion.
        using var contexte = new UltimateTalentDbContext(options); // Construit le modèle EF Core complet.

        var typeParticipation = contexte.Model.FindEntityType(typeof(ParticipationMatch))!; // Récupère la table Participations.
        var indexUnique = typeParticipation.GetIndexes().Any(idx => idx.IsUnique && idx.Properties.Select(p => p.Name).SequenceEqual(new[] { "MatchId", "JoueurId" })); // Cherche la contrainte d'unicité.

        Assert.True(indexUnique); // Impossible d'avoir deux fiches pour le même joueur sur un même match.
        Assert.NotNull(contexte.Model.FindEntityType(typeof(ClipVideo))); // Vérifie la présence de ClipsVideo.
        Assert.NotNull(contexte.Model.FindEntityType(typeof(AnnotationVideo))); // Vérifie la présence d'AnnotationsVideo.
    }
}
