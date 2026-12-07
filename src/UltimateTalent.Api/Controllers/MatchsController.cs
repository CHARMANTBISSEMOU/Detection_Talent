using Microsoft.AspNetCore.Mvc; // Fournit les attributs et réponses HTTP des contrôleurs.
using Microsoft.EntityFrameworkCore; // Exécute les lectures et écritures dans PostgreSQL.
using UltimateTalent.Api.Securite; // Vérifie l'autorisation sur toutes les routes d'écriture.
using UltimateTalent.Domain.Common; // Intercepte les erreurs de cohérence métier (DomainException).
using UltimateTalent.Domain.Entities; // Accède aux entités MatchFootball et ParticipationMatch.
using UltimateTalent.Domain.Enums; // Convertit et valide le poste joué.
using UltimateTalent.Infrastructure.Persistence; // Fournit le contexte EF Core.
using UltimateTalent.Shared.Contracts; // Partage les contrats de saisie avec l'application Desktop.

namespace UltimateTalent.Api.Controllers; // Regroupe les points d'entrée HTTP de l'API.

[ApiController] // Active la validation automatique des requêtes JSON.
[Route("api/v1/matchs")] // Regroupe la lecture et la saisie des rencontres sous une route versionnée.
public sealed class MatchsController(UltimateTalentDbContext baseDeDonnees, IConfiguration configuration, IHostEnvironment environnement) : ControllerBase // Injecte le contexte et l'environnement.
{
    [HttpGet] // Retourne la liste des rencontres de la plus récente à la plus ancienne.
    public async Task<IReadOnlyList<MatchResume>> LireMatchs(CancellationToken annulation) // Permet de choisir un match à consulter ou corriger.
    {
        var equipes = await baseDeDonnees.Equipes.AsNoTracking().ToDictionaryAsync(equipe => equipe.Id, equipe => equipe.Nom, annulation); // Charge les noms des équipes en mémoire.
        var compteurs = await baseDeDonnees.Participations.AsNoTracking().GroupBy(participation => participation.MatchId) // Compte les fiches déjà saisies par match.
            .Select(groupe => new { MatchId = groupe.Key, Total = groupe.Count() }).ToDictionaryAsync(entree => entree.MatchId, entree => entree.Total, annulation); // Indexe par identifiant de match.
        var matchs = await baseDeDonnees.Matchs.AsNoTracking().OrderByDescending(match => match.DateUtc).ThenBy(match => match.Id).ToListAsync(annulation); // Trie les rencontres.
        return matchs.Select(match => new MatchResume( // Construit le résumé lisible par l'écran de saisie.
            match.Id, match.DateUtc, match.Saison, match.Competition, match.Statut, // Date, contexte et état.
            match.EquipeDomicileId, equipes.GetValueOrDefault(match.EquipeDomicileId, "Équipe inconnue"), // Équipe domicile.
            match.EquipeExterieureId, equipes.GetValueOrDefault(match.EquipeExterieureId, "Équipe inconnue"), // Équipe extérieure.
            match.ButsDomicile, match.ButsExterieur, compteurs.GetValueOrDefault(match.Id, 0))).ToList(); // Score et volume saisi.
    }

