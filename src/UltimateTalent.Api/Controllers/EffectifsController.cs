using System.Security.Cryptography; // Calcule l'empreinte SHA-256 des images déposées.
using Microsoft.AspNetCore.Mvc; // Fournit les routes HTTP et les réponses.
using Microsoft.EntityFrameworkCore; // Exécute les lectures asynchrones dans PostgreSQL.
using UltimateTalent.Api.Securite; // Résout la présence réelle des portraits et des clips locaux.
using UltimateTalent.Domain.Entities; // Fournit User, PlayerProfile, Media et AnnotationVideo.
using UltimateTalent.Domain.Enums; // Définit les postes, pieds, niveaux et types de médias.
using UltimateTalent.Infrastructure.Persistence; // Donne accès aux profils et aux participations.
using UltimateTalent.Shared.Contracts; // Utilise les contrats partagés avec le client.

namespace UltimateTalent.Api.Controllers; // Regroupe les points d'entrée de l'API.

[ApiController] // Valide les paramètres reçus par les routes.
[Route("api/v1")] // Versionne les routes publiques de lecture.
public sealed class EffectifsController(UltimateTalentDbContext baseDeDonnees, IConfiguration configuration, IHostEnvironment environnement) : ControllerBase // Reçoit le contexte et le stockage local.
{
    [HttpGet("equipes")] // Retourne les équipes utilisées dans le filtre de l'interface.
    public async Task<IReadOnlyList<EquipeResume>> LireEquipes(CancellationToken annulation) => // S'arrête si le client annule la requête.
        await baseDeDonnees.Equipes.AsNoTracking().OrderBy(equipe => equipe.Nom).ThenBy(equipe => equipe.Id) // Stabilise l'ordre des équipes.
            .Select(equipe => new EquipeResume(equipe.Id, equipe.Nom)).ToListAsync(annulation); // Sélectionne les champs nécessaires au filtre.

    [HttpGet("joueurs")] // Retourne les profils publics et filtrables.
    public async Task<IReadOnlyList<JoueurResume>> LireJoueurs(Guid? equipeId, PlayerPosition? poste, CancellationToken annulation) // Accepte des filtres facultatifs.
    {
        var racineMedias = StockageMediasLocal.ObtenirRacine(configuration, environnement); // Localise le dossier des portraits sur le serveur.
        var aujourdHui = DateOnly.FromDateTime(DateTime.UtcNow); // Fixe la même date de vérification pour toute la requête.
        var joueurs = baseDeDonnees.PlayerProfiles.AsNoTracking().Where(joueur => joueur.IsPublic); // Limite la recherche aux profils publics.
        if (poste.HasValue) // Applique le filtre quand le client a choisi un poste.
        {
            joueurs = joueurs.Where(joueur => joueur.PrimaryPosition == poste.Value); // Compare le poste indiqué sur le profil.
        }

        if (equipeId.HasValue) // Restreint la liste à l'effectif qui a représenté cette équipe.
        {
            joueurs = joueurs.Where(joueur => baseDeDonnees.Participations.Any(participation => participation.JoueurId == joueur.Id && participation.EquipeId == equipeId.Value)); // Recherche l'équipe dans les participations enregistrées.
        }

        var profils = await joueurs.OrderBy(joueur => joueur.LastName).ThenBy(joueur => joueur.FirstName).ThenBy(joueur => joueur.Id).ToListAsync(annulation); // Produit un ordre reproductible.
        return profils.Where(joueur => joueur.CanBeListedPublicly(aujourdHui) && !joueur.IsMinor(aujourdHui)) // Filtre les profils adultes autorisés.
            .Select(joueur => ConstruireResumeJoueur(joueur, racineMedias)).ToList(); // Construit les résumés avec portrait éventuel et indicateur de démonstration.
    }

