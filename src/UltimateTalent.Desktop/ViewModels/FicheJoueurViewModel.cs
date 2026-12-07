using System.Collections.ObjectModel; // Fournit les collections observables d'historique et de vidéos.
using System.Diagnostics; // Ouvre un fichier vidéo MP4 dans le lecteur du poste si demandé.
using Avalonia.Media; // Fournit IBrush pour les fonds d'annotations et états de fichiers.
using Avalonia.Media.Imaging; // Décode l'image de portrait lorsqu'un fichier est disponible.
using CommunityToolkit.Mvvm.ComponentModel; // Génère les propriétés observables MVVM.
using CommunityToolkit.Mvvm.Input; // Génère les commandes d'annotation et de validation.
using UltimateTalent.Desktop.Services; // Accède au client HTTP ou au repli local.
using UltimateTalent.Shared.Contracts; // Utilise les contrats FicheJoueur, ClipVideoResume et AnnotationVideoResume.

namespace UltimateTalent.Desktop.ViewModels; // Regroupe les modèles de vue Avalonia.

/// <summary>Représente un choix de match dans le formulaire de nouveau clip vidéo.</summary>
public sealed record OptionMatch(Guid Id, string Libelle) // Associe un match à son libellé lisible.
{
    public override string ToString() => Libelle; // Affiche le libellé dans la liste déroulante.
}

/// <summary>Représente une annotation minutée (validée ou brouillon) avec ses commandes de navigation et décision.</summary>
public sealed partial class AnnotationItemViewModel : ViewModelBase
{
    private readonly Action<int, string> _pointerMinutage; // Positionne le repère temporel du clip sur la seconde choisie.
    private readonly Func<Guid, string, string?, int?, Task> _statuer; // Envoie la validation ou le rejet humain au serveur.

    public AnnotationItemViewModel(AnnotationVideoResume source, Action<int, string> pointerMinutage, Func<Guid, string, string?, int?, Task> statuer) // Prépare l'annotation.
    {
        Source = source; // Conserve les données de l'annotation.
        _pointerMinutage = pointerMinutage; // Mémorise l'action de saut temporel.
        _statuer = statuer; // Mémorise l'action de décision humaine.
        _texteModifiable = source.ActionObservee; // Préremplit la zone de correction d'un brouillon.
        _secondeModifiable = source.InstantSecondes.ToString(); // Préremplit la seconde corrigible.
    }

    public AnnotationVideoResume Source { get; } // Données reçues du serveur.
    public string MinutageAffiche => $"{Source.InstantSecondes / 60:00}:{Source.InstantSecondes % 60:00}"; // Format MM:SS (ex. 00:04).
    public string BoutonMinutage => $"Aller à {MinutageAffiche}"; // Texte du bouton de saut dans la vidéo.
    public bool EstBrouillon => Source.StatutValidation == "Brouillon"; // Active les boutons Valider / Rejeter.
    public bool EstValidee => Source.StatutValidation == "Validee"; // Indique une observation retenue.
    public bool AfficherAlerteIdentite => Source.IdentiteIncertaine; // Affiche un avertissement si le numéro est incertain.
    public string BadgeOrigine => Source.Origine switch // Libellé explicite de provenance exigé par le plan.
    {
        "SimulationDemonstration" => "Test du parcours — annotation simulée", // Marque explicitement la simulation.
        "SuggestionIa" => Source.StatutValidation == "Brouillon" ? "Suggestion IA — brouillon à vérifier" : $"Suggestion IA ({Source.StatutValidation})", // Trace l'IA.
        _ => "Annotation manuelle recruteur", // Saisie humaine directe.
    };
    public string DetailModele => string.IsNullOrWhiteSpace(Source.ModeleIa) ? string.Empty : $"Modèle : {Source.ModeleIa}"; // Trace le modèle utilisé.
    public bool AModele => !string.IsNullOrWhiteSpace(Source.ModeleIa); // Affiche la ligne modèle uniquement si renseignée.
    public IBrush CouleurFond => Brush.Parse(Source.StatutValidation == "Validee" ? "#0F1E19" : Source.StatutValidation == "Brouillon" ? "#231B0F" : "#1B1619"); // Différencie validé, brouillon et rejeté.

