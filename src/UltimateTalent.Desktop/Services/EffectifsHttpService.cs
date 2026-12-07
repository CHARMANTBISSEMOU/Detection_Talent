using System.Net.Http.Headers; // Permet d'envoyer un fichier vidéo MP4 en multipart/form-data.
using System.Net.Http.Json; // Sérialise et désérialise le JSON entre le Desktop et l'API.
using System.Text.Json; // Configure la convention camelCase attendue par ASP.NET Core.
using UltimateTalent.Shared.Contracts; // Utilise les contrats partagés.

namespace UltimateTalent.Desktop.Services; // Regroupe les services d'accès aux données du client.

/// <summary>Client HTTP principal vers l'API ASP.NET Core UltimateTalent.</summary>
public sealed class EffectifsHttpService : IEffectifsService
{
    private static readonly JsonSerializerOptions OptionsJson = new(JsonSerializerDefaults.Web); // Respecte le camelCase de l'API.
    private readonly HttpClient _client; // Client HTTP configuré avec l'URL de base de l'API.

    public EffectifsHttpService(Uri adresseBase, string? cleEcriture = null) // Reçoit l'adresse configurable et la clé éventuelle.
    {
        AdresseApi = adresseBase.ToString(); // Mémorise l'adresse affichée dans l'en-tête.
        _client = new HttpClient { BaseAddress = adresseBase, Timeout = TimeSpan.FromSeconds(5) }; // Délai court pour un repli hors ligne réactif.
        if (!string.IsNullOrWhiteSpace(cleEcriture)) // Ajoute l'en-tête d'autorisation si une clé entraîneur est fournie.
        {
            _client.DefaultRequestHeaders.Add("X-UltimateTalent-Cle", cleEcriture.Trim()); // Transmet la clé sur les routes d'écriture.
        }
    }

    public bool EstHorsLigne => false; // Ce service représente toujours la source distante.
    public string AdresseApi { get; } // Adresse de l'API interrogée.
    public event Action? EtatSourceChange { add { } remove { } } // La bascule est gérée par EffectifsAvecRepli.

    public async Task<IReadOnlyList<EquipeResume>> LireEquipesAsync(CancellationToken annulation = default) // Lit les équipes depuis PostgreSQL via l'API.
        => await _client.GetFromJsonAsync<List<EquipeResume>>("api/v1/equipes", OptionsJson, annulation) ?? new List<EquipeResume>(); // Retourne la liste reçue.

    public async Task<IReadOnlyList<JoueurResume>> LireJoueursAsync(Guid? equipeId, string? poste, CancellationToken annulation = default) // Lit les profils filtrés.
    {
        var parametres = new List<string>(); // Construit la chaîne de requête uniquement avec les filtres actifs.
        if (equipeId.HasValue) parametres.Add($"equipeId={equipeId.Value}"); // Filtre d'équipe facultatif.
        if (!string.IsNullOrWhiteSpace(poste)) parametres.Add($"poste={Uri.EscapeDataString(poste)}"); // Filtre de poste facultatif.
        var route = "api/v1/joueurs" + (parametres.Count > 0 ? "?" + string.Join("&", parametres) : string.Empty); // Assemble l'URL relative.
        return await _client.GetFromJsonAsync<List<JoueurResume>>(route, OptionsJson, annulation) ?? new List<JoueurResume>(); // Désérialise les profils.
    }

    public async Task<FicheJoueur?> LireFicheAsync(Guid joueurId, CancellationToken annulation = default) // Lit la fiche complète d'un joueur.
    {
        using var reponse = await _client.GetAsync($"api/v1/joueurs/{joueurId}", annulation); // Appelle la route de détail.
        if (reponse.StatusCode == System.Net.HttpStatusCode.NotFound) return null; // Renvoie null si la fiche est privée ou absente.
        reponse.EnsureSuccessStatusCode(); // Lève une exception sur toute erreur serveur pour déclencher le repli.
        return await reponse.Content.ReadFromJsonAsync<FicheJoueur>(OptionsJson, annulation); // Lit la fiche, l'historique et les clips.
    }

