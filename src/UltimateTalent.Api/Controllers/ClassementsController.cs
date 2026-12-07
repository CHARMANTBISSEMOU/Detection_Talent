using Microsoft.AspNetCore.Mvc; // Fournit les routes HTTP et les réponses.
using Microsoft.EntityFrameworkCore; // Exécute les lectures asynchrones dans PostgreSQL.
using UltimateTalent.Api.Securite; // Vérifie la disponibilité des portraits locaux.
using UltimateTalent.Application.Classement; // Utilise le calcul du classement.
using UltimateTalent.Domain.Enums; // Définit les postes acceptés par le filtre.
using UltimateTalent.Infrastructure.Persistence; // Donne accès aux participations.
using UltimateTalent.Shared.Contracts; // Utilise les contrats partagés avec le client.

namespace UltimateTalent.Api.Controllers; // Regroupe les points d'entrée de l'API.

[ApiController] // Valide les paramètres reçus par les routes.
[Route("api/v1/classements")] // Versionne la route de lecture du classement.
public sealed class ClassementsController(UltimateTalentDbContext baseDeDonnees, IConfiguration configuration, IHostEnvironment environnement) : ControllerBase // Reçoit le contexte, la configuration et l'environnement du serveur.
{
    [HttpGet] // Retourne le classement interne (avec equipeId) ou interclubs (sans equipeId).
    public async Task<ActionResult<ReponseClassement>> Lire(Guid? equipeId, PlayerPosition? poste, string? saison, string? competition, string? categorie, DateTime? du, DateTime? au, CancellationToken annulation) // Tous les filtres sont facultatifs.
    {
        if (du.HasValue && au.HasValue && du > au) // Refuse une période inversée.
        {
            return BadRequest("La date de début doit précéder la date de fin."); // Explique l'erreur au client.
        }

        if (equipeId.HasValue && !await baseDeDonnees.Equipes.AnyAsync(equipe => equipe.Id == equipeId.Value, annulation)) // Vérifie que l'équipe existe.
        {
            return NotFound("Équipe inconnue."); // Évite un classement vide trompeur.
        }

        var aujourdHui = DateOnly.FromDateTime(DateTime.UtcNow); // Fixe la date de la règle d'âge pour toute la requête.
        var lignesBrutes = await (from participation in baseDeDonnees.Participations.AsNoTracking() // Lit les performances individuelles.
            join match in baseDeDonnees.Matchs.AsNoTracking() on participation.MatchId equals match.Id // Ajoute le contexte du match.
            join equipe in baseDeDonnees.Equipes.AsNoTracking() on participation.EquipeId equals equipe.Id // Ajoute le nom de l'équipe jouée.
            join joueur in baseDeDonnees.PlayerProfiles.AsNoTracking() on participation.JoueurId equals joueur.Id // Ajoute l'identité du joueur.
            where joueur.IsPublic // Ne classe que les profils publics.
            select new { participation, match, NomEquipe = equipe.Nom, joueur }).ToListAsync(annulation); // Charge les données nécessaires au calcul.

        var releves = lignesBrutes // Convertit en relevés indépendants de la base.
            .Where(ligne => ligne.joueur.CanBeListedPublicly(aujourdHui) && !ligne.joueur.IsMinor(aujourdHui)) // Applique la règle d'accès des fiches.
            .Select(ligne => new ReleveMatch(ligne.joueur.Id, ligne.joueur.FirstName, ligne.joueur.LastName, ligne.joueur.AgeCategory, // Identité et catégorie.
                ligne.participation.EquipeId, ligne.NomEquipe, ligne.participation.PosteJoue, // Équipe et poste du match.
                ligne.match.Id, ligne.match.DateUtc, ligne.match.Saison, ligne.match.Competition, // Contexte du match.
                ligne.participation.MinutesJouees, ligne.participation.Buts, ligne.participation.PassesDecisives, ligne.participation.Tirs, ligne.participation.TirsCadres, // Indicateurs offensifs.
                ligne.participation.DuelsTentes, ligne.participation.DuelsGagnes, ligne.participation.PassesTentees, ligne.participation.PassesReussies, // Indicateurs de réussite.
                ligne.participation.ArretsEffectues, ligne.participation.TirsCadresSubis)); // Indicateurs de gardien.

        var racineMedias = StockageMediasLocal.ObtenirRacine(configuration, environnement); // Localise le dossier des portraits éventuels.
        var infosJoueurs = lignesBrutes.Select(ligne => ligne.joueur).DistinctBy(joueur => joueur.Id) // Garde une entrée unique par joueur.
            .ToDictionary(joueur => joueur.Id, joueur => (Numero: joueur.ShirtNumber, Portrait: StockageMediasLocal.TrouverCheminPortrait(racineMedias, joueur.ProfilePhotoPath, joueur.Id) is not null ? $"api/v1/medias/portraits/{joueur.Id}" : null)); // Associe numéro et portrait.
        var seuilMinutes = configuration.GetValue("Classement:MinutesMinimumDefinitif", 270); // Seuil configurable, 270 par défaut (3 matchs complets).
        var calcul = CalculateurClassement.Calculer(releves, new FiltreClassement(equipeId, poste, saison, competition, categorie, du?.ToUniversalTime(), au?.ToUniversalTime()), new ParametresClassement(seuilMinutes)); // Délègue les règles au calcul testé.
        var lignes = calcul.Select(ligne => // Projette chaque joueur classé vers le contrat partagé.
        {
            infosJoueurs.TryGetValue(ligne.JoueurId, out var meta); // Récupère le numéro de maillot et le portrait éventuel.
            var details = ligne.Details.Select(detail => new DetailCritereResume(detail.Code, detail.Libelle, detail.Poids, detail.Valeur, detail.SousScore)).ToList(); // Convertit le détail des critères.
            return new LigneClassementResume(ligne.Rang, ligne.JoueurId, ligne.Prenom, ligne.Nom, ligne.EquipeId, ligne.NomEquipe, ligne.Poste.ToString(), ligne.Matchs, ligne.Minutes, ligne.Score, ligne.Statut, ligne.Couverture, details, meta.Numero, meta.Portrait); // Assemble la ligne complète.
        }).ToList(); // Matérialise la liste ordonnée.
        return new ReponseClassement(equipeId.HasValue ? "Interne" : "Interclubs", poste?.ToString(), saison, competition, seuilMinutes, lignes); // Précise la portée et les filtres appliqués.
    }
}