    [ObservableProperty] private string _texteModifiable; // Permet au recruteur de reformuler le brouillon avant validation.
    [ObservableProperty] private string _secondeModifiable; // Permet de corriger la seconde avant validation.

    [RelayCommand] private void AllerAuMinutage() => _pointerMinutage(Source.InstantSecondes, Source.ActionObservee); // Positionne la lecture sur cet instant.
    [RelayCommand] private Task ValiderAsync() => _statuer(Source.Id, "Validee", TexteModifiable, int.TryParse(SecondeModifiable, out var s) ? s : null); // Valide après éventuelle correction.
    [RelayCommand] private Task RejeterAsync() => _statuer(Source.Id, "Rejetee", null, null); // Écarte le brouillon.
}

/// <summary>Présente un extrait vidéo associé au joueur, ses annotations minutées et la saisie manuelle.</summary>
public sealed partial class ClipItemViewModel : ViewModelBase
{
    private readonly IEffectifsService _effectifs; // Service d'appel vers l'API.
    private readonly Func<Task> _rechargerFiche; // Recharge la fiche après modification.

    public ClipItemViewModel(ClipVideoResume source, IEffectifsService effectifs, Func<Task> rechargerFiche) // Initialise la carte d'un clip.
    {
        Source = source; // Conserve les métadonnées du clip.
        _effectifs = effectifs; // Conserve le service.
        _rechargerFiche = rechargerFiche; // Conserve l'action de rafraîchissement.
        Annotations = new ObservableCollection<AnnotationItemViewModel>(source.Annotations.Select(a => new AnnotationItemViewModel(a, PointerMinutage, StatuerAsync))); // Charge les annotations triées.
        var premiere = source.Annotations.FirstOrDefault(); // Cherche un premier repère temporel.
        _repereCourant = premiere is not null ? $"Repère prêt : {premiere.InstantSecondes / 60:00}:{premiere.InstantSecondes % 60:00} — {premiere.ActionObservee}" : "Cliquez sur le minutage d'une annotation pour cibler l'action."; // Message initial du lecteur.
    }

    public ClipVideoResume Source { get; } // Données du clip.
    public Guid Id => Source.Id; // Identifiant du clip pour le dépôt MP4 depuis la vue.
    public string Titre => Source.Titre; // Titre de l'extrait.
    public string Description => Source.Description; // Repères visuels (couleur de maillot et numéro).
    public string EtiquetteOrigine => Source.Origine; // Ex. « Démonstration — vidéo générée ».
    public string MatchAssocie => Source.LibelleMatch ?? "Match de démonstration associé"; // Rencontre liée.
    public bool FichierDisponible => Source.FichierDisponible; // Vrai si le MP4 est présent sur le serveur.
    public string EtatFichier => Source.FichierDisponible ? $"Fichier MP4 disponible ({Source.NomFichierAttendu})" : $"Ressource MP4 encore attendue : {Source.NomFichierAttendu}"; // Distingue fourni et attendu.
    public IBrush CouleurEtatFichier => Brush.Parse(Source.FichierDisponible ? "#22C55E" : "#FBBF24"); // Vert si fourni, ambre si attendu.
    public ObservableCollection<AnnotationItemViewModel> Annotations { get; } // Liste des observations horodatées.

    [ObservableProperty] private string _repereCourant; // Affiche la position temporelle sélectionnée par le recruteur.
    [ObservableProperty] private int _secondeSelectionnee; // Seconde courante sélectionnée.
    [ObservableProperty] private string _nouvelleSecondeTexte = "2"; // Seconde saisie pour une nouvelle annotation manuelle.
    [ObservableProperty] private string _nouvelleActionTexte = ""; // Observation manuelle à enregistrer.
    [ObservableProperty] private string? _messageClip; // Retour d'opération sur ce clip.

