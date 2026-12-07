using UltimateTalent.Domain.Common; // Fournit l'identifiant commun aux entités.
using UltimateTalent.Domain.Enums; // Fournit les postes reconnus dans les profils.

namespace UltimateTalent.Domain.Entities; // Regroupe les objets métier du championnat.

public sealed class Equipe : Entity // Représente une équipe inscrite par un club.
{
    public Guid ClubId { get; set; } // Lie l'équipe à son club propriétaire.
    public string Nom { get; set; } = string.Empty; // Identifie l'équipe à l'écran.
}

public sealed class MatchFootball : Entity // Enregistre une rencontre entre deux équipes.
{
    public Guid EquipeDomicileId { get; set; } // Identifie l'équipe qui reçoit.
    public Guid EquipeExterieureId { get; set; } // Identifie l'équipe visiteuse.
    public DateTime DateUtc { get; set; } // Conserve la date dans le fuseau de référence UTC.
    public string Saison { get; set; } = string.Empty; // Permet de filtrer les rencontres par saison.
    public string Competition { get; set; } = string.Empty; // Indique le championnat ou le tournoi.
    public int? ButsDomicile { get; set; } // Une valeur vide indique que le score est indisponible.
    public int? ButsExterieur { get; set; } // Zéro représente un score mesuré sans but.
    public string Statut { get; set; } = "Termine"; // Indique l'état de la rencontre (« Planifie » ou « Termine »).
}

public sealed class ParticipationMatch : Entity // Enregistre ce qu'un joueur a fait pendant une rencontre.
{
    public Guid MatchId { get; private set; } // Relie la performance à sa rencontre.
    public Guid JoueurId { get; private set; } // Relie la performance au profil du joueur.
    public Guid EquipeId { get; private set; } // Mémorise l'équipe représentée ce jour-là.
    public PlayerPosition PosteJoue { get; private set; } // Permet le classement selon le rôle réellement joué.
    public int MinutesJouees { get; private set; } // Sert de dénominateur pour les taux par 90 minutes.
    public int? Buts { get; set; } // Distingue zéro but d'un relevé absent.
    public int? PassesDecisives { get; set; } // Conserve le nombre de passes décisives relevées.
    public int? Tirs { get; set; } // Nombre de tirs tentés ; vide si non relevé, zéro si mesuré sans tir.
    public int? TirsCadres { get; set; } // Nombre de tirs cadrés ; ne dépasse jamais le nombre de tirs.
    public int? DuelsTentes { get; set; } // Nombre de duels disputés ; sert de dénominateur au taux de duels gagnés.
    public int? DuelsGagnes { get; set; } // Nombre de duels remportés ; ne dépasse jamais les duels tentés.
    public int? PassesTentees { get; set; } // Nombre de passes tentées ; sert de dénominateur à la précision de passe.
    public int? PassesReussies { get; set; } // Nombre de passes réussies ; ne dépasse jamais les passes tentées.
    public int? ArretsEffectues { get; set; } // Nombre d'arrêts d'un gardien ; vide pour un joueur de champ non relevé.
    public int? TirsCadresSubis { get; set; } // Nombre de tirs cadrés face au gardien ; dénominateur du taux d'arrêts.
    public string? Provenance { get; set; } // Origine de la saisie (ex. « démonstration », « saisie entraîneur »).

    public void VerifierCoherence() // Contrôle les relations entre totaux et tentatives avant l'enregistrement.
    {
        if (TirsCadres > Tirs) throw new DomainException("Les tirs cadrés ne peuvent pas dépasser les tirs."); // Un tir cadré est d'abord un tir.
        if (DuelsGagnes > DuelsTentes) throw new DomainException("Les duels gagnés ne peuvent pas dépasser les duels tentés."); // Impossible de gagner plus que disputé.
        if (PassesReussies > PassesTentees) throw new DomainException("Les passes réussies ne peuvent pas dépasser les passes tentées."); // Même règle pour les passes.
        if (ArretsEffectues > TirsCadresSubis) throw new DomainException("Les arrêts ne peuvent pas dépasser les tirs cadrés subis."); // Un arrêt répond à un tir cadré.
        if (new[] { Buts, PassesDecisives, Tirs, TirsCadres, DuelsTentes, DuelsGagnes, PassesTentees, PassesReussies, ArretsEffectues, TirsCadresSubis }.Any(valeur => valeur < 0)) // Cherche une valeur négative.
        {
            throw new DomainException("Les indicateurs d'un match ne peuvent pas être négatifs."); // Une absence se note null, pas -1.
        }
    }

    private ParticipationMatch() { } // Permet à EF Core de charger les participations enregistrées.

    public ParticipationMatch(MatchFootball match, Guid joueurId, Guid equipeId, PlayerPosition posteJoue, int minutesJouees) // Vérifie les données à la création.
    {
        MatchId = match.Id; // Enregistre l'identifiant de la rencontre validée.
        MettreAJourParticipation(match, equipeId, posteJoue, minutesJouees); // Applique les contrôles d'équipe et de durée.
        JoueurId = joueurId; // Conserve la référence du profil joueur.
    }

    public void MettreAJourParticipation(MatchFootball match, Guid equipeId, PlayerPosition posteJoue, int minutesJouees) // Autorise la correction d'une fiche par un entraîneur.
    {
        if (equipeId != match.EquipeDomicileId && equipeId != match.EquipeExterieureId) // Contrôle que l'équipe joue ce match.
        {
            throw new DomainException("L'équipe du joueur doit participer au match."); // Signale une association incohérente.
        }

        if (minutesJouees < 0) // Empêche une durée négative et laisse la place aux prolongations.
        {
            throw new DomainException("Les minutes jouées doivent être positives ou nulles."); // Explique le rejet de la saisie.
        }

        EquipeId = equipeId; // Conserve l'équipe représentée pour l'historique.
        PosteJoue = posteJoue; // Conserve le poste occupé pendant ce match.
        MinutesJouees = minutesJouees; // Conserve la durée validée.
    }
}
