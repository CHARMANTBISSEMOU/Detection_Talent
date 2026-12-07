using System.Collections.ObjectModel; // Fournit la collection observable des lignes de classement.
using System.Globalization; // Formate les décimales selon la convention française.
using Avalonia.Media; // Fournit IBrush pour les badges de statut compilés.
using CommunityToolkit.Mvvm.ComponentModel; // Génère les propriétés observables MVVM.
using CommunityToolkit.Mvvm.Input; // Génère les commandes d'ouverture de fiche et de comparaison.
using UltimateTalent.Desktop.Services; // Accède à la source HTTP ou locale.
using UltimateTalent.Shared.Contracts; // Utilise les contrats du classement.

namespace UltimateTalent.Desktop.ViewModels; // Regroupe les modèles de vue Avalonia.

/// <summary>Ligne enrichie du tableau de classement, avec commandes vers la fiche et la comparaison.</summary>
public sealed partial class LigneClassementItemViewModel : ViewModelBase
{
    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR"); // Virgule décimale française.
    private readonly Action<Guid> _ouvrirFiche; // Navigation vers la fiche du joueur.
    private readonly Action<string, Guid> _comparer; // Navigation vers la comparaison sur le même poste.

    public LigneClassementItemViewModel(LigneClassementResume ligne, Action<Guid> ouvrirFiche, Action<string, Guid> comparer) // Prépare la ligne affichée.
    {
        Source = ligne; // Conserve les données brutes du serveur.
        _ouvrirFiche = ouvrirFiche; // Mémorise l'ouverture de fiche.
        _comparer = comparer; // Mémorise l'ouverture de comparaison.
    }