    private void PointerMinutage(int seconde, string action) // Cible une seconde précise à partir d'une annotation.
    {
        SecondeSelectionnee = seconde; // Mémorise la seconde demandée.
        RepereCourant = Source.FichierDisponible // Adapte l'indication selon la présence réelle du MP4.
            ? $"Lecture positionnée à {seconde / 60:00}:{seconde % 60:00} sur {Source.NomFichierAttendu} — {action}" // Indique l'instant prêt à ouvrir.
            : $"Minutage ciblé à {seconde / 60:00}:{seconde % 60:00} (en attente du fichier {Source.NomFichierAttendu}) — {action}"; // Permet de tester le parcours même sans MP4.
    }

    [RelayCommand]
    private void OuvrirLecteurExterne() // Ouvre l'URL du flux MP4 dans le lecteur du poste lorsque le fichier est déposé.
    {
        if (!Source.FichierDisponible || string.IsNullOrWhiteSpace(Source.UrlLecture)) // Vérifie que la vidéo existe.
        {
            MessageClip = $"Déposez d'abord le fichier {Source.NomFichierAttendu} pour lancer la lecture vidéo."; // Explique pourquoi le lecteur ne s'ouvre pas.
            return; // Arrête l'action sans erreur.
        }

        var cible = Source.UrlLecture.StartsWith("http", StringComparison.OrdinalIgnoreCase) || File.Exists(Source.UrlLecture) // Gère URL complète ou chemin hors ligne.
            ? Source.UrlLecture // Utilise directement le chemin.
            : $"{_effectifs.AdresseApi.TrimEnd('/')}/{Source.UrlLecture.TrimStart('/')}#t={SecondeSelectionnee}"; // Ajoute l'ancre temporelle #t=seconde sur le flux HTTP !
        Process.Start(new ProcessStartInfo { FileName = cible, UseShellExecute = true }); // Délègue l'ouverture au navigateur ou lecteur local.
        MessageClip = $"Ouverture demandée à {SecondeSelectionnee / 60:00}:{SecondeSelectionnee % 60:00}."; // Confirme l'action.
    }

    [RelayCommand]
    private async Task AjouterAnnotationManuelleAsync() // Enregistre une observation minutée saisie par le recruteur.
    {
        if (!int.TryParse(NouvelleSecondeTexte.Trim(), out var sec) || sec < 0) { MessageClip = "Indiquez une seconde entière positive ou nulle."; return; } // Valide la seconde.
        if (string.IsNullOrWhiteSpace(NouvelleActionTexte)) { MessageClip = "Décrivez l'action observée avant d'ajouter l'annotation."; return; } // Exige un texte.
        try
        {
            await _effectifs.AjouterAnnotationAsync(Source.Id, new RequeteAjoutAnnotation(sec, NouvelleActionTexte.Trim())); // Enregistre côté serveur.
            NouvelleActionTexte = ""; // Vide le champ après succès.
            await _rechargerFiche(); // Rafraîchit la fiche pour afficher l'annotation triée.
        }
        catch (Exception erreur) { MessageClip = erreur.Message; } // Affiche toute erreur éventuelle.
    }

    [RelayCommand]
    private async Task ProposerBrouillonAsync() // Demande une suggestion en brouillon à vérifier humainement.
    {
        try
        {
            await _effectifs.ProposerBrouillonAsync(Source.Id); // Appelle l'API (mode local sans clé externe par défaut).
            await _rechargerFiche(); // Recharge les annotations avec le nouveau brouillon.
        }
        catch (Exception erreur) { MessageClip = erreur.Message; } // Signale l'erreur éventuelle.
    }

    public async Task DeposerMp4LocalAsync(string cheminMp4) // Appelé par la vue après sélection d'un fichier MP4 sur le disque.
    {
        try
        {
            await _effectifs.DeposerFichierClipAsync(Source.Id, cheminMp4); // Téléverse le MP4 vers l'API et enregistre sa clé dans PostgreSQL.
            await _rechargerFiche(); // Met immédiatement le clip à l'état « disponible ».
        }
        catch (Exception erreur) { MessageClip = erreur.Message; } // Affiche le message d'erreur si refusé.
    }