    [HttpGet("{matchId:guid}")] // Retourne le détail complet d'une rencontre et de toutes ses participations.
    public async Task<ActionResult<DetailMatchSaisie>> LireDetailMatch(Guid matchId, CancellationToken annulation) // Alimente le formulaire entraîneur.
    {
        var match = await baseDeDonnees.Matchs.AsNoTracking().SingleOrDefaultAsync(rencontre => rencontre.Id == matchId, annulation); // Recherche la rencontre demandée.
        if (match is null) return NotFound("Rencontre introuvable."); // Renvoie 404 si l'identifiant n'existe pas.

        var equipes = await baseDeDonnees.Equipes.AsNoTracking() // Charge uniquement les deux équipes de la rencontre.
            .Where(equipe => equipe.Id == match.EquipeDomicileId || equipe.Id == match.EquipeExterieureId) // Limite aux deux adversaires.
            .ToDictionaryAsync(equipe => equipe.Id, equipe => equipe.Nom, annulation); // Associe chaque identifiant à son nom.
        var nomDomicile = equipes.GetValueOrDefault(match.EquipeDomicileId, "Domicile"); // Nom lisible de l'équipe qui reçoit.
        var nomExterieur = equipes.GetValueOrDefault(match.EquipeExterieureId, "Extérieur"); // Nom lisible de l'équipe visiteuse.

        var participationsExistantes = await (from participation in baseDeDonnees.Participations.AsNoTracking() // Lit les fiches déjà saisies sur ce match.
            where participation.MatchId == matchId // Filtre sur la rencontre courante.
            join joueur in baseDeDonnees.PlayerProfiles.AsNoTracking() on participation.JoueurId equals joueur.Id // Récupère le nom et le numéro du joueur.
            select new { participation, joueur }).ToListAsync(annulation); // Exécute la lecture jointe.

        var parJoueur = participationsExistantes.ToDictionary(entree => entree.joueur.Id); // Indexe les participations déjà enregistrées.
        var joueursDesDeuxClubs = await baseDeDonnees.PlayerProfiles.AsNoTracking() // Cherche aussi les joueurs de ces deux clubs pas encore saisis sur ce match.
            .Where(joueur => joueur.CurrentClub == nomDomicile || joueur.CurrentClub == nomExterieur) // Rattache l'effectif courant des deux équipes.
            .OrderBy(joueur => joueur.CurrentClub).ThenBy(joueur => joueur.ShirtNumber).ThenBy(joueur => joueur.LastName).ToListAsync(annulation); // Ordonne par équipe et numéro.

        var fiches = new List<ParticipationMatchEditable>(); // Accumule les lignes modifiables du match.
        foreach (var entree in participationsExistantes.OrderBy(ligne => ligne.participation.EquipeId == match.EquipeDomicileId ? 0 : 1).ThenBy(ligne => ligne.joueur.ShirtNumber).ThenBy(ligne => ligne.joueur.LastName)) // Affiche d'abord domicile puis extérieur.
        {
            var p = entree.participation; // Raccourci vers la participation enregistrée.
            var nomEquipe = equipes.GetValueOrDefault(p.EquipeId, entree.joueur.CurrentClub); // Nom de l'équipe représentée ce jour-là.
            fiches.Add(new ParticipationMatchEditable(p.JoueurId, entree.joueur.FirstName, entree.joueur.LastName, entree.joueur.ShirtNumber, p.EquipeId, nomEquipe, p.PosteJoue.ToString(), p.MinutesJouees, p.Buts, p.PassesDecisives, p.Tirs, p.TirsCadres, p.DuelsTentes, p.DuelsGagnes, p.PassesTentees, p.PassesReussies, p.ArretsEffectues, p.TirsCadresSubis, p.Provenance)); // Conserve chaque indicateur ou null.
        }

        foreach (var joueur in joueursDesDeuxClubs.Where(profil => !parJoueur.ContainsKey(profil.Id))) // Propose à 0 minute les joueurs de l'effectif non encore saisis.
        {
            var idEquipe = joueur.CurrentClub == nomDomicile ? match.EquipeDomicileId : match.EquipeExterieureId; // Déduit l'équipe correspondante.
            fiches.Add(new ParticipationMatchEditable(joueur.Id, joueur.FirstName, joueur.LastName, joueur.ShirtNumber, idEquipe, joueur.CurrentClub, joueur.PrimaryPosition.ToString(), 0, null, null, null, null, null, null, null, null, null, null, "non saisi")); // Prépare une fiche vierge prête à saisir.
        }

        var resume = new MatchResume(match.Id, match.DateUtc, match.Saison, match.Competition, match.Statut, match.EquipeDomicileId, nomDomicile, match.EquipeExterieureId, nomExterieur, match.ButsDomicile, match.ButsExterieur, participationsExistantes.Count); // Résume l'en-tête du match.
        return new DetailMatchSaisie(resume, fiches); // Retourne le match et ses fiches éditables.
    }