    [HttpGet("joueurs/{joueurId:guid}")] // Charge une fiche complète par son identifiant stable.
    public async Task<ActionResult<FicheJoueur>> LireFiche(Guid joueurId, CancellationToken annulation) // Renvoie un statut 404 si la fiche est indisponible.
    {
        var joueur = await baseDeDonnees.PlayerProfiles.AsNoTracking().SingleOrDefaultAsync(profil => profil.Id == joueurId, annulation); // Récupère la fiche demandée.
        var aujourdHui = DateOnly.FromDateTime(DateTime.UtcNow); // Fixe le jour utilisé pour la règle de visibilité.
        if (joueur is null || !joueur.CanBeListedPublicly(aujourdHui) || joueur.IsMinor(aujourdHui)) // Applique la même règle d'accès que la liste.
        {
            return NotFound(); // Évite de révéler l'existence d'un profil privé.
        }

        var racineMedias = StockageMediasLocal.ObtenirRacine(configuration, environnement); // Localise le stockage des portraits, clips et photos.
        return await AssemblerFicheCompleteAsync(joueur, racineMedias, annulation); // Délègue la construction complète de la fiche au même assembleur que les écritures.
    }

    private static JoueurResume ConstruireResumeJoueur(UltimateTalent.Domain.Entities.PlayerProfile joueur, string racineMedias) // Factorise la construction de l'identité publique.
    {
        var cheminPortrait = StockageMediasLocal.TrouverCheminPortrait(racineMedias, joueur.ProfilePhotoPath, joueur.Id); // Vérifie si une image de portrait est déposée.
        var urlPortrait = cheminPortrait is not null ? $"api/v1/medias/portraits/{joueur.Id}" : null; // Laisse null tant que le fichier de portrait est attendu.
        var posteSecondaire = joueur.SecondaryPosition == PlayerPosition.Unspecified ? null : joueur.SecondaryPosition.ToString(); // Masque la valeur neutre Unspecified.
        var estDemo = joueur.Bio.Contains("démonstration", StringComparison.OrdinalIgnoreCase) || joueur.Bio.Contains("fictif", StringComparison.OrdinalIgnoreCase); // Identifie les profils fictifs.
        return new JoueurResume(joueur.Id, joueur.FirstName, joueur.LastName, joueur.CurrentClub, joueur.PrimaryPosition.ToString(), joueur.ShirtNumber, urlPortrait, posteSecondaire, estDemo); // Retourne le résumé complet.
    }