    private async Task StatuerAsync(Guid annotationId, string decision, string? texteCorrige, int? secondeCorrigee) // Valide ou rejette un brouillon.
    {
        try
        {
            await _effectifs.StatuerSurAnnotationAsync(annotationId, new RequeteDecisionAnnotation(decision, texteCorrige, secondeCorrigee)); // Persiste la décision humaine.
            await _rechargerFiche(); // Met à jour le statut à l'écran.
        }
        catch (Exception erreur) { MessageClip = erreur.Message; } // Affiche toute erreur métier.
    }
}

/// <summary>Écran complet d'un joueur : portrait, identité, volume de données, matchs et analyse vidéo.</summary>
public partial class FicheJoueurViewModel : ViewModelBase
{
    private readonly IEffectifsService _effectifs; // Source HTTP avec repli local.
    private readonly Guid _joueurId; // Identifiant stable du joueur affiché.
    private readonly Action _revenir; // Retour vers l'écran d'origine (Joueurs, Classements ou Comparaison).
    private FicheJoueur? _ficheCourante; // Fiche brute conservée pour préremplir le formulaire d'édition.
    private int _auxPortrait; // Compteur d'anti-cache pour rafraîchir le portrait après dépôt.

    public FicheJoueurViewModel(IEffectifsService effectifs, Guid joueurId, Action revenir) // Prépare l'écran de fiche.
    {
        _effectifs = effectifs; // Conserve la source.
        _joueurId = joueurId; // Conserve l'identifiant du joueur.
        _revenir = revenir; // Conserve l'action de retour.
        _postePrincipalEdition = LibellesSportifs.PostesIndividuels[0]; // Gardien par défaut.
        _posteSecondaireEdition = new OptionPoste("", "Non précisé"); // Aucun poste secondaire par défaut.
        _piedFortEdition = LibellesSportifs.Pieds[0]; // Pied droit par défaut.
        _niveauEdition = LibellesSportifs.Niveaux[0]; // Niveau régional par défaut.
        _ = ChargerAsync(); // Démarre la lecture complète.
    }

    [ObservableProperty] private bool _estEnChargement = true; // Chargement en cours.
    [ObservableProperty] private bool _auUneErreur; // Erreur éventuelle.
    [ObservableProperty] private bool _ficheIndisponible; // Joueur introuvable ou privé.
    [ObservableProperty] private bool _afficherFiche; // Fiche prête à afficher.
    [ObservableProperty] private string? _messageErreur; // Message d'erreur.

    [ObservableProperty] private string _nomComplet = ""; // Prénom et nom.
    [ObservableProperty] private string _initiale = "?"; // Initiale de l'avatar de secours.
    [ObservableProperty] private Bitmap? _imagePortrait; // Image de portrait si le fichier est présent sur le serveur.
    [ObservableProperty] private bool _portraitDisponible; // Vrai si une image réelle est chargée.
    [ObservableProperty] private bool _portraitAbsent = true; // Vrai tant que le portrait définitif est attendu.
    [ObservableProperty] private string _postePrincipal = ""; // Poste principal en français.
    [ObservableProperty] private string _posteSecondaire = ""; // Poste secondaire en français.
    [ObservableProperty] private string _club = ""; // Club actuel.
    [ObservableProperty] private string _numeroAffiche = ""; // Numéro de maillot.
    [ObservableProperty] private string _piedFortLibelle = ""; // Pied fort en français.
    [ObservableProperty] private string _tailleAffiche = ""; // Taille en centimètres.
    [ObservableProperty] private string _biographie = ""; // Biographie.
    [ObservableProperty] private string _volumeDonneesResume = ""; // Résumé immédiat du volume de matchs et minutes.
    [ObservableProperty] private ObservableCollection<LigneMatchViewModel> _historique = new(); // Matchs joués.
    [ObservableProperty] private ObservableCollection<ClipItemViewModel> _clips = new(); // Extraits vidéo associés.
    [ObservableProperty] private ObservableCollection<MediaResume> _photos = new(); // Galerie photos du joueur.
    [ObservableProperty] private bool _aucunClip = true; // Vrai si le joueur ne fait pas partie des trois profils filmés.