    public async Task<ReponseClassement> LireClassementAsync(Guid? equipeId, string? poste, string? saison = null, string? competition = null, CancellationToken annulation = default) // Interroge le calcul serveur du classement.
    {
        var parametres = new List<string>(); // Accumule les filtres demandés par l'utilisateur.
        if (equipeId.HasValue) parametres.Add($"equipeId={equipeId.Value}"); // Active la portée interne à l'équipe.
        if (!string.IsNullOrWhiteSpace(poste)) parametres.Add($"poste={Uri.EscapeDataString(poste)}"); // Sélectionne la grille de poste.
        if (!string.IsNullOrWhiteSpace(saison)) parametres.Add($"saison={Uri.EscapeDataString(saison)}"); // Restreint à une saison.
        if (!string.IsNullOrWhiteSpace(competition)) parametres.Add($"competition={Uri.EscapeDataString(competition)}"); // Restreint à une compétition.
        var route = "api/v1/classements" + (parametres.Count > 0 ? "?" + string.Join("&", parametres) : string.Empty); // Construit la route complète.
        return await _client.GetFromJsonAsync<ReponseClassement>(route, OptionsJson, annulation) ?? throw new InvalidOperationException("Réponse de classement vide."); // Retourne le classement calculé.
    }

    public async Task<IReadOnlyList<MatchResume>> LireMatchsAsync(CancellationToken annulation = default) // Lit la liste des rencontres enregistrées.
        => await _client.GetFromJsonAsync<List<MatchResume>>("api/v1/matchs", OptionsJson, annulation) ?? new List<MatchResume>(); // Retourne les rencontres.

    public async Task<DetailMatchSaisie?> LireDetailMatchAsync(Guid matchId, CancellationToken annulation = default) // Lit les participations d'un match.
    {
        using var reponse = await _client.GetAsync($"api/v1/matchs/{matchId}", annulation); // Interroge le détail du match.
        if (reponse.StatusCode == System.Net.HttpStatusCode.NotFound) return null; // Match inconnu.
        reponse.EnsureSuccessStatusCode(); // Signale toute erreur HTTP.
        return await reponse.Content.ReadFromJsonAsync<DetailMatchSaisie>(OptionsJson, annulation); // Retourne les fiches modifiables.
    }

    public async Task<MatchResume> CreerMatchAsync(RequeteCreationMatch requete, CancellationToken annulation = default) // Envoie la création d'un match à l'API.
    {
        using var reponse = await _client.PostAsJsonAsync("api/v1/matchs", requete, OptionsJson, annulation); // Appelle POST /api/v1/matchs.
        await VerifierSuccesExpliciteAsync(reponse, annulation); // Extrait le message métier français en cas d'erreur 400/401/403.
        return await reponse.Content.ReadFromJsonAsync<MatchResume>(OptionsJson, annulation) ?? throw new InvalidOperationException("Match créé illisible."); // Lit la rencontre créée.
    }

    public async Task<MatchResume> MettreAJourMatchAsync(Guid matchId, RequeteMiseAJourMatch requete, CancellationToken annulation = default) // Met à jour le score officiel.
    {
        using var reponse = await _client.PutAsJsonAsync($"api/v1/matchs/{matchId}", requete, OptionsJson, annulation); // Appelle PUT /api/v1/matchs/{id}.
        await VerifierSuccesExpliciteAsync(reponse, annulation); // Relaye l'explication serveur en cas de refus.
        return await reponse.Content.ReadFromJsonAsync<MatchResume>(OptionsJson, annulation) ?? throw new InvalidOperationException("Match mis à jour illisible."); // Lit la réponse.
    }