    private async Task<FicheJoueur> AssemblerFicheCompleteAsync(PlayerProfile joueur, string racineMedias, CancellationToken annulation) // Assemble la fiche complète (historique, clips, photos et champs éditables).
    {
        var joueurId = joueur.Id; // Récupère l'identifiant stable du joueur.
        var lignes = await (from participation in baseDeDonnees.Participations.AsNoTracking() // Cherche les performances du joueur.
            where participation.JoueurId == joueurId // Ne conserve que le joueur demandé.
            join match in baseDeDonnees.Matchs on participation.MatchId equals match.Id // Retrouve la date et la compétition.
            join equipe in baseDeDonnees.Equipes on participation.EquipeId equals equipe.Id // Retrouve le nom de l'équipe jouée.
            join adversaire in baseDeDonnees.Equipes on (participation.EquipeId == match.EquipeDomicileId ? match.EquipeExterieureId : match.EquipeDomicileId) equals adversaire.Id // Identifie l'équipe adverse.
            orderby match.DateUtc descending, match.Id // Place les rencontres récentes en premier.
            select new { participation, match, equipe.Nom, Adversaire = adversaire.Nom }).ToListAsync(annulation); // Charge les champs utiles à l'historique.

        var historique = lignes.Select(ligne => new ParticipationResume( // Convertit chaque participation avec ses indicateurs détaillés.
            ligne.match.Id, ligne.match.DateUtc, ligne.match.Competition, ligne.match.Saison, // Contexte de la rencontre.
            ligne.Nom, ligne.Adversaire, ligne.participation.PosteJoue.ToString(), ligne.participation.MinutesJouees, // Équipes, poste et minutes.
            ligne.participation.Buts, ligne.participation.PassesDecisives, // Buts et passes décisives.
            ligne.participation.Tirs, ligne.participation.TirsCadres, // Tirs et tirs cadrés.
            ligne.participation.DuelsTentes, ligne.participation.DuelsGagnes, // Duels disputés et remportés.
            ligne.participation.PassesTentees, ligne.participation.PassesReussies, // Passes tentées et réussies.
            ligne.participation.ArretsEffectues, ligne.participation.TirsCadresSubis, // Indicateurs de gardien.
            ligne.participation.Provenance)).ToList(); // Conserve les valeurs absentes (null) et l'origine de la saisie.

        var clipsEntites = await baseDeDonnees.ClipsVideo.AsNoTracking().Where(clip => clip.JoueurId == joueurId).OrderBy(clip => clip.CreeLeUtc).ToListAsync(annulation); // Charge les clips du joueur.
        var idsClips = clipsEntites.Select(clip => clip.Id).ToList(); // Liste les identifiants de clips pour charger les annotations en une requête.
        var annotations = idsClips.Count == 0 // Évite une requête inutile s'il n'y a aucun clip.
            ? new List<AnnotationVideo>() // Liste vide par défaut.
            : await baseDeDonnees.AnnotationsVideo.AsNoTracking().Where(annotation => idsClips.Contains(annotation.ClipId)).OrderBy(annotation => annotation.InstantSecondes).ThenBy(annotation => annotation.CreeeLeUtc).ToListAsync(annulation); // Trie par minutage croissant.
        var libellesMatchs = lignes.ToDictionary(ligne => ligne.match.Id, ligne => $"{ligne.Nom} contre {ligne.Adversaire} ({ligne.match.DateUtc:dd/MM/yyyy})"); // Prépare les intitulés des matchs associés.

        var clips = clipsEntites.Select(clip => // Construit la vue de chaque clip pour l'onglet vidéo.
        {
            var cheminClip = StockageMediasLocal.TrouverCheminClip(racineMedias, clip.CleStockage, clip.NomFichierAttendu); // Vérifie la présence du fichier MP4.
            var disponible = cheminClip is not null; // Distingue un clip fourni d'une ressource attendue.
            var urlLecture = disponible ? $"api/v1/clips/{clip.Id}/flux" : null; // Fournit l'URL uniquement si le fichier existe.
            var libelleMatch = clip.MatchId.HasValue && libellesMatchs.TryGetValue(clip.MatchId.Value, out var texte) ? texte : null; // Associe l'intitulé du match si connu.
            var listeAnnotations = annotations.Where(annotation => annotation.ClipId == clip.Id).Select(annotation => new AnnotationVideoResume(annotation.Id, annotation.ClipId, annotation.InstantSecondes, annotation.ActionObservee, annotation.Origine, annotation.StatutValidation, annotation.IdentiteIncertaine, annotation.ModeleIa)).ToList(); // Projette vers le contrat partagé.
            return new ClipVideoResume(clip.Id, clip.JoueurId, clip.MatchId, libelleMatch, clip.Titre, clip.Description, clip.Origine, clip.EstSynthetique, clip.NomFichierAttendu, disponible, urlLecture, listeAnnotations); // Assemble le clip complet.
        }).ToList(); // Matérialise la liste des clips.

        var photos = await baseDeDonnees.MediaItems.AsNoTracking() // Charge les photos d'action de la galerie.
            .Where(media => media.PlayerProfileId == joueurId && media.Type == MediaType.Photo && media.Context == "galerie") // Ne conserve que les photos de galerie, pas le portrait.
            .OrderByDescending(media => media.CreatedAtUtc) // Place la plus récente en premier.
            .Select(media => new MediaResume(media.Id, media.Title, media.Description, $"api/v1/medias/fichiers/{media.Id}", media.Type.ToString(), media.CreatedAtUtc)).ToListAsync(annulation); // Projette vers le contrat partagé.

        var identite = ConstruireResumeJoueur(joueur, racineMedias); // Construit l'identité publique avec portrait éventuel.
        return new FicheJoueur(identite, joueur.PreferredFoot.ToString(), joueur.HeightCm, joueur.Bio, historique, clips, joueur.DateOfBirth, joueur.WeightKg, joueur.Nationality, joueur.City, joueur.AgeCategory, joueur.CompetitionLevel.ToString(), photos); // Assemble la fiche complète.
    }

