using System.Collections.ObjectModel; // Fournit la collection observable de la liste.
using CommunityToolkit.Mvvm.ComponentModel; // Génère les propriétés observables.
using CommunityToolkit.Mvvm.Input; // Génère les commandes de création de joueur.
using UltimateTalent.Desktop.Services; // Fournit la source de données des effectifs.
using UltimateTalent.Shared.Contracts; // Fournit le résumé partagé des équipes.

namespace UltimateTalent.Desktop.ViewModels; // Regroupe les modèles de vue de l'interface.

/// <summary>Écran de liste des joueurs, avec filtres par équipe et par poste en français.</summary>
public partial class JoueursViewModel : ViewModelBase
{
    private static readonly EquipeResume ToutesLesEquipes = new(Guid.Empty, "Toutes les équipes"); // Option neutre du filtre d'équipe.
    private static readonly OptionPoste AucunPoste = new("", "Non précisé"); // Option neutre du poste secondaire.

    private readonly IEffectifsService _effectifs; // Source de données HTTP avec repli local.
    private readonly Action<Guid> _ouvrirFiche; // Délégation qui ouvre la fiche d'un joueur.
    private bool _initialise; // Vrai quand le premier chargement des équipes est terminé.

    public JoueursViewModel(IEffectifsService effectifs, Action<Guid> ouvrirFiche) // Prépare l'écran de liste.
    {
        _effectifs = effectifs; // Conserve la source de données.
        _ouvrirFiche = ouvrirFiche; // Conserve la navigation vers la fiche.
        _posteSelectionne = Postes[0]; // Sélectionne « Tous les postes » par défaut.
        _postePrincipalNouveau = LibellesSportifs.PostesIndividuels[0]; // Gardien par défaut dans le formulaire.
        _posteSecondaireNouveau = AucunPoste; // Aucun poste secondaire par défaut.
        _piedFortNouveau = LibellesSportifs.Pieds[0]; // Pied droit par défaut.
        _niveauNouveau = LibellesSportifs.Niveaux[0]; // Niveau régional par défaut.
        _ = ChargerAsync(); // Démarre le premier chargement sans bloquer le constructeur.
    }

    [ObservableProperty] private IReadOnlyList<EquipeResume> _equipesFiltre = new[] { ToutesLesEquipes }; // Options de la liste déroulante équipe.
    [ObservableProperty] private EquipeResume _equipeSelectionnee = ToutesLesEquipes; // Équipe actuellement choisie.
    public IReadOnlyList<OptionPoste> Postes { get; } = LibellesSportifs.PostesAvecTous; // Options de poste avec libellés français.
    [ObservableProperty] private OptionPoste _posteSelectionne; // Poste actuellement choisi.
    [ObservableProperty] private ObservableCollection<JoueurItemViewModel> _joueurs = new(); // Joueurs affichés dans la liste.
    [ObservableProperty] private JoueurItemViewModel? _joueurSelectionne; // Joueur sélectionné dans la liste.
    [ObservableProperty] private bool _estEnChargement = true; // Indique un chargement en cours.
    [ObservableProperty] private bool _auUneErreur; // Vrai quand une erreur doit être affichée.
    [ObservableProperty] private bool _aucunResultat; // Vrai quand le filtre ne retourne personne.
    [ObservableProperty] private bool _afficherListe; // Vrai quand la liste est prête à être affichée.
    [ObservableProperty] private string? _messageErreur; // Texte d'erreur présenté à l'utilisateur.
    [ObservableProperty] private string _resumeEffectif = ""; // Compteur lisible des profils affichés.

    partial void OnEquipeSelectionneeChanged(EquipeResume value) { if (_initialise) _ = ChargerJoueursAsync(); } // Relance la liste au changement d'équipe.
    partial void OnPosteSelectionneChanged(OptionPoste value) { if (_initialise) _ = ChargerJoueursAsync(); } // Relance la liste au changement de poste.
    partial void OnJoueurSelectionneChanged(JoueurItemViewModel? value) { if (value is not null) _ouvrirFiche(value.Id); } // Ouvre la fiche du joueur cliqué.