    public async Task<ParticipationMatchEditable> EnregistrerParticipationAsync(Guid matchId, RequeteSaisieParticipation requete, CancellationToken annulation = default) // Enregistre les faits d'un joueur.
    {
        using var reponse = await _client.PutAsJsonAsync($"api/v1/matchs/{matchId}/participations", requete, OptionsJson, annulation); // Appelle PUT participations.
        await VerifierSuccesExpliciteAsync(reponse, annulation); // Remonte toute erreur de cohérence métier (ex. tirs cadrés > tirs).
        return await reponse.Content.ReadFromJsonAsync<ParticipationMatchEditable>(OptionsJson, annulation) ?? throw new InvalidOperationException("Participation illisible."); // Retourne la fiche validée.
    }

    public async Task<ClipVideoResume> DeposerFichierClipAsync(Guid clipId, string cheminLocalMp4, CancellationToken annulation = default) // Téléverse un fichier MP4 vers l'API.
    {
        using var formulaire = new MultipartFormDataContent(); // Prépare l'envoi multipart.
        await using var fluxFichier = File.OpenRead(cheminLocalMp4); // Ouvre le fichier sélectionné sur l'ordinateur.
        using var contenuFlux = new StreamContent(fluxFichier); // Enveloppe le flux binaire.
        contenuFlux.Headers.ContentType = new MediaTypeHeaderValue("video/mp4"); // Indique le type MIME vidéo MP4.
        formulaire.Add(contenuFlux, "fichier", Path.GetFileName(cheminLocalMp4)); // Associe le champ attendu par ClipsController.
        using var reponse = await _client.PostAsync($"api/v1/clips/{clipId}/fichier", formulaire, annulation); // Envoie le clip au serveur.
        await VerifierSuccesExpliciteAsync(reponse, annulation); // Vérifie l'acceptation par l'API.
        return await reponse.Content.ReadFromJsonAsync<ClipVideoResume>(OptionsJson, annulation) ?? throw new InvalidOperationException("Clip déposé illisible."); // Retourne le clip disponible.
    }

    public async Task<AnnotationVideoResume> AjouterAnnotationAsync(Guid clipId, RequeteAjoutAnnotation requete, CancellationToken annulation = default) // Enregistre une annotation manuelle.
    {
        using var reponse = await _client.PostAsJsonAsync($"api/v1/clips/{clipId}/annotations", requete, OptionsJson, annulation); // Envoie le minutage et la description.
        await VerifierSuccesExpliciteAsync(reponse, annulation); // Vérifie la validation serveur.
        return await reponse.Content.ReadFromJsonAsync<AnnotationVideoResume>(OptionsJson, annulation) ?? throw new InvalidOperationException("Annotation illisible."); // Lit l'annotation créée.
    }

    public async Task<AnnotationVideoResume> StatuerSurAnnotationAsync(Guid annotationId, RequeteDecisionAnnotation requete, CancellationToken annulation = default) // Valide ou rejette un brouillon.
    {
        using var reponse = await _client.PutAsJsonAsync($"api/v1/clips/annotations/{annotationId}/decision", requete, OptionsJson, annulation); // Envoie la décision humaine.
        await VerifierSuccesExpliciteAsync(reponse, annulation); // Vérifie l'enregistrement.
        return await reponse.Content.ReadFromJsonAsync<AnnotationVideoResume>(OptionsJson, annulation) ?? throw new InvalidOperationException("Décision illisible."); // Retourne l'annotation mise à jour.
    }

    public async Task<AnnotationVideoResume> ProposerBrouillonAsync(Guid clipId, CancellationToken annulation = default) // Demande une suggestion en brouillon au serveur.
    {
        using var reponse = await _client.PostAsync($"api/v1/clips/{clipId}/proposer-brouillon", content: null, annulation); // Appelle la génération de brouillon côté API.
        await VerifierSuccesExpliciteAsync(reponse, annulation); // Vérifie le résultat.
        return await reponse.Content.ReadFromJsonAsync<AnnotationVideoResume>(OptionsJson, annulation) ?? throw new InvalidOperationException("Brouillon illisible."); // Retourne la proposition en brouillon.
    }