    private static string? ValiderSauvegarde(RequeteSauvegardeJoueur requete, DateOnly aujourdHui) // Contrôle les champs obligatoires et les bornes avant écriture.
    {
        if (string.IsNullOrWhiteSpace(requete.Prenom) || string.IsNullOrWhiteSpace(requete.Nom)) return "Le prénom et le nom sont obligatoires."; // Refuse une identité incomplète.
        if (!Enum.TryParse<PlayerPosition>(requete.PostePrincipal, ignoreCase: true, out var poste) || poste == PlayerPosition.Unspecified) return "Le poste principal est invalide."; // Exige un poste reconnu.
        if (!Enum.TryParse<Foot>(requete.PiedFort, ignoreCase: true, out _)) return "Le pied fort est invalide."; // Exige un pied reconnu.
        if (requete.TailleCm is < 100 or > 250) return "La taille doit être comprise entre 100 et 250 cm."; // Respecte la contrainte de la base.
        if (requete.PoidsKg is < 30 or > 200) return "Le poids doit être compris entre 30 et 200 kg."; // Respecte la contrainte de la base.
        if (requete.Numero is < 0 or > 99) return "Le numéro de maillot doit être compris entre 0 et 99."; // Respecte la contrainte de la base.
        var age = aujourdHui.Year - requete.DateNaissance.Year; // Âge provisoire.
        if (requete.DateNaissance > aujourdHui.AddYears(-age)) age--; // Ajuste si l'anniversaire n'est pas encore passé.
        if (age < 18) return "Le joueur doit être majeur pour un profil public sans consentement parental."; // Applique CanBeListedPublicly sans consentement.
        return null; // Tous les contrôles sont passés.
    }

    private static void Appliquer(RequeteSauvegardeJoueur requete, PlayerProfile profil) // Copie tous les champs validés vers le profil.
    {
        profil.FirstName = requete.Prenom.Trim(); profil.LastName = requete.Nom.Trim(); // Identité.
        profil.DateOfBirth = requete.DateNaissance; // Date de naissance.
        profil.CurrentClub = string.IsNullOrWhiteSpace(requete.Club) ? string.Empty : requete.Club.Trim(); // Club actuel (nom d'équipe éventuel).
        profil.ShirtNumber = requete.Numero; // Numéro de maillot.
        profil.PrimaryPosition = Enum.Parse<PlayerPosition>(requete.PostePrincipal, ignoreCase: true); // Poste principal.
        profil.SecondaryPosition = string.IsNullOrWhiteSpace(requete.PosteSecondaire) || !Enum.TryParse<PlayerPosition>(requete.PosteSecondaire, ignoreCase: true, out var posteSecondaire) ? PlayerPosition.Unspecified : posteSecondaire; // Poste secondaire.
        profil.PreferredFoot = Enum.Parse<Foot>(requete.PiedFort, ignoreCase: true); // Pied fort.
        profil.HeightCm = requete.TailleCm; profil.WeightKg = requete.PoidsKg; // Taille et poids.
        profil.Nationality = string.IsNullOrWhiteSpace(requete.Nationalite) ? string.Empty : requete.Nationalite.Trim(); // Nationalité.
        profil.City = string.IsNullOrWhiteSpace(requete.Ville) ? string.Empty : requete.Ville.Trim(); // Ville.
        profil.CountryOfResidence = "France"; // Résidence par défaut pour la démonstration.
        profil.AgeCategory = string.IsNullOrWhiteSpace(requete.CategorieAge) ? "Seniors" : requete.CategorieAge.Trim(); // Catégorie d'âge.
        profil.CompetitionLevel = string.IsNullOrWhiteSpace(requete.NiveauCompetition) || !Enum.TryParse<CompetitionLevel>(requete.NiveauCompetition, ignoreCase: true, out var niveau) ? CompetitionLevel.Unspecified : niveau; // Niveau de compétition.
        var bioFinale = string.IsNullOrWhiteSpace(requete.Biographie) ? "Profil saisi manuellement." : requete.Biographie.Trim(); // Biographie de base.
        if (requete.EstDemonstration && !bioFinale.Contains("démonstration", StringComparison.OrdinalIgnoreCase) && !bioFinale.Contains("fictif", StringComparison.OrdinalIgnoreCase)) bioFinale += " (profil de démonstration)"; // Marque explicitement un profil fictif.
        profil.Bio = bioFinale; // Enregistre la biographie finalisée.
        profil.IsPublic = true; // Rend le profil visible aux professionnels.
    }