    [RelayCommand] private void Revenir() => _revenir(); // Retourne à l'écran précédent.

    public async Task ChargerAsync() // Charge ou recharge la fiche, le portrait éventuel et les clips.
    {
        EstEnChargement = true; AuUneErreur = false; FicheIndisponible = false; AfficherFiche = false; MessageErreur = null; // Réinitialise les états.
        try
        {
            var fiche = await _effectifs.LireFicheAsync(_joueurId); // Lit la fiche depuis l'API (ou secours local).
            if (fiche is null) { FicheIndisponible = true; return; } // Gère un statut 404.
            _ficheCourante = fiche; // Conserve la fiche brute pour préremplir le formulaire d'édition.

            NomComplet = $"{fiche.Identite.Prenom} {fiche.Identite.Nom}"; // Assemble le nom complet.
            Initiale = string.IsNullOrEmpty(fiche.Identite.Prenom) ? "?" : fiche.Identite.Prenom[..1]; // Extrait l'initiale.
            PostePrincipal = LibellesSportifs.TraduirePoste(fiche.Identite.PostePrincipal); // Traduit le poste principal.
            PosteSecondaire = string.IsNullOrWhiteSpace(fiche.Identite.PosteSecondaire) ? "Non précisé" : LibellesSportifs.TraduirePoste(fiche.Identite.PosteSecondaire); // Traduit le poste secondaire.
            Club = fiche.Identite.Club; // Conserve le club.
            NumeroAffiche = fiche.Identite.Numero is { } numero ? $"N° {numero}" : "N° —"; // Formate le numéro.
            PiedFortLibelle = fiche.PiedFort switch { "Right" => "Droit", "Left" => "Gauche", "Both" => "Les deux", _ => "Non renseigné" }; // Traduit le pied.
            TailleAffiche = fiche.TailleCm is { } taille ? $"{taille} cm" : "—"; // Formate la taille.
            Biographie = fiche.Biographie; // Conserve la biographie.

            var totalMinutes = fiche.Historique.Sum(m => m.MinutesJouees); // Additionne le temps de jeu total.
            var totalButs = fiche.Historique.Where(m => m.Buts.HasValue).Sum(m => m.Buts!.Value); // Additionne les buts connus.
            VolumeDonneesResume = $"{fiche.Historique.Count} match(s) enregistré(s) · {totalMinutes} minutes jouées · {totalButs} but(s)"; // Informe d'emblée le recruteur.

            ImagePortrait = null; PortraitDisponible = false; PortraitAbsent = true; // Prépare l'état portrait par défaut.
            if (!string.IsNullOrWhiteSpace(fiche.Identite.Portrait)) // Tente de télécharger le portrait s'il est annoncé par l'API.
            {
                var urlPortrait = _auxPortrait > 0 && !File.Exists(fiche.Identite.Portrait) ? $"{fiche.Identite.Portrait}?v={_auxPortrait}" : fiche.Identite.Portrait; // Ajoute un anti-cache HTTP uniquement après un dépôt.
                var octets = await _effectifs.LireOctetsMediaAsync(urlPortrait); // Récupère l'image depuis l'API.
                if (octets is { Length: > 0 }) // Décode uniquement si l'image est valide.
                {
                    using var memoire = new MemoryStream(octets); // Flux mémoire pour Avalonia.
                    ImagePortrait = new Bitmap(memoire); // Crée l'image affichable.
                    PortraitDisponible = true; PortraitAbsent = false; // Bascule de l'avatar marqué au vrai portrait.
                }
            }

            Historique = new ObservableCollection<LigneMatchViewModel>(fiche.Historique.Select(l => new LigneMatchViewModel(l))); // Construit l'historique détaillé.
            Photos = new ObservableCollection<MediaResume>(fiche.Photos ?? Array.Empty<MediaResume>()); // Charge la galerie photos.
            var listeClips = (fiche.Clips ?? Array.Empty<ClipVideoResume>()).Select(c => new ClipItemViewModel(c, _effectifs, ChargerAsync)).ToList(); // Prépare les clips.
            Clips = new ObservableCollection<ClipItemViewModel>(listeClips); // Alimente la section vidéo.
            AucunClip = Clips.Count == 0; // Affiche un message explicite pour les 30 profils sans clip prévu.
            AfficherFiche = true; // Révèle la fiche complète.
        }
        catch (Exception erreur) // Intercepte une panne de lecture.
        {
            AuUneErreur = true; // Active le bloc d'erreur.
            MessageErreur = $"Impossible de charger la fiche : {erreur.Message}"; // Précise l'erreur.
        }
        finally
        {
            EstEnChargement = false; // Arrête l'indicateur de chargement.
        }
    }