    public async Task<byte[]?> LireOctetsMediaAsync(string urlRelative, CancellationToken annulation = default) // Télécharge les octets d'un portrait publié.
    {
        using var reponse = await _client.GetAsync(urlRelative.TrimStart('/'), annulation); // Appelle la route du média.
        if (!reponse.IsSuccessStatusCode) return null; // Ignore silencieusement un portrait absent.
        return await reponse.Content.ReadAsByteArrayAsync(annulation); // Retourne les octets de l'image.
    }

    public async Task<FicheJoueur> CreerJoueurAsync(RequeteSauvegardeJoueur requete, CancellationToken annulation = default) // Envoie la création d'un joueur.
    {
        using var reponse = await _client.PostAsJsonAsync("api/v1/joueurs", requete, OptionsJson, annulation); // Appelle POST /api/v1/joueurs.
        await VerifierSuccesExpliciteAsync(reponse, annulation); // Relaye le message métier en cas d'erreur.
        return await reponse.Content.ReadFromJsonAsync<FicheJoueur>(OptionsJson, annulation) ?? throw new InvalidOperationException("Joueur créé illisible."); // Lit la fiche créée.
    }

    public async Task<FicheJoueur> ModifierJoueurAsync(Guid joueurId, RequeteSauvegardeJoueur requete, CancellationToken annulation = default) // Envoie la modification d'un profil.
    {
        using var reponse = await _client.PutAsJsonAsync($"api/v1/joueurs/{joueurId}", requete, OptionsJson, annulation); // Appelle PUT /api/v1/joueurs/{id}.
        await VerifierSuccesExpliciteAsync(reponse, annulation); // Relaye le message métier.
        return await reponse.Content.ReadFromJsonAsync<FicheJoueur>(OptionsJson, annulation) ?? throw new InvalidOperationException("Joueur modifié illisible."); // Lit la fiche mise à jour.
    }

    public async Task<JoueurResume> DeposerPortraitAsync(Guid joueurId, string cheminLocalImage, CancellationToken annulation = default) // Téléverse ou remplace un portrait.
    {
        using var formulaire = new MultipartFormDataContent(); // Prépare l'envoi multipart.
        await using var fluxFichier = File.OpenRead(cheminLocalImage); // Ouvre l'image sélectionnée sur le poste.
        using var contenuFlux = new StreamContent(fluxFichier); // Enveloppe le flux binaire.
        contenuFlux.Headers.ContentType = new MediaTypeHeaderValue(DevinerTypeContenu(cheminLocalImage)); // Indique le type MIME de l'image.
        formulaire.Add(contenuFlux, "fichier", Path.GetFileName(cheminLocalImage)); // Associe le champ « fichier » attendu par l'API.
        using var reponse = await _client.PostAsync($"api/v1/medias/portraits/{joueurId}", formulaire, annulation); // Appelle POST portrait.
        await VerifierSuccesExpliciteAsync(reponse, annulation); // Vérifie l'acceptation par l'API.
        return await reponse.Content.ReadFromJsonAsync<JoueurResume>(OptionsJson, annulation) ?? throw new InvalidOperationException("Portrait déposé illisible."); // Lit le résumé mis à jour.
    }