    private static string TypeContenuPour(string extension) => extension switch // Traduit l'extension en type MIME pour le service HTTP.
    {
        ".png" => "image/png", // Image PNG.
        ".webp" => "image/webp", // Image WebP.
        _ => "image/jpeg", // Image JPEG (jpg ou jpeg).
    };

    [HttpPost("joueurs")] // Crée un nouveau joueur avec un compte technique dédié.
    public async Task<ActionResult<FicheJoueur>> CreerJoueur([FromBody] RequeteSauvegardeJoueur requete, CancellationToken annulation) // Soumis au contrôle d'accès d'écriture.
    {
        if (ControleAccesEcriture.Verifier(HttpContext, configuration, environnement) is { } refus) return refus; // Bloque tout appel non autorisé.
        var aujourdHui = DateOnly.FromDateTime(DateTime.UtcNow); // Fixe la date pour la règle d'âge.
        var erreur = ValiderSauvegarde(requete, aujourdHui); // Contrôle les champs et l'âge minimal.
        if (erreur is not null) return BadRequest(erreur); // Renvoie un message clair en français.

        var courriel = $"joueur-{Guid.NewGuid():N}@ultimatetalent.example"; // Réserve un e-mail technique unique impossible à utiliser pour se connecter.
        var compte = new UltimateTalent.Domain.Entities.User { Id = Guid.NewGuid(), Email = courriel, NormalizedEmail = UltimateTalent.Domain.Entities.User.NormalizeEmail(courriel), RoleId = (int)UserRole.Player, Status = AccountStatus.Active }; // Compte technique au rôle Joueur.
        var profil = new PlayerProfile { Id = Guid.NewGuid(), UserId = compte.Id }; // Profil public rattaché au compte.
        Appliquer(requete, profil); // Renseigne tous les champs validés.

        await using var transaction = await baseDeDonnees.Database.BeginTransactionAsync(annulation); // Regroupe le compte et le profil dans une opération atomique.
        baseDeDonnees.Users.Add(compte); // Programme le compte technique.
        baseDeDonnees.PlayerProfiles.Add(profil); // Programme le profil joueur.
        await baseDeDonnees.SaveChangesAsync(annulation); // Persiste les deux entités.
        await transaction.CommitAsync(annulation); // Valide la transaction.

        var racineMedias = StockageMediasLocal.ObtenirRacine(configuration, environnement); // Prépare le stockage des médias.
        var fiche = await AssemblerFicheCompleteAsync(profil, racineMedias, annulation); // Construit la fiche du joueur créé.
        return CreatedAtAction(nameof(LireFiche), new { joueurId = profil.Id }, fiche); // Répond 201 avec la fiche complète.
    }