    // ---------- Édition du profil ----------
    [ObservableProperty] private bool _estEnEdition; // Vrai quand le panneau d'édition est affiché.
    [ObservableProperty] private string _editionPrenom = ""; // Prénom en édition.
    [ObservableProperty] private string _editionNom = ""; // Nom en édition.
    [ObservableProperty] private string _editionDateNaissance = ""; // Date de naissance AAAA-MM-JJ.
    [ObservableProperty] private string _editionClub = ""; // Club en édition.
    [ObservableProperty] private string _editionNumero = ""; // Numéro en édition.
    [ObservableProperty] private OptionPoste _postePrincipalEdition; // Poste principal en édition.
    [ObservableProperty] private OptionPoste _posteSecondaireEdition; // Poste secondaire en édition.
    [ObservableProperty] private OptionPoste _piedFortEdition; // Pied fort en édition.
    [ObservableProperty] private string _editionTaille = ""; // Taille en édition.
    [ObservableProperty] private string _editionPoids = ""; // Poids en édition.
    [ObservableProperty] private string _editionNationalite = ""; // Nationalité en édition.
    [ObservableProperty] private string _editionVille = ""; // Ville en édition.
    [ObservableProperty] private string _editionCategorieAge = "Seniors"; // Catégorie d'âge en édition.
    [ObservableProperty] private OptionPoste _niveauEdition; // Niveau de compétition en édition.
    [ObservableProperty] private string _editionBiographie = ""; // Biographie en édition.
    [ObservableProperty] private string? _messageEdition; // Message de l'édition.

    public IReadOnlyList<OptionPoste> PostesEdition => LibellesSportifs.PostesIndividuels; // Postes principaux.
    public IReadOnlyList<OptionPoste> PostesSecondairesEdition => new[] { new OptionPoste("", "Non précisé") }.Concat(LibellesSportifs.PostesIndividuels).ToList(); // Postes secondaires.
    public IReadOnlyList<OptionPoste> PiedsEdition => LibellesSportifs.Pieds; // Pieds forts.
    public IReadOnlyList<OptionPoste> NiveauxEdition => LibellesSportifs.Niveaux; // Niveaux de compétition.
    public IReadOnlyList<string> CategoriesEdition => LibellesSportifs.CategoriesAge; // Catégories d'âge.

