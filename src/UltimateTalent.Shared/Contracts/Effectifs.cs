namespace UltimateTalent.Shared.Contracts; // Définit les données échangées entre le serveur et l'interface.

public sealed record EquipeResume(Guid Id, string Nom); // Fournit les options du filtre par équipe.
public sealed record JoueurResume(Guid Id, string Prenom, string Nom, string Club, string PostePrincipal, int? Numero, string? Portrait, string? PosteSecondaire = null, bool EstDemonstration = true); // Alimente la liste et les liens vers les fiches.

public sealed record ParticipationResume( // Décrit les faits relevés pour une rencontre, avec indicateurs détaillés facultatifs.
    Guid MatchId, DateTime DateUtc, string Competition, string Saison, // Identifiant et contexte temporel du match.
    string Equipe, string Adversaire, string PosteJoue, int MinutesJouees, // Équipes concernées, poste occupé et temps de jeu.
    int? Buts, int? PassesDecisives, // Indicateurs décisifs principaux (null si non relevés).
    int? Tirs = null, int? TirsCadres = null, // Indicateurs de tir facultatifs.
    int? DuelsTentes = null, int? DuelsGagnes = null, // Indicateurs de duel facultatifs.
    int? PassesTentees = null, int? PassesReussies = null, // Indicateurs de relance facultatifs.
    int? ArretsEffectues = null, int? TirsCadresSubis = null, // Indicateurs de gardien facultatifs.
    string? Provenance = null); // Source de la saisie (« démonstration », « saisie entraîneur », etc.).

public sealed record AnnotationVideoResume( // Décrit une observation horodatée validée ou en brouillon sur un clip.
    Guid Id, Guid ClipId, int InstantSecondes, // Identifiant et minutage en secondes dans la vidéo.
    string ActionObservee, string Origine, string StatutValidation, // Fait observé, provenance et état de validation.
    bool IdentiteIncertaine, string? ModeleIa); // Signalement d'incertitude visuelle et modèle IA éventuel.

public sealed record ClipVideoResume( // Décrit un extrait vidéo de démonstration ou déposé sur le serveur.
    Guid Id, Guid JoueurId, Guid? MatchId, string? LibelleMatch, // Références vers le joueur et le match éventuel.
    string Titre, string Description, string Origine, bool EstSynthetique, // Métadonnées d'origine et caractère synthétique.
    string NomFichierAttendu, bool FichierDisponible, string? UrlLecture, // Disponibilité réelle du fichier MP4 et adresse HTTP de lecture.
    IReadOnlyList<AnnotationVideoResume> Annotations); // Annotations minutées triées par seconde croissante.

public sealed record FicheJoueur( // Regroupe le profil complet, l'historique, les séquences vidéo et la galerie photos.
    JoueurResume Identite, string PiedFort, int? TailleCm, string Biographie, // Identité sportive du joueur.
    IReadOnlyList<ParticipationResume> Historique, // Matchs disputés du plus récent au plus ancien.
    IReadOnlyList<ClipVideoResume>? Clips = null, // Extraits vidéo associés au joueur.
    DateOnly? DateNaissance = null, int? PoidsKg = null, // Date de naissance et poids, null si non renseigné.
    string? Nationalite = null, string? Ville = null, // Nationalité et ville de résidence.
    string? CategorieAge = null, string? NiveauCompetition = null, // Catégorie d'âge et niveau de compétition (code d'énumération).
    IReadOnlyList<MediaResume>? Photos = null); // Galerie de photos d'action supplémentaires.

public sealed record DetailCritereResume(string Code, string Libelle, double Poids, double? Valeur, double? SousScore); // Explique un critère : valeur mesurée (null si inconnue) et note sur 100.
public sealed record LigneClassementResume(int? Rang, Guid JoueurId, string Prenom, string Nom, Guid EquipeId, string Equipe, string Poste, int Matchs, int Minutes, double? Score, string Statut, double Couverture, IReadOnlyList<DetailCritereResume> Details, int? Numero = null, string? Portrait = null); // Une ligne du classement ; Rang et Score sont null si le calcul est impossible.
public sealed record ReponseClassement(string Portee, string? Poste, string? Saison, string? Competition, int MinutesMinimumDefinitif, IReadOnlyList<LigneClassementResume> Lignes); // Portee vaut « Interne » (équipe filtrée) ou « Interclubs ».