    private async Task ChargerAsync() // Charge les équipes puis la première liste.
    {
        try
        {
            var equipes = await _effectifs.LireEquipesAsync(); // Charge les équipes depuis l'API (ou secours local).
            EquipesFiltre = new[] { ToutesLesEquipes }.Concat(equipes).ToList(); // Met à jour la liste déroulante.
            _initialise = true; // Autorise désormais les rechargements par filtre.
            await ChargerJoueursAsync(); // Charge la première liste de joueurs.
        }
        catch (Exception) // Échec imprévu de lecture.
        {
            AuUneErreur = true; // Active l'affichage d'erreur.
            MessageErreur = "Impossible de charger les équipes."; // Explique l'erreur en français.
            EstEnChargement = false; // Termine le chargement.
        }
    }

    private async Task ChargerJoueursAsync() // Charge la liste selon les filtres actuels.
    {
        EstEnChargement = true; AuUneErreur = false; AucunResultat = false; AfficherListe = false; MessageErreur = null; // Réinitialise les états visuels.
        try
        {
            var equipeId = EquipeSelectionnee.Id == Guid.Empty ? (Guid?)null : EquipeSelectionnee.Id; // Ignore l'option neutre d'équipe.
            var poste = string.IsNullOrWhiteSpace(PosteSelectionne?.Code) ? null : PosteSelectionne.Code; // Transmet le code d'énumération à l'API.
            var resultat = await _effectifs.LireJoueursAsync(equipeId, poste); // Interroge l'API (ou le repli local).
            Joueurs = new ObservableCollection<JoueurItemViewModel>(resultat.Select(joueur => new JoueurItemViewModel(joueur))); // Remplace la collection affichée.
            await Task.WhenAll(Joueurs.Select(joueur => joueur.ChargerPortraitAsync(_effectifs))); // Charge les miniatures de portrait disponibles.
            var source = _effectifs.EstHorsLigne ? "repli hors ligne" : "API PostgreSQL"; // Précise la provenance réelle des données.
            ResumeEffectif = $"{Joueurs.Count} joueur(s) affiché(s) · Source : {source}"; // Résume la couverture actuelle.
            AucunResultat = Joueurs.Count == 0; // Active l'état vide si aucun profil ne correspond.
            AfficherListe = Joueurs.Count > 0; // Affiche la liste dès qu'au moins un joueur correspond.
        }
        catch (Exception) // Échec de lecture.
        {
            AuUneErreur = true; // Affiche l'erreur.
            MessageErreur = "Impossible de charger les joueurs."; // Explique l'échec.
        }
        finally
        {
            EstEnChargement = false; // Termine l'état de chargement.
        }
    }

    // ---------- Formulaire de création d'un joueur ----------
    [ObservableProperty] private bool _formulaireCreationOuvert; // Vrai quand le panneau de création est affiché.
    [ObservableProperty] private string _nouveauPrenom = ""; // Prénom saisi.
    [ObservableProperty] private string _nouveauNom = ""; // Nom saisi.
    [ObservableProperty] private string _nouvelleDateNaissance = "2005-01-01"; // Date de naissance AAAA-MM-JJ.
    [ObservableProperty] private string _nouveauClub = ""; // Club libre ou choisi dans la liste.
    [ObservableProperty] private string _nouveauNumero = ""; // Numéro (vide = non renseigné).
    [ObservableProperty] private OptionPoste _postePrincipalNouveau; // Poste principal choisi.
    [ObservableProperty] private OptionPoste _posteSecondaireNouveau; // Poste secondaire choisi.
    [ObservableProperty] private OptionPoste _piedFortNouveau; // Pied fort choisi.
    [ObservableProperty] private OptionPoste _niveauNouveau; // Niveau de compétition choisi.
    [ObservableProperty] private string _nouvelleTaille = ""; // Taille en cm (vide = non renseignée).
    [ObservableProperty] private string _nouveauPoids = ""; // Poids en kg (vide = non renseigné).
    [ObservableProperty] private string _nouvelleNationalite = ""; // Nationalité.
    [ObservableProperty] private string _nouvelleVille = ""; // Ville.
    [ObservableProperty] private string _nouvelleBiographie = ""; // Biographie.
    [ObservableProperty] private string? _nouveauPortraitChemin; // Chemin local du portrait optionnel.
    [ObservableProperty] private string? _messageFormulaire; // Message d'erreur ou de confirmation.