    [HttpPut("joueurs/{joueurId:guid}")] // Modifie le profil éditable d'un joueur existant.
    public async Task<ActionResult<FicheJoueur>> ModifierJoueur(Guid joueurId, [FromBody] RequeteSauvegardeJoueur requete, CancellationToken annulation) // Soumis au contrôle d'accès d'écriture.
    {
        if (ControleAccesEcriture.Verifier(HttpContext, configuration, environnement) is { } refus) return refus; // Bloque tout appel non autorisé.
        var aujourdHui = DateOnly.FromDateTime(DateTime.UtcNow); // Fixe la date pour la règle d'âge.
        var erreur = ValiderSauvegarde(requete, aujourdHui); // Contrôle les champs et l'âge minimal.
        if (erreur is not null) return BadRequest(erreur); // Renvoie un message clair en français.

        var joueur = await baseDeDonnees.PlayerProfiles.SingleOrDefaultAsync(profil => profil.Id == joueurId, annulation); // Charge le profil suivi par EF Core.
        if (joueur is null) return NotFound("Profil joueur introuvable."); // Refuse un identifiant inconnu.
        Appliquer(requete, joueur); // Met à jour tous les champs modifiables validés.
        await baseDeDonnees.SaveChangesAsync(annulation); // Persiste la modification dans PostgreSQL.

        var racineMedias = StockageMediasLocal.ObtenirRacine(configuration, environnement); // Prépare le stockage des médias.
        return await AssemblerFicheCompleteAsync(joueur, racineMedias, annulation); // Retourne la fiche mise à jour.
    }

    [HttpPost("medias/portraits/{joueurId:guid}")] // Dépose ou remplace le portrait d'un joueur.
    [RequestSizeLimit(10_485_760)] // Limite les images à 10 Mo maximum.
    public async Task<ActionResult<JoueurResume>> DeposerPortrait(Guid joueurId, IFormFile fichier, CancellationToken annulation) // Soumis au contrôle d'accès d'écriture.
    {
        if (ControleAccesEcriture.Verifier(HttpContext, configuration, environnement) is { } refus) return refus; // Bloque tout appel non autorisé.
        if (fichier is null || fichier.Length <= 0) return BadRequest("Aucun fichier image fourni."); // Refuse un envoi vide.
        var extension = Path.GetExtension(fichier.FileName).ToLowerInvariant(); // Extrait l'extension en minuscules.
        if (extension is not (".png" or ".jpg" or ".jpeg" or ".webp")) return BadRequest("Seules les images .png, .jpg, .jpeg et .webp sont acceptées."); // Valide le format.

        var joueur = await baseDeDonnees.PlayerProfiles.SingleOrDefaultAsync(profil => profil.Id == joueurId, annulation); // Charge le profil suivi par EF Core.
        if (joueur is null) return NotFound("Profil joueur introuvable."); // Refuse un identifiant inconnu.

        var racine = StockageMediasLocal.ObtenirRacine(configuration, environnement); // Localise le stockage local.
        var nomFichier = $"{joueurId:N}{extension}"; // Nomme le portrait par l'identifiant du joueur.
        var cheminComplet = Path.Combine(racine, "portraits", nomFichier); // Chemin physique d'écriture.
        await using (var fluxSortie = System.IO.File.Create(cheminComplet)) { await fichier.CopyToAsync(fluxSortie, annulation); } // Copie l'image vers le disque.

        await using var fluxLecture = System.IO.File.OpenRead(cheminComplet); // Rouvre pour calculer l'empreinte.
        var empreinte = Convert.ToHexString(await SHA256.HashDataAsync(fluxLecture, annulation)).ToLowerInvariant(); // Empreinte SHA-256.

        var media = new Media { Id = Guid.NewGuid(), PlayerProfileId = joueurId, Type = MediaType.Photo, Title = "Portrait", Description = "Photo de profil du joueur.", Context = "portrait", OriginalFileName = Path.GetFileName(fichier.FileName), StoragePath = $"portraits/{nomFichier}", ContentType = TypeContenuPour(extension), SizeBytes = fichier.Length, Sha256 = empreinte, Status = MediaStatus.Visible }; // Crée la fiche Media portrait.
        baseDeDonnees.MediaItems.Add(media); // Programme l'insertion Media.
        joueur.ProfilePhotoPath = $"portraits/{nomFichier}"; // Met à jour la clé du portrait.
        await baseDeDonnees.SaveChangesAsync(annulation); // Persiste l'entrée et la clé.

        return ConstruireResumeJoueur(joueur, racine); // Retourne le résumé avec la nouvelle URL de portrait.
    }

