using System.Security.Cryptography; // Calcule l'empreinte SHA-256 des fichiers médias déposés.
using Microsoft.AspNetCore.Mvc; // Fournit les routes HTTP et le service de fichiers avec support des plages d'octets.
using Microsoft.EntityFrameworkCore; // Lit et enregistre les clips, médias et annotations dans PostgreSQL.
using UltimateTalent.Api.Securite; // Applique le contrôle d'accès d'écriture et localise les fichiers.
using UltimateTalent.Domain.Common; // Intercepte les erreurs métier sur les annotations.
using UltimateTalent.Domain.Entities; // Manipule Media, ClipVideo et AnnotationVideo.
using UltimateTalent.Domain.Enums; // Qualifie le type et la visibilité d'un média.
using UltimateTalent.Infrastructure.Persistence; // Fournit le contexte de base de données.
using UltimateTalent.Shared.Contracts; // Partage les résumés vidéo et d'annotation avec l'interface.

namespace UltimateTalent.Api.Controllers; // Regroupe les contrôleurs HTTP de l'API.

[ApiController] // Active la liaison et la validation automatiques des requêtes.
[Route("api/v1")] // Expose les routes médias et clips sous le préfixe versionné.
public sealed class ClipsController(UltimateTalentDbContext baseDeDonnees, IConfiguration configuration, IHostEnvironment environnement) : ControllerBase // Injecte la base et la configuration locale.
{
    [HttpGet("medias/portraits/{joueurId:guid}")] // Sert le fichier portrait d'un joueur lorsqu'il est présent sur le disque.
    public async Task<IActionResult> LirePortrait(Guid joueurId, CancellationToken annulation) // Renvoie 404 tant que le portrait est attendu.
    {
        var joueur = await baseDeDonnees.PlayerProfiles.AsNoTracking().SingleOrDefaultAsync(profil => profil.Id == joueurId, annulation); // Recherche le profil joueur.
        var aujourdHui = DateOnly.FromDateTime(DateTime.UtcNow); // Fixe la date pour vérifier le droit d'affichage public.
        if (joueur is null || !joueur.CanBeListedPublicly(aujourdHui) || joueur.IsMinor(aujourdHui)) return NotFound(); // Protège les profils non publics.

        var racine = StockageMediasLocal.ObtenirRacine(configuration, environnement); // Localise le stockage local des médias.
        var chemin = StockageMediasLocal.TrouverCheminPortrait(racine, joueur.ProfilePhotoPath, joueur.Id); // Cherche le fichier image réel.
        if (chemin is null) return NotFound("Portrait encore attendu dans le stockage local."); // Signale proprement l'absence d'image.

        var typeContenu = chemin.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) || chemin.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) ? "image/jpeg" : chemin.EndsWith(".webp", StringComparison.OrdinalIgnoreCase) ? "image/webp" : "image/png"; // Détermine le type MIME de l'image (jpeg, webp ou png).
        return PhysicalFile(chemin, typeContenu); // Envoie l'image au client Avalonia.
    }

    [HttpGet("clips/{clipId:guid}/flux")] // Sert le fichier vidéo MP4 avec prise en charge du positionnement temporel (HTTP Range).
    public async Task<IActionResult> LireFluxVideo(Guid clipId, CancellationToken annulation) // Permet d'ouvrir un extrait directement à un minutage.
    {
        var clip = await baseDeDonnees.ClipsVideo.AsNoTracking().SingleOrDefaultAsync(extrait => extrait.Id == clipId, annulation); // Charge les métadonnées du clip.
        if (clip is null) return NotFound("Clip introuvable."); // Signale un identifiant inconnu.

        var racine = StockageMediasLocal.ObtenirRacine(configuration, environnement); // Récupère la racine du stockage média.
        var chemin = StockageMediasLocal.TrouverCheminClip(racine, clip.CleStockage, clip.NomFichierAttendu); // Cherche le fichier MP4 sur le disque.
        if (chemin is null) return NotFound($"Fichier vidéo '{clip.NomFichierAttendu}' encore attendu sur le serveur."); // Distingue métadonnées présentes et MP4 manquant.

        return PhysicalFile(chemin, "video/mp4", enableRangeProcessing: true); // Active le saut direct aux secondes annotées.
    }

    [HttpPost("clips/{clipId:guid}/fichier")] // Dépose le fichier MP4 d'un clip de démonstration sur le serveur.
    [RequestSizeLimit(104_857_600)] // Autorise des extraits courts jusqu'à 100 Mo maximum.
    public async Task<ActionResult<ClipVideoResume>> DeposerFichierClip(Guid clipId, IFormFile fichier, CancellationToken annulation) // Enregistre le fichier et sa clé dans PostgreSQL.
    {
        if (ControleAccesEcriture.Verifier(HttpContext, configuration, environnement) is { } refus) return refus; // Protège le dépôt de fichiers.
        if (fichier is null || fichier.Length <= 0) return BadRequest("Aucun fichier vidéo fourni."); // Refuse un envoi vide.
        if (!Path.GetExtension(fichier.FileName).Equals(".mp4", StringComparison.OrdinalIgnoreCase)) return BadRequest("Seuls les fichiers .mp4 sont acceptés pour les clips."); // Valide le format attendu.

        var clip = await baseDeDonnees.ClipsVideo.SingleOrDefaultAsync(extrait => extrait.Id == clipId, annulation); // Charge l'extrait à associer.
        if (clip is null) return NotFound("Clip introuvable."); // Refuse un identifiant inconnu.

        var racine = StockageMediasLocal.ObtenirRacine(configuration, environnement); // Détermine le dossier local des médias.
        var nomCible = string.IsNullOrWhiteSpace(clip.NomFichierAttendu) ? $"{clip.Id:N}.mp4" : Path.GetFileName(clip.NomFichierAttendu); // Conserve le nom normalisé du clip.
        var cleRelative = $"clips/{nomCible}"; // Clé relative stockée en base de données.
        var cheminComplet = Path.Combine(racine, "clips", nomCible); // Chemin physique d'écriture sur le disque local.

        await using (var fluxSortie = System.IO.File.Create(cheminComplet)) // Crée ou remplace le fichier MP4 local.
        {
            await fichier.CopyToAsync(fluxSortie, annulation); // Copie le flux reçu vers le disque.
        }

        await using var fluxLecture = System.IO.File.OpenRead(cheminComplet); // Rouvre le fichier pour calculer son empreinte d'intégrité.
        var empreinte = Convert.ToHexString(await SHA256.HashDataAsync(fluxLecture, annulation)).ToLowerInvariant(); // Produit l'empreinte SHA-256 hexadécimale.

        var media = new Media // Crée l'entrée correspondante dans la table générale des médias.
        {
            Id = Guid.NewGuid(), // Identifiant unique du média stocké.
            PlayerProfileId = clip.JoueurId, // Rattache le média au joueur filmé.
            Type = MediaType.Video, // Qualifie le fichier comme vidéo.
            Title = clip.Titre, // Reprend le titre du clip.
            Description = clip.Description, // Reprend les repères visuels.
            Context = clip.Origine, // Conserve la mention d'origine (ex. vidéo générée de démonstration).
            OriginalFileName = Path.GetFileName(fichier.FileName), // Garde trace du nom d'origine choisi sur le poste.
            StoragePath = cleRelative, // Stocke uniquement la clé relative, jamais le binaire en base.
            ContentType = "video/mp4", // Indique le format MP4 standard.
            SizeBytes = fichier.Length, // Enregistre le poids en octets.
            Sha256 = empreinte, // Conserve l'empreinte SHA-256 pour contrôle d'intégrité.
            Status = MediaStatus.Visible, // Rend le média lisible sur la fiche publique.
        };
        baseDeDonnees.MediaItems.Add(media); // Programme l'enregistrement des métadonnées Media.
        clip.CleStockage = cleRelative; // Relie le clip à son fichier désormais disponible.
        clip.MediaId = media.Id; // Associe l'enregistrement Media créé.
        await baseDeDonnees.SaveChangesAsync(annulation); // Valide l'ensemble dans PostgreSQL.
        return await ConstruireResumeClipAsync(clip, racine, annulation); // Retourne l'état mis à jour du clip.
    }

    [HttpPost("clips/{clipId:guid}/annotations")] // Ajoute manuellement une annotation horodatée sur un clip.
    public async Task<ActionResult<AnnotationVideoResume>> AjouterAnnotationManuelle(Guid clipId, [FromBody] RequeteAjoutAnnotation requete, CancellationToken annulation) // Garantit le parcours manuel même sans IA.
    {
        if (ControleAccesEcriture.Verifier(HttpContext, configuration, environnement) is { } refus) return refus; // Vérifie le droit d'écriture.
        if (!await baseDeDonnees.ClipsVideo.AnyAsync(clip => clip.Id == clipId, annulation)) return NotFound("Clip introuvable."); // Vérifie que le clip existe.

        try // Valide le minutage positif et le libellé non vide via le constructeur métier.
        {
            var annotation = new AnnotationVideo(clipId, requete.InstantSecondes, requete.ActionObservee, "Humaine", AnnotationVideo.StatutValidee, requete.IdentiteIncertaine) // Une saisie humaine directe est validée.
            {
                Id = Guid.NewGuid(), // Attribue un identifiant propre à l'observation.
            };
            baseDeDonnees.AnnotationsVideo.Add(annotation); // Ajoute l'annotation au contexte.
            await baseDeDonnees.SaveChangesAsync(annulation); // Persiste dans PostgreSQL.
            return new AnnotationVideoResume(annotation.Id, annotation.ClipId, annotation.InstantSecondes, annotation.ActionObservee, annotation.Origine, annotation.StatutValidation, annotation.IdentiteIncertaine, annotation.ModeleIa); // Retourne l'annotation enregistrée.
        }
        catch (DomainException erreurMetier) // Capture une règle métier non respectée.
        {
            return BadRequest(erreurMetier.Message); // Explique le problème en français.
        }
    }

    [HttpPut("clips/annotations/{annotationId:guid}/decision")] // Permet à un humain de corriger puis valider ou rejeter un brouillon.
    public async Task<ActionResult<AnnotationVideoResume>> StatuerSurAnnotation(Guid annotationId, [FromBody] RequeteDecisionAnnotation requete, CancellationToken annulation) // Trace la validation humaine exigée par le plan.
    {
        if (ControleAccesEcriture.Verifier(HttpContext, configuration, environnement) is { } refus) return refus; // Protège la validation.
        var annotation = await baseDeDonnees.AnnotationsVideo.SingleOrDefaultAsync(ligne => ligne.Id == annotationId, annulation); // Charge l'annotation ciblée.
        if (annotation is null) return NotFound("Annotation introuvable."); // Renvoie 404 si elle n'existe pas.

        try // Applique la transition métier vers « Validee » ou « Rejetee ».
        {
            annotation.AppliquerDecisionHumaine(requete.Decision, requete.ActionCorrigee, requete.InstantCorrigeSecondes); // Met à jour le minutage, le texte éventuel et le statut.
            await baseDeDonnees.SaveChangesAsync(annulation); // Sauvegarde la décision dans PostgreSQL.
            return new AnnotationVideoResume(annotation.Id, annotation.ClipId, annotation.InstantSecondes, annotation.ActionObservee, annotation.Origine, annotation.StatutValidation, annotation.IdentiteIncertaine, annotation.ModeleIa); // Retourne l'état validé ou rejeté.
        }
        catch (DomainException erreurMetier) // Traduit un statut invalide ou une seconde négative en erreur 400.
        {
            return BadRequest(erreurMetier.Message); // Retourne le message métier.
        }
    }

    [HttpPost("clips/{clipId:guid}/proposer-brouillon")] // Génère une suggestion en brouillon à vérifier humainement (locale si Gemini n'est pas activé).
    public async Task<ActionResult<AnnotationVideoResume>> ProposerBrouillonAnalyse(Guid clipId, CancellationToken annulation) // Ne transmet jamais de vidéo externe sans autorisation et clé côté serveur.
    {
        if (ControleAccesEcriture.Verifier(HttpContext, configuration, environnement) is { } refus) return refus; // Vérifie l'autorisation d'écriture.
        var clip = await baseDeDonnees.ClipsVideo.AsNoTracking().SingleOrDefaultAsync(extrait => extrait.Id == clipId, annulation); // Charge le clip concerné.
        if (clip is null) return NotFound("Clip introuvable."); // Refuse un clip inconnu.

        var envoiAutorise = configuration.GetValue<bool>("Gemini:AutoriserEnvoiVideo"); // Vérifie l'autorisation explicite d'envoi externe.
        var cleGemini = configuration["Gemini:ApiKey"] ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY"); // Lit la clé côté serveur uniquement.
        var racine = StockageMediasLocal.ObtenirRacine(configuration, environnement); // Localise le dossier des clips.
        var cheminVideo = StockageMediasLocal.TrouverCheminClip(racine, clip.CleStockage, clip.NomFichierAttendu); // Vérifie si un MP4 réel est présent.

        var etiquetteModele = (!envoiAutorise || string.IsNullOrWhiteSpace(cleGemini) || cheminVideo is null) // Choisit le mode simulation si la clé, l'accord ou le MP4 manque.
            ? "simulation-locale-v1 (clé Gemini ou MP4 autorisé absent)" // Mention explicite de simulation locale sans appel externe.
            : "simulation-locale-v1 (pré-validation locale avant branchement Gemini)"; // Garde le poste 100 % local tant qu'aucun appel externe n'est demandé.

        var nombreExistants = await baseDeDonnees.AnnotationsVideo.CountAsync(annotation => annotation.ClipId == clipId, annulation); // Décale le minutage proposé pour rester lisible.
        var secondeProposee = Math.Min(7, 1 + (nombreExistants * 2) % 7); // Cible une seconde plausible dans un extrait de 8 secondes.
        var textePropose = $"[Proposition à vérifier] Séquence repérée sur « {clip.Titre} » autour de 00:{secondeProposee:00} — confirmer le numéro et l'action avant validation."; // Formule un brouillon explicite.
        var brouillon = new AnnotationVideo(clipId, secondeProposee, textePropose, "SuggestionIa", AnnotationVideo.StatutBrouillon, identiteIncertaine: cheminVideo is null, modeleIa: etiquetteModele) // Conserve obligatoirement en brouillon.
        {
            Id = Guid.NewGuid(), // Identifiant unique de la proposition.
        };
        baseDeDonnees.AnnotationsVideo.Add(brouillon); // Enregistre la suggestion dans PostgreSQL.
        await baseDeDonnees.SaveChangesAsync(annulation); // Sauvegarde le brouillon.
        return new AnnotationVideoResume(brouillon.Id, brouillon.ClipId, brouillon.InstantSecondes, brouillon.ActionObservee, brouillon.Origine, brouillon.StatutValidation, brouillon.IdentiteIncertaine, brouillon.ModeleIa); // Retourne le brouillon créé.
    }

    private async Task<ClipVideoResume> ConstruireResumeClipAsync(ClipVideo clip, string racine, CancellationToken annulation) // Assemble la réponse complète d'un clip.
    {
        var annotations = await baseDeDonnees.AnnotationsVideo.AsNoTracking().Where(annotation => annotation.ClipId == clip.Id).OrderBy(annotation => annotation.InstantSecondes).ToListAsync(annulation); // Lit les annotations triées.
        var disponible = StockageMediasLocal.TrouverCheminClip(racine, clip.CleStockage, clip.NomFichierAttendu) is not null; // Teste la présence du MP4.
        var resumesAnnotations = annotations.Select(annotation => new AnnotationVideoResume(annotation.Id, annotation.ClipId, annotation.InstantSecondes, annotation.ActionObservee, annotation.Origine, annotation.StatutValidation, annotation.IdentiteIncertaine, annotation.ModeleIa)).ToList(); // Convertit chaque annotation.
        return new ClipVideoResume(clip.Id, clip.JoueurId, clip.MatchId, null, clip.Titre, clip.Description, clip.Origine, clip.EstSynthetique, clip.NomFichierAttendu, disponible, disponible ? $"api/v1/clips/{clip.Id}/flux" : null, resumesAnnotations); // Retourne le résumé prêt pour l'interface.
    }

    [HttpPost("joueurs/{joueurId:guid}/clips")] // Crée un nouvel extrait vidéo sur n'importe quel joueur.
    public async Task<ActionResult<ClipVideoResume>> CreerClipJoueur(Guid joueurId, [FromBody] RequeteCreationClip requete, CancellationToken annulation) // Soumis au contrôle d'accès d'écriture.
    {
        if (ControleAccesEcriture.Verifier(HttpContext, configuration, environnement) is { } refus) return refus; // Bloque tout appel non autorisé.
        if (string.IsNullOrWhiteSpace(requete.Titre)) return BadRequest("Le titre du clip est obligatoire."); // Exige un titre lisible.
        if (!await baseDeDonnees.PlayerProfiles.AnyAsync(profil => profil.Id == joueurId, annulation)) return NotFound("Profil joueur introuvable."); // Vérifie que le joueur existe.

        var clip = new ClipVideo // Instancie le nouveau clip sans exiger de migration supplémentaire.
        {
            Id = Guid.NewGuid(), // Identifiant unique de l'extrait.
            JoueurId = joueurId, // Rattache l'extrait au joueur choisi.
            MatchId = requete.MatchId, // Rencontre associée éventuelle.
            Titre = requete.Titre.Trim(), // Titre affiché dans la fiche.
            Description = string.IsNullOrWhiteSpace(requete.Description) ? string.Empty : requete.Description.Trim(), // Repères visuels.
            Origine = string.IsNullOrWhiteSpace(requete.Origine) ? "Dépôt local" : requete.Origine.Trim(), // Provenance du clip.
            EstSynthetique = requete.EstSynthetique, // Nature générée ou non.
            NomFichierAttendu = $"{Guid.NewGuid():N}.mp4", // Nom du fichier MP4 attendu.
            CreeLeUtc = DateTime.UtcNow, // Date de création.
        };
        baseDeDonnees.ClipsVideo.Add(clip); // Programme l'insertion du clip.
        await baseDeDonnees.SaveChangesAsync(annulation); // Persiste dans PostgreSQL.

        var racine = StockageMediasLocal.ObtenirRacine(configuration, environnement); // Localise le stockage des clips.
        return await ConstruireResumeClipAsync(clip, racine, annulation); // Retourne le clip créé, prêt à recevoir un fichier MP4.
    }

    [HttpGet("medias/fichiers/{mediaId:guid}")] // Sert un fichier média (photo de galerie) depuis le stockage local.
    public async Task<IActionResult> LireFichierMedia(Guid mediaId, CancellationToken annulation) // Retourne 404 si le média ou le fichier manque.
    {
        var media = await baseDeDonnees.MediaItems.AsNoTracking().SingleOrDefaultAsync(entree => entree.Id == mediaId, annulation); // Charge les métadonnées du média.
        if (media is null) return NotFound("Média introuvable."); // Signale un identifiant inconnu.

        var racine = StockageMediasLocal.ObtenirRacine(configuration, environnement); // Localise le dossier local des médias.
        var racineAbsolue = Path.GetFullPath(racine); // Fixe la frontière de sécurité.
        var chemin = Path.GetFullPath(Path.Combine(racineAbsolue, media.StoragePath.Replace('/', Path.DirectorySeparatorChar))); // Résout le chemin physique du fichier.
        if (!chemin.StartsWith(racineAbsolue, StringComparison.OrdinalIgnoreCase) || !System.IO.File.Exists(chemin)) return NotFound("Fichier média introuvable."); // Bloque toute traversée de dossier.

        return PhysicalFile(chemin, string.IsNullOrWhiteSpace(media.ContentType) ? "application/octet-stream" : media.ContentType); // Envoie le fichier au client.
    }
}