    public async Task<MediaResume> AjouterPhotoGalerieAsync(Guid joueurId, string cheminLocalImage, string titre, string? description, CancellationToken annulation = default) // Ajoute une photo d'action à la galerie.
    {
        using var formulaire = new MultipartFormDataContent(); // Prépare l'envoi multipart.
        formulaire.Add(new StringContent(titre ?? string.Empty), "titre"); // Champ titre du média.
        formulaire.Add(new StringContent(description ?? string.Empty), "description"); // Champ description facultatif.
        await using var fluxFichier = File.OpenRead(cheminLocalImage); // Ouvre l'image.
        using var contenuFlux = new StreamContent(fluxFichier); // Enveloppe le flux binaire.
        contenuFlux.Headers.ContentType = new MediaTypeHeaderValue(DevinerTypeContenu(cheminLocalImage)); // Type MIME de l'image.
        formulaire.Add(contenuFlux, "fichier", Path.GetFileName(cheminLocalImage)); // Champ fichier image.
        using var reponse = await _client.PostAsync($"api/v1/joueurs/{joueurId}/medias", formulaire, annulation); // Appelle POST galerie.
        await VerifierSuccesExpliciteAsync(reponse, annulation); // Vérifie l'acceptation.
        return await reponse.Content.ReadFromJsonAsync<MediaResume>(OptionsJson, annulation) ?? throw new InvalidOperationException("Photo de galerie illisible."); // Lit la photo ajoutée.
    }

    public async Task<ClipVideoResume> CreerClipJoueurAsync(Guid joueurId, RequeteCreationClip requete, CancellationToken annulation = default) // Crée un clip sur un joueur.
    {
        using var reponse = await _client.PostAsJsonAsync($"api/v1/joueurs/{joueurId}/clips", requete, OptionsJson, annulation); // Appelle POST clip.
        await VerifierSuccesExpliciteAsync(reponse, annulation); // Relaye le message métier.
        return await reponse.Content.ReadFromJsonAsync<ClipVideoResume>(OptionsJson, annulation) ?? throw new InvalidOperationException("Clip créé illisible."); // Lit le clip créé.
    }

    private static string DevinerTypeContenu(string chemin) // Devine le type MIME à partir de l'extension du fichier image.
    {
        var extension = Path.GetExtension(chemin).ToLowerInvariant(); // Extrait l'extension en minuscules.
        return extension switch { ".png" => "image/png", ".webp" => "image/webp", ".jpg" or ".jpeg" => "image/jpeg", _ => "application/octet-stream" }; // Associe le type MIME connu.
    }

    private static async Task VerifierSuccesExpliciteAsync(HttpResponseMessage reponse, CancellationToken annulation) // Rend lisibles les erreurs métier renvoyées par l'API.
    {
        if (reponse.IsSuccessStatusCode) return; // Rien à faire lorsque le statut est 2xx.
        var detail = await reponse.Content.ReadAsStringAsync(annulation); // Lit le message renvoyé par le contrôleur.
        throw new InvalidOperationException(string.IsNullOrWhiteSpace(detail) ? $"Erreur HTTP {(int)reponse.StatusCode}." : detail.Trim('"')); // Remonte un message clair à l'écran.
    }
}

/// <summary>Interroge l'API PostgreSQL en priorité et préserve tous les écrans en mode hors ligne si l'API est coupée.</summary>
public sealed class EffectifsAvecRepli : IEffectifsService
{
    private readonly IEffectifsService _distant; // Service HTTP principal connecté à l'API.
    private readonly IEffectifsService _local; // Service mémoire déterministe pour le mode hors ligne.

    public EffectifsAvecRepli(IEffectifsService distant, IEffectifsService local) // Combine la lecture distante et le secours local.
    {
        _distant = distant; // Conserve le client HTTP.
        _local = local; // Conserve la source locale.
    }

    public bool EstHorsLigne { get; private set; } // Indique si la dernière lecture a basculé hors ligne.
    public string AdresseApi => _distant.AdresseApi; // Expose l'adresse configurée de l'API.
    public event Action? EtatSourceChange; // Informe l'en-tête principal dès que l'état change.

    private void FixerEtatHorsLigne(bool horsLigne) // Met à jour l'indicateur et prévient l'interface en cas de changement.
    {
        if (EstHorsLigne == horsLigne) return; // Évite des rafraîchissements superflus.
        EstHorsLigne = horsLigne; // Mémorise le nouvel état.
        EtatSourceChange?.Invoke(); // Déclenche la mise à jour visuelle du bandeau de connexion.
    }