    [RelayCommand]
    private void OuvrirEdition() // Prépare le panneau d'édition à partir de la fiche chargée.
    {
        if (_ficheCourante is null) return; // Rien à éditer sans fiche.
        var fiche = _ficheCourante; // Fiche brute.
        EditionPrenom = fiche.Identite.Prenom; EditionNom = fiche.Identite.Nom; // Identité.
        EditionDateNaissance = fiche.DateNaissance?.ToString("yyyy-MM-dd") ?? ""; // Date.
        EditionClub = fiche.Identite.Club; // Club.
        EditionNumero = fiche.Identite.Numero?.ToString() ?? ""; // Numéro.
        PostePrincipalEdition = PostesEdition.FirstOrDefault(p => p.Code == fiche.Identite.PostePrincipal) ?? PostesEdition[0]; // Poste principal.
        PosteSecondaireEdition = PostesSecondairesEdition.FirstOrDefault(p => p.Code == (fiche.Identite.PosteSecondaire ?? "")) ?? PostesSecondairesEdition[0]; // Poste secondaire.
        PiedFortEdition = PiedsEdition.FirstOrDefault(p => p.Code == fiche.PiedFort) ?? PiedsEdition[0]; // Pied fort.
        EditionTaille = fiche.TailleCm?.ToString() ?? ""; // Taille.
        EditionPoids = fiche.PoidsKg?.ToString() ?? ""; // Poids.
        EditionNationalite = fiche.Nationalite ?? ""; // Nationalité.
        EditionVille = fiche.Ville ?? ""; // Ville.
        EditionCategorieAge = string.IsNullOrWhiteSpace(fiche.CategorieAge) ? "Seniors" : fiche.CategorieAge; // Catégorie.
        NiveauEdition = NiveauxEdition.FirstOrDefault(n => n.Code == fiche.NiveauCompetition) ?? NiveauxEdition[0]; // Niveau.
        EditionBiographie = fiche.Biographie; // Biographie.
        EstEnEdition = true; MessageEdition = null; // Affiche le panneau.
    }

    [RelayCommand] private void AnnulerEdition() => EstEnEdition = false; // Ferme sans enregistrer.

    [RelayCommand]
    private async Task EnregistrerModificationsAsync() // Enregistre les modifications du profil.
    {
        try
        {
            if (string.IsNullOrWhiteSpace(EditionPrenom) || string.IsNullOrWhiteSpace(EditionNom)) { MessageEdition = "Le prénom et le nom sont obligatoires."; return; } // Identité.
            if (!DateOnly.TryParse(EditionDateNaissance.Trim(), out var dateNaissance)) { MessageEdition = "Indiquez une date de naissance AAAA-MM-JJ valide."; return; } // Date.
            var numero = LireEntierFiche(EditionNumero, "numéro"); // Numéro.
            var taille = LireEntierFiche(EditionTaille, "taille"); // Taille.
            var poids = LireEntierFiche(EditionPoids, "poids"); // Poids.
            var requete = new RequeteSauvegardeJoueur(EditionPrenom.Trim(), EditionNom.Trim(), dateNaissance, EditionClub.Trim(), numero, PostePrincipalEdition.Code, string.IsNullOrWhiteSpace(PosteSecondaireEdition?.Code) ? null : PosteSecondaireEdition.Code, PiedFortEdition.Code, taille, poids, EditionNationalite.Trim(), EditionVille.Trim(), EditionCategorieAge, NiveauEdition.Code, EditionBiographie.Trim(), false); // Assemble la requête.
            await _effectifs.ModifierJoueurAsync(_joueurId, requete); // Persiste la modification.
            EstEnEdition = false; // Referme le panneau.
            await ChargerAsync(); // Recharge la fiche mise à jour.
        }
        catch (Exception erreur) { MessageEdition = erreur.Message; } // Affiche l'erreur.
    }

    private static int? LireEntierFiche(string texte, string nom) // Convertit un champ vide en null et un nombre en int.
    {
        if (string.IsNullOrWhiteSpace(texte)) return null; // Champ vide = non renseigné.
        if (int.TryParse(texte.Trim(), out var valeur)) return valeur; // Entier valide.
        throw new InvalidOperationException($"Le champ {nom} doit contenir un nombre entier ou rester vide."); // Erreur claire.
    }

    // ---------- Portrait et galerie ----------
    [ObservableProperty] private string _nouveauTitrePhoto = ""; // Titre de la photo de galerie à ajouter.
    [ObservableProperty] private string? _nouveauPortraitEnAttente; // Chemin local de l'image choisie pour la galerie.
    [ObservableProperty] private string? _messagePhoto; // Message de la galerie.

    public async Task DeposerPortraitLocalAsync(string cheminImage) // Appelé par la vue après sélection d'une image de portrait.
    {
        try
        {
            await _effectifs.DeposerPortraitAsync(_joueurId, cheminImage); // Téléverse le portrait.
            _auxPortrait++; // Incrémente l'anti-cache pour forcer le rafraîchissement visuel.
            await ChargerAsync(); // Recharge la fiche avec la nouvelle image.
            MessagePhoto = "Portrait mis à jour."; // Confirme.
        }
        catch (Exception erreur) { MessagePhoto = erreur.Message; } // Affiche l'erreur.
    }

