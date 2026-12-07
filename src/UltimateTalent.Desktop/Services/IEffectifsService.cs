using UltimateTalent.Shared.Contracts; // Fournit les contrats partagés entre le serveur et le client Avalonia.

namespace UltimateTalent.Desktop.Services; // Regroupe les accès aux données de l'interface.

/// <summary>Décrit la source des effectifs, du classement, des matchs et des clips (HTTP avec repli local).</summary>
public interface IEffectifsService
{
    bool EstHorsLigne { get; } // Vrai lorsque la dernière opération a dû utiliser les données locales de secours.
    string AdresseApi { get; } // Adresse HTTP configurée pour l'API (ex. http://localhost:5080/).
    event Action? EtatSourceChange; // Notifie la fenêtre principale d'un passage entre API connectée et mode hors ligne.

    Task<IReadOnlyList<EquipeResume>> LireEquipesAsync(CancellationToken annulation = default); // Lit les options du filtre d'équipe.
    Task<IReadOnlyList<JoueurResume>> LireJoueursAsync(Guid? equipeId, string? poste, CancellationToken annulation = default); // Lit les profils filtrés.
    Task<FicheJoueur?> LireFicheAsync(Guid joueurId, CancellationToken annulation = default); // Lit une fiche avec historique et vidéos.
    Task<ReponseClassement> LireClassementAsync(Guid? equipeId, string? poste, string? saison = null, string? competition = null, CancellationToken annulation = default); // Lit le classement par rôle.

    Task<IReadOnlyList<MatchResume>> LireMatchsAsync(CancellationToken annulation = default); // Lit les rencontres pour la saisie entraîneur.
    Task<DetailMatchSaisie?> LireDetailMatchAsync(Guid matchId, CancellationToken annulation = default); // Lit une rencontre et ses fiches individuelles.
    Task<MatchResume> CreerMatchAsync(RequeteCreationMatch requete, CancellationToken annulation = default); // Crée une nouvelle rencontre.
    Task<MatchResume> MettreAJourMatchAsync(Guid matchId, RequeteMiseAJourMatch requete, CancellationToken annulation = default); // Corrige le score d'un match.
    Task<ParticipationMatchEditable> EnregistrerParticipationAsync(Guid matchId, RequeteSaisieParticipation requete, CancellationToken annulation = default); // Saisit ou corrige les faits d'un joueur.

    Task<ClipVideoResume> DeposerFichierClipAsync(Guid clipId, string cheminLocalMp4, CancellationToken annulation = default); // Envoie un fichier MP4 vers le serveur.
    Task<AnnotationVideoResume> AjouterAnnotationAsync(Guid clipId, RequeteAjoutAnnotation requete, CancellationToken annulation = default); // Ajoute une observation minutée manuelle.
    Task<AnnotationVideoResume> StatuerSurAnnotationAsync(Guid annotationId, RequeteDecisionAnnotation requete, CancellationToken annulation = default); // Valide ou rejette un brouillon.
    Task<AnnotationVideoResume> ProposerBrouillonAsync(Guid clipId, CancellationToken annulation = default); // Demande une proposition en brouillon à vérifier.
    Task<byte[]?> LireOctetsMediaAsync(string urlRelative, CancellationToken annulation = default); // Télécharge un portrait ou une photo lorsqu'il est publié.

    Task<FicheJoueur> CreerJoueurAsync(RequeteSauvegardeJoueur requete, CancellationToken annulation = default); // Crée un nouveau joueur (compte technique + profil).
    Task<FicheJoueur> ModifierJoueurAsync(Guid joueurId, RequeteSauvegardeJoueur requete, CancellationToken annulation = default); // Met à jour le profil éditable d'un joueur existant.
    Task<JoueurResume> DeposerPortraitAsync(Guid joueurId, string cheminLocalImage, CancellationToken annulation = default); // Téléverse ou remplace le portrait.
    Task<MediaResume> AjouterPhotoGalerieAsync(Guid joueurId, string cheminLocalImage, string titre, string? description, CancellationToken annulation = default); // Ajoute une photo d'action à la galerie.
    Task<ClipVideoResume> CreerClipJoueurAsync(Guid joueurId, RequeteCreationClip requete, CancellationToken annulation = default); // Crée un nouvel extrait vidéo sur un joueur.
}