    private async Task<T> LireAvecSecoursAsync<T>(Func<IEffectifsService, Task<T>> operation) // Tente l'API puis le secours hors ligne sur erreur réseau.
    {
        try
        {
            var resultat = await operation(_distant); // Interroge d'abord l'API et PostgreSQL.
            FixerEtatHorsLigne(false); // Confirme que l'API est active.
            return resultat; // Retourne les données officielles du serveur.
        }
        catch (Exception erreur) when (erreur is HttpRequestException or TaskCanceledException or JsonException) // Détecte une API arrêtée ou injoignable.
        {
            FixerEtatHorsLigne(true); // Bascule explicitement en mode hors ligne.
            return await operation(_local); // Maintient l'écran utilisable avec les données fictives locales.
        }
    }

    public Task<IReadOnlyList<EquipeResume>> LireEquipesAsync(CancellationToken annulation = default) => LireAvecSecoursAsync(s => s.LireEquipesAsync(annulation)); // Équipes avec repli.
    public Task<IReadOnlyList<JoueurResume>> LireJoueursAsync(Guid? equipeId, string? poste, CancellationToken annulation = default) => LireAvecSecoursAsync(s => s.LireJoueursAsync(equipeId, poste, annulation)); // Joueurs avec repli.
    public Task<FicheJoueur?> LireFicheAsync(Guid joueurId, CancellationToken annulation = default) => LireAvecSecoursAsync(s => s.LireFicheAsync(joueurId, annulation)); // Fiche avec repli.
    public Task<ReponseClassement> LireClassementAsync(Guid? equipeId, string? poste, string? saison = null, string? competition = null, CancellationToken annulation = default) => LireAvecSecoursAsync(s => s.LireClassementAsync(equipeId, poste, saison, competition, annulation)); // Classement avec repli via CalculateurClassement.
    public Task<IReadOnlyList<MatchResume>> LireMatchsAsync(CancellationToken annulation = default) => LireAvecSecoursAsync(s => s.LireMatchsAsync(annulation)); // Matchs avec repli.
    public Task<DetailMatchSaisie?> LireDetailMatchAsync(Guid matchId, CancellationToken annulation = default) => LireAvecSecoursAsync(s => s.LireDetailMatchAsync(matchId, annulation)); // Détail de match avec repli.

    public async Task<MatchResume> CreerMatchAsync(RequeteCreationMatch requete, CancellationToken annulation = default) // Écrit sur l'API ou en mémoire hors ligne si l'API est coupée.
        => EstHorsLigne ? await _local.CreerMatchAsync(requete, annulation) : await _distant.CreerMatchAsync(requete, annulation); // Préserve les erreurs métier 400 de l'API.

    public async Task<MatchResume> MettreAJourMatchAsync(Guid matchId, RequeteMiseAJourMatch requete, CancellationToken annulation = default) // Met à jour le score.
        => EstHorsLigne ? await _local.MettreAJourMatchAsync(matchId, requete, annulation) : await _distant.MettreAJourMatchAsync(matchId, requete, annulation); // Garde le trajet API en priorité.

    public async Task<ParticipationMatchEditable> EnregistrerParticipationAsync(Guid matchId, RequeteSaisieParticipation requete, CancellationToken annulation = default) // Saisit une participation.
        => EstHorsLigne ? await _local.EnregistrerParticipationAsync(matchId, requete, annulation) : await _distant.EnregistrerParticipationAsync(matchId, requete, annulation); // Persiste sur PostgreSQL dès que connecté.