    public void AssignerPortraitEnAttente(string chemin) => NouveauPortraitEnAttente = chemin; // Mémorise l'image choisie pour la galerie.

    [RelayCommand]
    private async Task AjouterPhotoGalerieAsync() // Ajoute la photo sélectionnée à la galerie du joueur.
    {
        try
        {
            if (string.IsNullOrWhiteSpace(NouveauPortraitEnAttente)) { MessagePhoto = "Choisissez d'abord une image."; return; } // Exige un fichier.
            await _effectifs.AjouterPhotoGalerieAsync(_joueurId, NouveauPortraitEnAttente, NouveauTitrePhoto, null); // Ajoute la photo.
            NouveauTitrePhoto = ""; NouveauPortraitEnAttente = null; // Réinitialise le formulaire.
            await ChargerAsync(); // Recharge la galerie.
            MessagePhoto = "Photo ajoutée à la galerie."; // Confirme.
        }
        catch (Exception erreur) { MessagePhoto = erreur.Message; } // Affiche l'erreur.
    }

    // ---------- Nouveau clip vidéo ----------
    [ObservableProperty] private bool _formulaireClipOuvert; // Vrai quand le formulaire de clip est affiché.
    [ObservableProperty] private string _nouveauClipTitre = ""; // Titre du clip.
    [ObservableProperty] private string _nouveauClipDescription = ""; // Description du clip.
    [ObservableProperty] private bool _nouveauClipSynthetique; // Case vidéo synthétique.
    [ObservableProperty] private OptionMatch _nouveauClipMatch = new(Guid.Empty, "Aucun match associé"); // Match associé.
    [ObservableProperty] private string? _nouveauClipChemin; // Chemin MP4 optionnel.
    [ObservableProperty] private string? _messageClipNouveau; // Message de création.

    public IReadOnlyList<OptionMatch> MatchsPourClip => new[] { new OptionMatch(Guid.Empty, "Aucun match associé") }.Concat(Historique.Select(h => new OptionMatch(h.MatchId, $"{h.Adversaire} — {h.DateAffiche}"))).ToList(); // Matchs proposés.

    public void AssignerClipChemin(string chemin) => NouveauClipChemin = chemin; // Mémorise le MP4 choisi pour le nouveau clip.

    [RelayCommand] private void OuvrirFormulaireClip() { FormulaireClipOuvert = true; MessageClipNouveau = null; } // Affiche le formulaire.
    [RelayCommand] private void FermerFormulaireClip() => FormulaireClipOuvert = false; // Referme le formulaire.

    [RelayCommand]
    private async Task CreerClipAsync() // Crée le clip et dépose le MP4 éventuel.
    {
        try
        {
            if (string.IsNullOrWhiteSpace(NouveauClipTitre)) { MessageClipNouveau = "Le titre du clip est obligatoire."; return; } // Titre.
            var matchId = NouveauClipMatch.Id == Guid.Empty ? (Guid?)null : NouveauClipMatch.Id; // Match facultatif.
            var clip = await _effectifs.CreerClipJoueurAsync(_joueurId, new RequeteCreationClip(NouveauClipTitre.Trim(), NouveauClipDescription.Trim(), matchId, NouveauClipSynthetique, "Dépôt local")); // Crée le clip.
            if (!string.IsNullOrWhiteSpace(NouveauClipChemin)) await _effectifs.DeposerFichierClipAsync(clip.Id, NouveauClipChemin); // Dépose le MP4.
            NouveauClipTitre = ""; NouveauClipDescription = ""; NouveauClipChemin = null; // Réinitialise.
            FormulaireClipOuvert = false; // Referme.
            await ChargerAsync(); // Recharge les clips.
        }
        catch (Exception erreur) { MessageClipNouveau = erreur.Message; } // Affiche l'erreur.
    }
}