    [HttpPost("joueurs/{joueurId:guid}/medias")] // Ajoute une photo d'action à la galerie du joueur.
    [RequestSizeLimit(10_485_760)] // Limite les images à 10 Mo maximum.
    public async Task<ActionResult<MediaResume>> AjouterPhotoGalerie(Guid joueurId, IFormFile fichier, [FromForm] string titre, [FromForm] string? description, CancellationToken annulation) // Soumis au contrôle d'accès d'écriture.
    {
        if (ControleAccesEcriture.Verifier(HttpContext, configuration, environnement) is { } refus) return refus; // Bloque tout appel non autorisé.
        if (fichier is null || fichier.Length <= 0) return BadRequest("Aucun fichier image fourni."); // Refuse un envoi vide.
        var extension = Path.GetExtension(fichier.FileName).ToLowerInvariant(); // Extrait l'extension en minuscules.
        if (extension is not (".png" or ".jpg" or ".jpeg" or ".webp")) return BadRequest("Seules les images .png, .jpg, .jpeg et .webp sont acceptées."); // Valide le format.
        if (!await baseDeDonnees.PlayerProfiles.AnyAsync(profil => profil.Id == joueurId, annulation)) return NotFound("Profil joueur introuvable."); // Vérifie que le joueur existe.

        var racine = StockageMediasLocal.ObtenirRacine(configuration, environnement); // Localise le stockage local.
        var mediaId = Guid.NewGuid(); // Identifiant du nouveau média.
        var nomFichier = $"{mediaId:N}{extension}"; // Nomme la photo par l'identifiant du média.
        var cheminComplet = Path.Combine(racine, "galerie", nomFichier); // Chemin physique dans le sous-dossier galerie.
        await using (var fluxSortie = System.IO.File.Create(cheminComplet)) { await fichier.CopyToAsync(fluxSortie, annulation); } // Copie la photo vers le disque.

        await using var fluxLecture = System.IO.File.OpenRead(cheminComplet); // Rouvre pour calculer l'empreinte.
        var empreinte = Convert.ToHexString(await SHA256.HashDataAsync(fluxLecture, annulation)).ToLowerInvariant(); // Empreinte SHA-256.

        var media = new Media { Id = mediaId, PlayerProfileId = joueurId, Type = MediaType.Photo, Title = string.IsNullOrWhiteSpace(titre) ? "Photo" : titre.Trim(), Description = string.IsNullOrWhiteSpace(description) ? string.Empty : description.Trim(), Context = "galerie", OriginalFileName = Path.GetFileName(fichier.FileName), StoragePath = $"galerie/{nomFichier}", ContentType = TypeContenuPour(extension), SizeBytes = fichier.Length, Sha256 = empreinte, Status = MediaStatus.Visible }; // Crée la fiche Media galerie.
        baseDeDonnees.MediaItems.Add(media); // Programme l'insertion.
        await baseDeDonnees.SaveChangesAsync(annulation); // Persiste dans PostgreSQL.

        return new MediaResume(media.Id, media.Title, media.Description, $"api/v1/medias/fichiers/{media.Id}", media.Type.ToString(), media.CreatedAtUtc); // Retourne la photo ajoutée.
    }
}