    public async Task<ClipVideoResume> DeposerFichierClipAsync(Guid clipId, string cheminLocalMp4, CancellationToken annulation = default) // Dépose un clip MP4.
        => EstHorsLigne ? await _local.DeposerFichierClipAsync(clipId, cheminLocalMp4, annulation) : await _distant.DeposerFichierClipAsync(clipId, cheminLocalMp4, annulation); // Téléverse vers l'API si connectée.

    public async Task<AnnotationVideoResume> AjouterAnnotationAsync(Guid clipId, RequeteAjoutAnnotation requete, CancellationToken annulation = default) // Ajoute une annotation minutée.
        => EstHorsLigne ? await _local.AjouterAnnotationAsync(clipId, requete, annulation) : await _distant.AjouterAnnotationAsync(clipId, requete, annulation); // Persiste l'annotation.

    public async Task<AnnotationVideoResume> StatuerSurAnnotationAsync(Guid annotationId, RequeteDecisionAnnotation requete, CancellationToken annulation = default) // Valide ou rejette un brouillon.
        => EstHorsLigne ? await _local.StatuerSurAnnotationAsync(annotationId, requete, annulation) : await _distant.StatuerSurAnnotationAsync(annotationId, requete, annulation); // Enregistre la décision humaine.

    public async Task<AnnotationVideoResume> ProposerBrouillonAsync(Guid clipId, CancellationToken annulation = default) // Demande un brouillon d'observation.
        => EstHorsLigne ? await _local.ProposerBrouillonAsync(clipId, annulation) : await _distant.ProposerBrouillonAsync(clipId, annulation); // Crée un brouillon à vérifier.

    public async Task<byte[]?> LireOctetsMediaAsync(string urlRelative, CancellationToken annulation = default) // Lit un portrait sur l'API.
        => EstHorsLigne ? await _local.LireOctetsMediaAsync(urlRelative, annulation) : await _distant.LireOctetsMediaAsync(urlRelative, annulation); // Lit le média depuis la source active.

    public async Task<FicheJoueur> CreerJoueurAsync(RequeteSauvegardeJoueur requete, CancellationToken annulation = default) // Crée un joueur (API ou mémoire hors ligne).
        => EstHorsLigne ? await _local.CreerJoueurAsync(requete, annulation) : await _distant.CreerJoueurAsync(requete, annulation); // Préserve les erreurs métier 400.

    public async Task<FicheJoueur> ModifierJoueurAsync(Guid joueurId, RequeteSauvegardeJoueur requete, CancellationToken annulation = default) // Modifie un profil.
        => EstHorsLigne ? await _local.ModifierJoueurAsync(joueurId, requete, annulation) : await _distant.ModifierJoueurAsync(joueurId, requete, annulation); // Garde le trajet API en priorité.

    public async Task<JoueurResume> DeposerPortraitAsync(Guid joueurId, string cheminLocalImage, CancellationToken annulation = default) // Dépose un portrait.
        => EstHorsLigne ? await _local.DeposerPortraitAsync(joueurId, cheminLocalImage, annulation) : await _distant.DeposerPortraitAsync(joueurId, cheminLocalImage, annulation); // Téléverse vers l'API si connectée.

    public async Task<MediaResume> AjouterPhotoGalerieAsync(Guid joueurId, string cheminLocalImage, string titre, string? description, CancellationToken annulation = default) // Ajoute une photo de galerie.
        => EstHorsLigne ? await _local.AjouterPhotoGalerieAsync(joueurId, cheminLocalImage, titre, description, annulation) : await _distant.AjouterPhotoGalerieAsync(joueurId, cheminLocalImage, titre, description, annulation); // Persiste sur PostgreSQL dès que connecté.

    public async Task<ClipVideoResume> CreerClipJoueurAsync(Guid joueurId, RequeteCreationClip requete, CancellationToken annulation = default) // Crée un clip.
        => EstHorsLigne ? await _local.CreerClipJoueurAsync(joueurId, requete, annulation) : await _distant.CreerClipJoueurAsync(joueurId, requete, annulation); // Crée l'extrait côté serveur.
}