    [HttpPost] // Crée une nouvelle rencontre pour saisir un match supplémentaire.
    public async Task<ActionResult<MatchResume>> CreerMatch([FromBody] RequeteCreationMatch requete, CancellationToken annulation) // Soumis au contrôle d'accès d'écriture.
    {
        if (ControleAccesEcriture.Verifier(HttpContext, configuration, environnement) is { } refus) return refus; // Bloque tout appel non autorisé.
        if (requete.EquipeDomicileId == requete.EquipeExterieureId) return BadRequest("Une équipe ne peut pas jouer contre elle-même."); // Vérifie que les deux adversaires diffèrent.
        if (requete.ButsDomicile < 0 || requete.ButsExterieur < 0) return BadRequest("Un score de match ne peut pas être négatif."); // Refuse un score négatif.

        var equipes = await baseDeDonnees.Equipes.AsNoTracking() // Vérifie l'existence des deux équipes dans PostgreSQL.
            .Where(equipe => equipe.Id == requete.EquipeDomicileId || equipe.Id == requete.EquipeExterieureId) // Cible les deux identifiants fournis.
            .ToDictionaryAsync(equipe => equipe.Id, equipe => equipe.Nom, annulation); // Charge leurs noms.
        if (equipes.Count != 2) return NotFound("L'une des équipes sélectionnées est introuvable."); // Refuse la création si une équipe manque.

        var nouveauMatch = new MatchFootball // Instancie la nouvelle rencontre.
        {
            Id = Guid.NewGuid(), // Attribue un identifiant unique à la rencontre créée.
            EquipeDomicileId = requete.EquipeDomicileId, // Enregistre l'équipe qui reçoit.
            EquipeExterieureId = requete.EquipeExterieureId, // Enregistre l'équipe visiteuse.
            DateUtc = requete.DateUtc.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(requete.DateUtc, DateTimeKind.Utc) : requete.DateUtc.ToUniversalTime(), // Normalise la date en UTC.
            Saison = string.IsNullOrWhiteSpace(requete.Saison) ? "2026/2027" : requete.Saison.Trim(), // Applique la saison fournie ou celle de référence.
            Competition = string.IsNullOrWhiteSpace(requete.Competition) ? "Championnat de démonstration" : requete.Competition.Trim(), // Applique la compétition fournie.
            ButsDomicile = requete.ButsDomicile, // Conserve le score domicile (ou null si non joué).
            ButsExterieur = requete.ButsExterieur, // Conserve le score extérieur (ou null si non joué).
            Statut = string.IsNullOrWhiteSpace(requete.Statut) ? "Termine" : requete.Statut.Trim(), // Enregistre le statut de la rencontre.
        };
        baseDeDonnees.Matchs.Add(nouveauMatch); // Ajoute le match au contexte EF Core.
        await baseDeDonnees.SaveChangesAsync(annulation); // Persiste immédiatement dans PostgreSQL.
        return CreatedAtAction(nameof(LireDetailMatch), new { matchId = nouveauMatch.Id }, new MatchResume(nouveauMatch.Id, nouveauMatch.DateUtc, nouveauMatch.Saison, nouveauMatch.Competition, nouveauMatch.Statut, nouveauMatch.EquipeDomicileId, equipes[nouveauMatch.EquipeDomicileId], nouveauMatch.EquipeExterieureId, equipes[nouveauMatch.EquipeExterieureId], nouveauMatch.ButsDomicile, nouveauMatch.ButsExterieur, 0)); // Retourne le match créé.
    }

    [HttpPut("{matchId:guid}")] // Met à jour le score ou le statut d'une rencontre existante.
    public async Task<ActionResult<MatchResume>> MettreAJourMatch(Guid matchId, [FromBody] RequeteMiseAJourMatch requete, CancellationToken annulation) // Permet de corriger le score officiel.
    {
        if (ControleAccesEcriture.Verifier(HttpContext, configuration, environnement) is { } refus) return refus; // Vérifie l'autorisation d'écriture.
        if (requete.ButsDomicile < 0 || requete.ButsExterieur < 0) return BadRequest("Un score de match ne peut pas être négatif."); // Refuse un score négatif.

        var match = await baseDeDonnees.Matchs.SingleOrDefaultAsync(rencontre => rencontre.Id == matchId, annulation); // Charge l'entité suivie par EF Core.
        if (match is null) return NotFound("Rencontre introuvable."); // Signale un identifiant absent.

        match.ButsDomicile = requete.ButsDomicile; // Applique le nouveau score domicile.
        match.ButsExterieur = requete.ButsExterieur; // Applique le nouveau score extérieur.
        if (!string.IsNullOrWhiteSpace(requete.Statut)) match.Statut = requete.Statut.Trim(); // Met à jour le statut s'il est fourni.
        await baseDeDonnees.SaveChangesAsync(annulation); // Enregistre la modification dans PostgreSQL.

        var equipes = await baseDeDonnees.Equipes.AsNoTracking().Where(equipe => equipe.Id == match.EquipeDomicileId || equipe.Id == match.EquipeExterieureId).ToDictionaryAsync(equipe => equipe.Id, equipe => equipe.Nom, annulation); // Relit les noms d'équipes.
        var totalParticipations = await baseDeDonnees.Participations.CountAsync(participation => participation.MatchId == matchId, annulation); // Recompte les participations liées.
        return new MatchResume(match.Id, match.DateUtc, match.Saison, match.Competition, match.Statut, match.EquipeDomicileId, equipes.GetValueOrDefault(match.EquipeDomicileId, "Domicile"), match.EquipeExterieureId, equipes.GetValueOrDefault(match.EquipeExterieureId, "Extérieur"), match.ButsDomicile, match.ButsExterieur, totalParticipations); // Retourne l'état mis à jour.
    }