    public IReadOnlyList<string> NomsClubs => EquipesFiltre.Where(e => e.Id != Guid.Empty).Select(e => e.Nom).ToList(); // Clubs proposés dans le sélecteur.
    public IReadOnlyList<OptionPoste> PostesSecondaires => new[] { AucunPoste }.Concat(LibellesSportifs.PostesIndividuels).ToList(); // Options du poste secondaire avec « Non précisé ».
    public IReadOnlyList<OptionPoste> PiedOptions => LibellesSportifs.Pieds; // Options du pied fort.
    public IReadOnlyList<OptionPoste> NiveauxOptions => LibellesSportifs.Niveaux; // Options du niveau de compétition.

    [RelayCommand] private void OuvrirFormulaireCreation() { FormulaireCreationOuvert = true; MessageFormulaire = null; } // Ouvre le panneau de création.
    [RelayCommand] private void FermerFormulaireCreation() => FormulaireCreationOuvert = false; // Referme le panneau.

    [RelayCommand]
    private async Task CreerNouveauJoueurAsync() // Valide puis crée le joueur saisi.
    {
        try
        {
            if (string.IsNullOrWhiteSpace(NouveauPrenom) || string.IsNullOrWhiteSpace(NouveauNom)) { MessageFormulaire = "Le prénom et le nom sont obligatoires."; return; } // Vérifie l'identité.
            if (!DateOnly.TryParse(NouvelleDateNaissance.Trim(), out var dateNaissance)) { MessageFormulaire = "Indiquez une date de naissance AAAA-MM-JJ valide."; return; } // Valide la date.
            var numero = LireEntierOptionnel(NouveauNumero, "numéro"); // Numéro facultatif.
            var taille = LireEntierOptionnel(NouvelleTaille, "taille"); // Taille facultative.
            var poids = LireEntierOptionnel(NouveauPoids, "poids"); // Poids facultatif.
            var requete = new RequeteSauvegardeJoueur(NouveauPrenom.Trim(), NouveauNom.Trim(), dateNaissance, NouveauClub.Trim(), numero, PostePrincipalNouveau.Code, string.IsNullOrWhiteSpace(PosteSecondaireNouveau?.Code) ? null : PosteSecondaireNouveau.Code, PiedFortNouveau.Code, taille, poids, NouvelleNationalite.Trim(), NouvelleVille.Trim(), "Seniors", NiveauNouveau.Code, NouvelleBiographie.Trim(), false); // Assemble la requête.
            var fiche = await _effectifs.CreerJoueurAsync(requete); // Crée côté serveur (ou hors ligne).
            if (!string.IsNullOrWhiteSpace(NouveauPortraitChemin)) await _effectifs.DeposerPortraitAsync(fiche.Identite.Id, NouveauPortraitChemin); // Dépose le portrait choisi.
            FormulaireCreationOuvert = false; // Referme le panneau.
            _ouvrirFiche(fiche.Identite.Id); // Ouvre directement la fiche créée.
        }
        catch (Exception erreur) { MessageFormulaire = erreur.Message; } // Affiche l'erreur française.
    }

    private static int? LireEntierOptionnel(string texte, string nom) // Convertit un champ vide en null et un nombre en int.
    {
        if (string.IsNullOrWhiteSpace(texte)) return null; // Champ vide = valeur non renseignée.
        if (int.TryParse(texte.Trim(), out var valeur)) return valeur; // Entier valide.
        throw new InvalidOperationException($"Le champ {nom} doit contenir un nombre entier ou rester vide."); // Erreur claire.
    }

    public void AssignerPortraitNouveau(string chemin) => NouveauPortraitChemin = chemin; // Mémorise la photo de portrait choisie dans le formulaire.
}