    public LigneClassementResume Source { get; } // Résumé complet issu du calcul.
    public Guid Id => Source.JoueurId; // Identifiant stable du joueur.
    public string RangAffiche => Source.Rang is { } rang ? $"#{rang}" : "—"; // Rang précédé de # ou tiret si non classé.
    public string NomComplet => $"{Source.Prenom} {Source.Nom}"; // Nom complet du joueur.
    public string Initiale => string.IsNullOrEmpty(Source.Prenom) ? "?" : Source.Prenom[..1]; // Initiale pour l'avatar.
    public string NumeroEtClub => Source.Numero is { } num ? $"N° {num} · {Source.Equipe}" : Source.Equipe; // Numéro de maillot et club.
    public string Equipe => Source.Equipe; // Club représenté.
    public string PosteLibelle => LibellesSportifs.TraduirePoste(Source.Poste); // Poste traduit en français.
    public string CodePoste => Source.Poste; // Code d'énumération du poste.
    public string ScoreAffiche => Source.Score is { } score ? score.ToString("0.0", Francais) : "—"; // Score sur 100 ou tiret si indisponible.
    public string MinutesEtMatchs => $"{Source.Matchs} match(s) · {Source.Minutes} min"; // Volume d'observation.
    public string CouvertureTexte => $"Couverture : {Source.Couverture:P0}"; // Pourcentage des critères mesurés.
    public double LargeurCouverture => Math.Clamp(Source.Couverture * 110.0, 4.0, 110.0); // Barre visuelle de couverture.
    public string StatutLibelle => Source.Statut == "Definitif" ? "Définitif" : Source.Statut == "Provisoire" ? "Provisoire" : "Indisponible"; // Libellé français du statut.
    public IBrush CouleurStatut => Brush.Parse(Source.Statut == "Definitif" ? "#14532D" : Source.Statut == "Provisoire" ? "#451A03" : "#1F2937"); // Fond du badge selon la fiabilité.
    public IBrush TexteCouleurStatut => Brush.Parse(Source.Statut == "Definitif" ? "#22C55E" : Source.Statut == "Provisoire" ? "#FBBF24" : "#9CA3AF"); // Texte du badge selon la fiabilité.
    public string ExplicationCriteres => string.Join(" · ", Source.Details.Select(d => $"{d.Libelle} : {(d.Valeur is { } v ? v.ToString("0.##", Francais) : "—")} (×{d.Poids:0.#})")); // Détail transparent des critères pondérés.

    [RelayCommand] private void VoirFiche() => _ouvrirFiche(Id); // Ouvre la fiche individuelle du joueur.
    [RelayCommand] private void ComparerPoste() => _comparer(CodePoste, Id); // Ouvre la comparaison sur le poste de ce joueur.
    public override string ToString() => $"{NomComplet} ({Equipe})"; // Représentation dans les listes déroulantes de comparaison.
}

/// <summary>Écran du classement statistique par rôle (interne à un club ou interclubs).</summary>
public partial class ClassementViewModel : ViewModelBase
{
    private static readonly EquipeResume OptionInterclubs = new(Guid.Empty, "Toutes les équipes (Interclubs)"); // Portée interclubs par défaut.
    private readonly IEffectifsService _effectifs; // Source HTTP avec repli local.
    private readonly Action<Guid> _ouvrirFiche; // Navigation vers une fiche joueur.
    private readonly Action<string, Guid> _ouvrirComparaison; // Navigation directe vers la comparaison.
    private bool _initialise; // Bloque les rechargements tant que les filtres initiaux se mettent en place.

    public ClassementViewModel(IEffectifsService effectifs, Action<Guid> ouvrirFiche, Action<string, Guid> ouvrirComparaison, string codePosteInitial = "RightWinger") // Prépare le tableau de classement.
    {
        _effectifs = effectifs; // Conserve la source.
        _ouvrirFiche = ouvrirFiche; // Conserve l'action d'ouverture de fiche.
        _ouvrirComparaison = ouvrirComparaison; // Conserve l'action de comparaison.
        _posteSelectionne = Postes.FirstOrDefault(p => p.Code == codePosteInitial) ?? Postes[8]; // Cible le poste demandé (ailier droit par défaut).
        _ = ChargerAsync(); // Lance le chargement asynchrone.
    }

    [ObservableProperty] private IReadOnlyList<EquipeResume> _equipesFiltre = new[] { OptionInterclubs }; // Choix entre interclubs et une équipe.
    [ObservableProperty] private EquipeResume _equipeSelectionnee = OptionInterclubs; // Portée sélectionnée.
    public IReadOnlyList<OptionPoste> Postes { get; } = LibellesSportifs.PostesIndividuels; // Un rôle à la fois pour appliquer la même grille à tous.
    [ObservableProperty] private OptionPoste _posteSelectionne; // Rôle actuellement évalué.
    public IReadOnlyList<string> Saisons { get; } = new[] { "Toutes les saisons", "2026/2027" }; // Filtre de saison du plan.
    [ObservableProperty] private string _saisonSelectionnee = "2026/2027"; // Saison de démonstration active.
    public IReadOnlyList<string> Competitions { get; } = new[] { "Toutes les compétitions", "Championnat de démonstration" }; // Filtre de compétition du plan.
    [ObservableProperty] private string _competitionSelectionnee = "Championnat de démonstration"; // Compétition active.

    [ObservableProperty] private ObservableCollection<LigneClassementItemViewModel> _lignes = new(); // Joueurs classés.
    [ObservableProperty] private bool _estEnChargement = true; // Indicateur de chargement.
    [ObservableProperty] private bool _auUneErreur; // Indicateur d'erreur.
    [ObservableProperty] private bool _aucunResultat; // Indicateur de liste vide.
    [ObservableProperty] private bool _afficherListe; // Indicateur d'affichage du tableau.
    [ObservableProperty] private string? _messageErreur; // Détail d'une erreur éventuelle.
    [ObservableProperty] private string _porteeAffichee = ""; // Synthèse de la portée et du nombre de joueurs.
    [ObservableProperty] private string _regleAffichee = ""; // Rappel des seuils et de la source utilisée.

    partial void OnEquipeSelectionneeChanged(EquipeResume value) { if (_initialise) _ = ChargerClassementAsync(); } // Recharge quand l'équipe change.
    partial void OnPosteSelectionneChanged(OptionPoste value) { if (_initialise) _ = ChargerClassementAsync(); } // Recharge quand le poste change.
    partial void OnSaisonSelectionneeChanged(string value) { if (_initialise) _ = ChargerClassementAsync(); } // Recharge quand la saison change.
    partial void OnCompetitionSelectionneeChanged(string value) { if (_initialise) _ = ChargerClassementAsync(); } // Recharge quand la compétition change.

    [RelayCommand]
    private Task ActualiserAsync() => ChargerClassementAsync(); // Permet de forcer une relecture après une saisie de match.

    private async Task ChargerAsync() // Charge les équipes puis le premier classement.
    {
        try
        {
            var equipes = await _effectifs.LireEquipesAsync(); // Récupère les trois clubs.
            EquipesFiltre = new[] { OptionInterclubs }.Concat(equipes).ToList(); // Construit le filtre de portée.
            _initialise = true; // Active les réactions aux filtres.
            await ChargerClassementAsync(); // Calcule et affiche le classement initial.
        }
        catch (Exception erreur) // Intercepte un échec inattendu.
        {
            AuUneErreur = true; // Signale l'erreur.
            MessageErreur = $"Lecture impossible : {erreur.Message}"; // Précise la cause.
            EstEnChargement = false; // Arrête la barre de progression.
        }
    }

    private async Task ChargerClassementAsync() // Interroge le classement selon les quatre filtres actifs.
    {
        EstEnChargement = true; AuUneErreur = false; AucunResultat = false; AfficherListe = false; MessageErreur = null; // Réinitialise l'affichage.
        try
        {
            var equipeId = EquipeSelectionnee.Id == Guid.Empty ? (Guid?)null : EquipeSelectionnee.Id; // Null signifie classement interclubs.
            var poste = PosteSelectionne?.Code; // Code d'énumération du poste choisi.
            var saison = SaisonSelectionnee.StartsWith("Toutes", StringComparison.Ordinal) ? null : SaisonSelectionnee; // Filtre de saison facultatif.
            var competition = CompetitionSelectionnee.StartsWith("Toutes", StringComparison.Ordinal) ? null : CompetitionSelectionnee; // Filtre de compétition facultatif.
            var reponse = await _effectifs.LireClassementAsync(equipeId, poste, saison, competition); // Lit les scores calculés.

            Lignes = new ObservableCollection<LigneClassementItemViewModel>(reponse.Lignes.Select(l => new LigneClassementItemViewModel(l, _ouvrirFiche, _ouvrirComparaison))); // Alimente le tableau.
            var libellePortee = reponse.Portee == "Interne" ? $"Classement interne — {EquipeSelectionnee.Nom}" : "Classement interclubs (3 équipes)"; // Distingue interne et interclubs.
            var source = _effectifs.EstHorsLigne ? "Repli hors ligne (CalculateurClassement local)" : "API ASP.NET Core + PostgreSQL"; // Affiche la vraie source.
            PorteeAffichee = $"{libellePortee} · Rôle : {LibellesSportifs.TraduirePoste(poste)} · {Lignes.Count} joueur(s)"; // Résume la vue courante.
            RegleAffichee = $"Seuil définitif : {reponse.MinutesMinimumDefinitif} min · Source : {source}"; // Précise le seuil et le canal.
            AucunResultat = Lignes.Count == 0; // Signale un filtre sans correspondance.
            AfficherListe = Lignes.Count > 0; // Affiche les cartes classées.
        }
        catch (Exception erreur) // Capture toute erreur de lecture.
        {
            AuUneErreur = true; // Active le bloc d'erreur.
            MessageErreur = $"Classement indisponible : {erreur.Message}"; // Détaille l'erreur.
        }
        finally
        {
            EstEnChargement = false; // Termine le chargement.
        }
    }
}