public sealed record MatchResume( // Résumé d'une rencontre pour la sélection et la saisie des faits de match.
    Guid Id, DateTime DateUtc, string Saison, string Competition, string Statut, // Contexte et état de la rencontre.
    Guid EquipeDomicileId, string EquipeDomicile, Guid EquipeExterieureId, string EquipeExterieure, // Les deux équipes engagées.
    int? ButsDomicile, int? ButsExterieur, int NombreParticipations); // Score relevé et nombre de fiches joueurs saisies.

public sealed record ParticipationMatchEditable( // Fiche individuelle modifiable par un entraîneur pour un match donné.
    Guid JoueurId, string Prenom, string Nom, int? Numero, // Identité du joueur dans l'effectif.
    Guid EquipeId, string Equipe, string PosteJoue, int MinutesJouees, // Équipe représentée, rôle occupé et durée jouée.
    int? Buts, int? PassesDecisives, int? Tirs, int? TirsCadres, // Indicateurs offensifs modifiables.
    int? DuelsTentes, int? DuelsGagnes, int? PassesTentees, int? PassesReussies, // Indicateurs de duel et de passe modifiables.
    int? ArretsEffectues, int? TirsCadresSubis, string? Provenance); // Indicateurs de gardien et provenance de la donnée.

public sealed record DetailMatchSaisie(MatchResume Match, IReadOnlyList<ParticipationMatchEditable> Participations); // Regroupe la rencontre et toutes ses fiches individuelles.

public sealed record RequeteCreationMatch( // Demande de création d'une nouvelle rencontre entre deux équipes.
    Guid EquipeDomicileId, Guid EquipeExterieureId, DateTime DateUtc, // Équipes opposées et date UTC.
    string Saison, string Competition, int? ButsDomicile, int? ButsExterieur, string Statut = "Termine"); // Contexte et score initial.

public sealed record RequeteMiseAJourMatch(int? ButsDomicile, int? ButsExterieur, string Statut = "Termine"); // Mise à jour du score et du statut d'une rencontre.

public sealed record RequeteSaisieParticipation( // Demande d'enregistrement ou de correction de la fiche d'un joueur sur un match.
    Guid JoueurId, Guid EquipeId, string PosteJoue, int MinutesJouees, // Références, poste occupé et minutes jouées.
    int? Buts, int? PassesDecisives, int? Tirs, int? TirsCadres, // Indicateurs offensifs (null pour non relevé).
    int? DuelsTentes, int? DuelsGagnes, int? PassesTentees, int? PassesReussies, // Indicateurs d'activité et de précision.
    int? ArretsEffectues, int? TirsCadresSubis, string? Provenance = "saisie entraîneur"); // Indicateurs de gardien et provenance.

public sealed record RequeteAjoutAnnotation(int InstantSecondes, string ActionObservee, bool IdentiteIncertaine = false); // Saisie manuelle d'une observation minutée par un recruteur.
public sealed record RequeteDecisionAnnotation(string Decision, string? ActionCorrigee = null, int? InstantCorrigeSecondes = null); // Validation ou rejet humain d'un brouillon d'observation.

public sealed record MediaResume( // Décrit une photo d'action de la galerie, lisible depuis sa fiche joueur.
    Guid Id, string Titre, string Description, // Identifiant et légende de la photo.
    string UrlLecture, string TypeMedia, DateTime CreeLeUtc); // Adresse HTTP de lecture, type et date de création.

public sealed record RequeteSauvegardeJoueur( // Décrit la création ou la modification d'un profil joueur par un utilisateur autorisé.
    string Prenom, string Nom, DateOnly DateNaissance, // Identité et date de naissance.
    string Club, int? Numero, // Club actuel et numéro de maillot.
    string PostePrincipal, string? PosteSecondaire, // Postes principal et secondaire (codes d'énumération).
    string PiedFort, int? TailleCm, int? PoidsKg, // Pied fort, taille et poids.
    string Nationalite, string Ville, // Nationalité et ville de résidence.
    string CategorieAge, string NiveauCompetition, // Catégorie d'âge et niveau sportif (code d'énumération).
    string Biographie, bool EstDemonstration); // Biographie et indicateur de profil fictif.

public sealed record RequeteCreationClip( // Décrit la création d'un nouvel extrait vidéo sur n'importe quel joueur.
    string Titre, string Description, // Titre et repères visuels du clip.
    Guid? MatchId = null, // Rencontre associée facultative.
    bool EstSynthetique = false, // Vrai pour une vidéo de démonstration générée.
    string Origine = "Dépôt local"); // Provenance affichée du clip.
