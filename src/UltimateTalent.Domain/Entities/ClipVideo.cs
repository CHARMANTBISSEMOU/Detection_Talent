using UltimateTalent.Domain.Common; // Fournit l'identifiant unique et l'exception métier commune.

namespace UltimateTalent.Domain.Entities; // Regroupe les entités métier du recrutement sportif.

public sealed class ClipVideo : Entity // Représente un extrait vidéo rattaché à un joueur et éventuellement à un match.
{
    public Guid JoueurId { get; set; } // Identifie le profil joueur filmé dans l'extrait.
    public Guid? MatchId { get; set; } // Relie facultativement la vidéo à une rencontre enregistrée.
    public Guid? MediaId { get; set; } // Référence la fiche Media générale lorsque le fichier physique est déposé.
    public string Titre { get; set; } = string.Empty; // Titre court présenté dans la fiche joueur.
    public string Description { get; set; } = string.Empty; // Contexte visuel (couleurs de maillot, numéro, action attendue).
    public string Origine { get; set; } = string.Empty; // Provenance du clip (ex. « Démonstration — vidéo générée » ou « Dépôt local »).
    public bool EstSynthetique { get; set; } // Indique si la séquence provient d'une génération synthétique de démonstration.
    public string NomFichierAttendu { get; set; } = string.Empty; // Nom du fichier MP4 attendu ou importé (ex. nolan-avelis-centre-en-retrait.mp4).
    public string? CleStockage { get; set; } // Clé relative dans le dossier local des médias une fois le fichier présent.
    public DateTime CreeLeUtc { get; set; } = DateTime.UtcNow; // Date d'enregistrement de la fiche vidéo en UTC.
}

public sealed class AnnotationVideo : Entity // Enregistre une observation minutée humaine, simulée ou proposée par l'IA.
{
    public const string StatutBrouillon = "Brouillon"; // Proposition en attente de relecture par un recruteur ou entraîneur.
    public const string StatutValidee = "Validee"; // Observation confirmée par un humain et affichée comme référence.
    public const string StatutRejetee = "Rejetee"; // Proposition écartée après vérification humaine.

    public Guid ClipId { get; private set; } // Relie l'annotation à son extrait vidéo.
    public int InstantSecondes { get; private set; } // Position temporelle dans la vidéo, exprimée en secondes entières.
    public string ActionObservee { get; private set; } = string.Empty; // Fait de jeu décrit de manière observable.
    public string Origine { get; private set; } = string.Empty; // Source (« Humaine », « SimulationDemonstration » ou « SuggestionIa »).
    public string StatutValidation { get; private set; } = StatutBrouillon; // État courant dans le cycle de validation humaine.
    public bool IdentiteIncertaine { get; private set; } // Signale un doute sur le numéro ou une sortie du cadre caméra.
    public string? ModeleIa { get; private set; } // Nom et version du modèle utilisé lorsqu'il s'agit d'une suggestion automatique.
    public DateTime CreeeLeUtc { get; init; } = DateTime.UtcNow; // Horodatage UTC de la création de l'annotation.

    private AnnotationVideo() { } // Constructeur réservé à Entity Framework Core lors du chargement depuis PostgreSQL.

    public AnnotationVideo(Guid clipId, int instantSecondes, string actionObservee, string origine, string statutValidation, bool identiteIncertaine = false, string? modeleIa = null) // Valide les règles métier à la création.
    {
        if (instantSecondes < 0) // Empêche un minutage négatif impossible dans un lecteur vidéo.
        {
            throw new DomainException("Le minutage d'une annotation vidéo doit être positif ou nul."); // Refuse la saisie invalide.
        }

        if (string.IsNullOrWhiteSpace(actionObservee)) // Exige une description lisible de l'action observée.
        {
            throw new DomainException("La description de l'action observée est obligatoire."); // Bloque une annotation vide.
        }

        if (statutValidation is not (StatutBrouillon or StatutValidee or StatutRejetee)) // Vérifie que le statut appartient aux trois états reconnus.
        {
            throw new DomainException("Le statut de validation de l'annotation est invalide."); // Signale un statut inconnu.
        }

        ClipId = clipId; // Conserve la référence de l'extrait vidéo.
        InstantSecondes = instantSecondes; // Enregistre la seconde ciblée dans l'extrait.
        ActionObservee = actionObservee.Trim(); // Nettoie les espaces superflus autour de la description.
        Origine = string.IsNullOrWhiteSpace(origine) ? "Humaine" : origine.Trim(); // Garantit une origine renseignée.
        StatutValidation = statutValidation; // Fixe l'état initial (validé d'emblée pour une saisie manuelle, brouillon pour l'IA).
        IdentiteIncertaine = identiteIncertaine; // Mémorise l'alerte éventuelle de visibilité du joueur.
        ModeleIa = string.IsNullOrWhiteSpace(modeleIa) ? null : modeleIa.Trim(); // Conserve la traçabilité du modèle s'il existe.
    }

    public void AppliquerDecisionHumaine(string decision, string? actionCorrigee, int? instantCorrigeSecondes) // Permet de corriger puis valider ou rejeter un brouillon.
    {
        if (decision is not (StatutValidee or StatutRejetee)) // N'autorise qu'une décision finale explicite.
        {
            throw new DomainException("La décision doit être 'Validee' ou 'Rejetee'."); // Rejette une transition floue.
        }

        if (instantCorrigeSecondes.HasValue) // Applique une correction éventuelle du minutage par le recruteur.
        {
            if (instantCorrigeSecondes.Value < 0) // Vérifie que le nouveau minutage reste valide.
            {
                throw new DomainException("Le minutage corrigé doit être positif ou nul."); // Refuse une seconde négative.
            }

            InstantSecondes = instantCorrigeSecondes.Value; // Met à jour le minutage retenu.
        }

        if (!string.IsNullOrWhiteSpace(actionCorrigee)) // Applique une reformulation éventuelle de l'observation.
        {
            ActionObservee = actionCorrigee.Trim(); // Remplace le texte par la version revue humainement.
        }

        StatutValidation = decision; // Enregistre la validation ou le rejet définitif.
    }
}