    [HttpPut("{matchId:guid}/participations")] // Crée ou corrige la fiche individuelle d'un joueur sur un match donné.
    public async Task<ActionResult<ParticipationMatchEditable>> EnregistrerParticipation(Guid matchId, [FromBody] RequeteSaisieParticipation requete, CancellationToken annulation) // Déclenche un recalcul immédiat lors des prochaines lectures du classement.
    {
        if (ControleAccesEcriture.Verifier(HttpContext, configuration, environnement) is { } refus) return refus; // Exige un accès autorisé.
        if (!Enum.TryParse<PlayerPosition>(requete.PosteJoue, ignoreCase: true, out var posteJoue) || posteJoue == PlayerPosition.Unspecified) // Vérifie la validité du poste saisi.
        {
            return BadRequest("Le poste joué est invalide."); // Explique l'erreur de poste au client.
        }

        var match = await baseDeDonnees.Matchs.AsNoTracking().SingleOrDefaultAsync(rencontre => rencontre.Id == matchId, annulation); // Charge la rencontre de référence.
        if (match is null) return NotFound("Rencontre introuvable."); // Refuse la saisie sur un match inexistant.

        var joueur = await baseDeDonnees.PlayerProfiles.AsNoTracking().SingleOrDefaultAsync(profil => profil.Id == requete.JoueurId, annulation); // Vérifie que le joueur existe.
        if (joueur is null) return NotFound("Profil joueur introuvable."); // Refuse un identifiant joueur inconnu.

        var equipe = await baseDeDonnees.Equipes.AsNoTracking().SingleOrDefaultAsync(formation => formation.Id == requete.EquipeId, annulation); // Vérifie l'équipe représentée.
        if (equipe is null) return NotFound("Équipe introuvable."); // Refuse une équipe absente.

        try // Intercepte les violations des règles métier (équipe hors du match, minutes négatives, tirs cadrés > tirs…).
        {
            var participation = await baseDeDonnees.Participations.SingleOrDefaultAsync(ligne => ligne.MatchId == matchId && ligne.JoueurId == requete.JoueurId, annulation); // Cherche l'unique fiche du joueur pour ce match.
            if (participation is null) // Crée la participation s'il s'agit d'une première saisie sur cette rencontre.
            {
                participation = new ParticipationMatch(match, requete.JoueurId, requete.EquipeId, posteJoue, requete.MinutesJouees) { Id = Guid.NewGuid() }; // Vérifie l'équipe et la durée dès la construction.
                baseDeDonnees.Participations.Add(participation); // Ajoute la nouvelle fiche au suivi EF Core.
            }
            else // Corrige la fiche existante sans créer de doublon.
            {
                participation.MettreAJourParticipation(match, requete.EquipeId, posteJoue, requete.MinutesJouees); // Réapplique les contrôles métier sur les nouvelles valeurs.
            }

            participation.Buts = requete.Buts; // Enregistre les buts (null si non relevé, 0 si mesuré sans but).
            participation.PassesDecisives = requete.PassesDecisives; // Enregistre les passes décisives.
            participation.Tirs = requete.Tirs; // Enregistre le total des tirs tentés.
            participation.TirsCadres = requete.TirsCadres; // Enregistre les tirs cadrés.
            participation.DuelsTentes = requete.DuelsTentes; // Enregistre les duels disputés.
            participation.DuelsGagnes = requete.DuelsGagnes; // Enregistre les duels remportés.
            participation.PassesTentees = requete.PassesTentees; // Enregistre les passes tentées.
            participation.PassesReussies = requete.PassesReussies; // Enregistre les passes réussies.
            participation.ArretsEffectues = requete.ArretsEffectues; // Enregistre les arrêts du gardien.
            participation.TirsCadresSubis = requete.TirsCadresSubis; // Enregistre les tirs cadrés subis par le gardien.
            participation.Provenance = string.IsNullOrWhiteSpace(requete.Provenance) ? "saisie entraîneur" : requete.Provenance.Trim(); // Trace la provenance de la modification.
            participation.VerifierCoherence(); // Valide toutes les inégalités entre réussites et tentatives.

            await baseDeDonnees.SaveChangesAsync(annulation); // Persiste la fiche dans PostgreSQL.
            return new ParticipationMatchEditable(participation.JoueurId, joueur.FirstName, joueur.LastName, joueur.ShirtNumber, participation.EquipeId, equipe.Nom, participation.PosteJoue.ToString(), participation.MinutesJouees, participation.Buts, participation.PassesDecisives, participation.Tirs, participation.TirsCadres, participation.DuelsTentes, participation.DuelsGagnes, participation.PassesTentees, participation.PassesReussies, participation.ArretsEffectues, participation.TirsCadresSubis, participation.Provenance); // Retourne la fiche validée.
        }
        catch (DomainException erreurMetier) // Traduit toute règle métier violée en erreur HTTP 400 lisible en français.
        {
            return BadRequest(erreurMetier.Message); // Transmet l'explication exacte à l'utilisateur.
        }
    }
}
