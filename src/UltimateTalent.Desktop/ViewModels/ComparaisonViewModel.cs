using System.Collections.ObjectModel; // Fournit la collection observable des critères comparés.
using System.Globalization; // Formate les valeurs numériques en français.
using Avalonia.Media; // Fournit IBrush pour colorer l'avantage statistique en liaison compilée.
using CommunityToolkit.Mvvm.ComponentModel; // Génère les propriétés observables MVVM.
using CommunityToolkit.Mvvm.Input; // Génère les commandes d'ouverture des deux fiches.
using UltimateTalent.Desktop.Services; // Fournit l'accès à l'API ou au repli hors ligne.

namespace UltimateTalent.Desktop.ViewModels; // Regroupe les modèles de vue Avalonia.

/// <summary>Ligne d'un duel statistique face à face entre Joueur A (gauche) et Joueur B (droite).</summary>
public sealed record DuelCritereItem(
    string Libelle, string Ponderation, // Nom du critère et poids dans la grille du rôle.
    string ValeurA, string ValeurB, // Valeurs brutes formatées (« — » si absente, « 0 » si mesurée à zéro).
    double LargeurBarreA, double LargeurBarreB, // Barres visuelles normalisées sur 140 pixels à partir des sous-scores.
    IBrush CouleurValeurA, IBrush CouleurValeurB); // Met en couleur le joueur qui domine le critère.

/// <summary>Écran de comparaison côte à côte de deux joueurs occupant le même rôle.</summary>
public partial class ComparaisonViewModel : ViewModelBase
{
    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR"); // Format numérique français.
    private readonly IEffectifsService _effectifs; // Source HTTP avec secours local.
    private readonly Action<Guid> _ouvrirFiche; // Permet d'ouvrir la fiche de A ou de B depuis le face-à-face.
    private Guid? _joueurInitialPreselectionne; // Retient éventuellement un joueur choisi depuis le classement.
    private bool _enMiseAJourCandidats; // Évite les recalculs intermédiaires pendant le changement de poste.

    public ComparaisonViewModel(IEffectifsService effectifs, Action<Guid> ouvrirFiche, string codePosteInitial = "RightWinger", Guid? joueurPreselectionne = null) // Prépare le duel côte à côte.
    {
        _effectifs = effectifs; // Conserve le service de données.
        _ouvrirFiche = ouvrirFiche; // Conserve la navigation vers la fiche.
        _joueurInitialPreselectionne = joueurPreselectionne; // Mémorise le joueur éventuel à placer à gauche.
        _posteSelectionne = Postes.FirstOrDefault(p => p.Code == codePosteInitial) ?? Postes[7]; // Positionne le rôle initial.
        _ = ChargerCandidatsAsync(); // Charge et pré-sélectionne immédiatement deux joueurs du rôle.
    }

    public IReadOnlyList<OptionPoste> Postes { get; } = LibellesSportifs.PostesIndividuels; // Oblige à comparer deux joueurs d'un même rôle.
    [ObservableProperty] private OptionPoste _posteSelectionne; // Rôle comparé.
    [ObservableProperty] private IReadOnlyList<LigneClassementItemViewModel> _candidats = Array.Empty<LigneClassementItemViewModel>(); // Joueurs disponibles à ce poste.
    [ObservableProperty] private LigneClassementItemViewModel? _joueurA; // Joueur affiché dans la carte de gauche.
    [ObservableProperty] private LigneClassementItemViewModel? _joueurB; // Joueur affiché dans la carte de droite.
    [ObservableProperty] private ObservableCollection<DuelCritereItem> _criteresDuel = new(); // Critères comparés ligne par ligne.
    [ObservableProperty] private string _bandeauContexte = ""; // Période, saison et résumé de l'écart entre A et B.
    [ObservableProperty] private bool _duelPret; // Vrai lorsque deux joueurs distincts sont sélectionnés.
    [ObservableProperty] private bool _estEnChargement = true; // Indique le chargement des candidats.

    partial void OnPosteSelectionneChanged(OptionPoste value) => _ = ChargerCandidatsAsync(); // Recharge les candidats au changement de poste.
    partial void OnJoueurAChanged(LigneClassementItemViewModel? value) { if (!_enMiseAJourCandidats) ConstruireDuel(); } // Met à jour le face-à-face.
    partial void OnJoueurBChanged(LigneClassementItemViewModel? value) { if (!_enMiseAJourCandidats) ConstruireDuel(); } // Met à jour le face-à-face.

    [RelayCommand] private void OuvrirFicheA() { if (JoueurA is not null) _ouvrirFiche(JoueurA.Id); } // Ouvre la fiche du joueur de gauche.
    [RelayCommand] private void OuvrirFicheB() { if (JoueurB is not null) _ouvrirFiche(JoueurB.Id); } // Ouvre la fiche du joueur de droite.

    private async Task ChargerCandidatsAsync() // Récupère tous les joueurs du poste et pré-sélectionne les deux premiers.
    {
        EstEnChargement = true; _enMiseAJourCandidats = true; DuelPret = false; CriteresDuel.Clear(); // Prépare le rechargement.
        try
        {
            var reponse = await _effectifs.LireClassementAsync(null, PosteSelectionne.Code, "2026/2027", "Championnat de démonstration"); // Lit les joueurs du rôle sur la saison de référence.
            var liste = reponse.Lignes.Select(l => new LigneClassementItemViewModel(l, _ouvrirFiche, (_, _) => { })).ToList(); // Convertit les candidats.
            Candidats = liste; // Met à jour les deux listes déroulantes.

            if (liste.Count >= 2) // Pré-sélectionne automatiquement deux joueurs différents pour afficher le duel dès l'ouverture.
            {
                var premier = _joueurInitialPreselectionne.HasValue ? liste.FirstOrDefault(x => x.Id == _joueurInitialPreselectionne.Value) ?? liste[0] : liste[0]; // Prend le joueur demandé ou le n° 1 du poste.
                var second = liste.FirstOrDefault(x => x.Id != premier.Id) ?? liste[1]; // Prend un adversaire différent du même poste.
                _joueurInitialPreselectionne = null; // Ne force la présélection qu'au premier chargement.
                JoueurA = premier; // Assigne la colonne gauche.
                JoueurB = second; // Assigne la colonne droite.
            }
            else // Moins de deux joueurs à ce poste.
            {
                JoueurA = liste.FirstOrDefault(); JoueurB = null; // Vide la colonne droite.
                BandeauContexte = "Au moins deux joueurs du même poste sont nécessaires pour établir une comparaison."; // Explique l'état.
            }
        }
        catch (Exception erreur) // Échec imprévu.
        {
            Candidats = Array.Empty<LigneClassementItemViewModel>(); // Vide les listes.
            BandeauContexte = $"Comparaison indisponible : {erreur.Message}"; // Affiche l'erreur.
        }
        finally
        {
            _enMiseAJourCandidats = false; // Réactive les réactions de sélection.
            EstEnChargement = false; // Termine le chargement.
            ConstruireDuel(); // Construit immédiatement le face-à-face.
        }
    }

    private static string FormaterMesure(double? valeur) => valeur is { } nombre ? nombre.ToString("0.##", Francais) : "—"; // Tiret pour non relevé, 0 bien visible.

    private void ConstruireDuel() // Génère les barres opposées et les mises en valeur entre Joueur A et Joueur B.
    {
        CriteresDuel.Clear(); // Réinitialise les lignes comparatives.
        if (JoueurA is null || JoueurB is null) { DuelPret = false; return; } // Attend deux sélections.
        if (JoueurA.Id == JoueurB.Id) // Empêche de comparer un joueur à lui-même.
        {
            DuelPret = false; // Masque la grille de duel.
            BandeauContexte = "Sélectionnez deux joueurs différents pour afficher le duel côte à côte."; // Guide l'utilisateur.
            return; // Arrête le calcul.
        }

        var source = _effectifs.EstHorsLigne ? "repli hors ligne" : "API PostgreSQL"; // Indique la provenance des chiffres.
        var ecart = (JoueurA.Source.Score.HasValue && JoueurB.Source.Score.HasValue) // Calcule l'écart de score global si disponible.
            ? $"Écart : {Math.Abs(JoueurA.Source.Score.Value - JoueurB.Source.Score.Value):0.0} pt(s)" // Indique l'écart absolu.
            : "Score partiellement indisponible"; // Signale un score absent.
        BandeauContexte = $"Saison 2026/2027 · Championnat de démonstration · Rôle : {PosteSelectionne.Libelle} · {ecart} · Source : {source}"; // Contexte complet exigé par le plan.

        foreach (var critereA in JoueurA.Source.Details) // Parcourt la grille commune au rôle.
        {
            var critereB = JoueurB.Source.Details.FirstOrDefault(d => d.Code == critereA.Code); // Retrouve le même critère chez B.
            var noteA = critereA.SousScore ?? 0.0; // Sous-score sur 100 de A pour la jauge visuelle.
            var noteB = critereB?.SousScore ?? 0.0; // Sous-score sur 100 de B pour la jauge visuelle.
            var aDevant = critereA.Valeur.HasValue && critereB?.Valeur is { } vb && critereA.Valeur.Value > vb; // Vrai si A domine strictement B.
            var bDevant = critereA.Valeur.HasValue && critereB?.Valeur is { } vb2 && vb2 > critereA.Valeur.Value; // Vrai si B domine strictement A.
            CriteresDuel.Add(new DuelCritereItem( // Ajoute la ligne du duel.
                critereA.Libelle, $"Poids ×{critereA.Poids:0.#}", // Intitulé et coefficient du critère.
                FormaterMesure(critereA.Valeur), FormaterMesure(critereB?.Valeur), // Valeurs mesurées (tiret si null, 0 si zéro).
                Math.Clamp(noteA * 1.4, 3.0, 140.0), Math.Clamp(noteB * 1.4, 3.0, 140.0), // Largeur des barres face à face.
                Brush.Parse(aDevant ? "#38BDF8" : "#E6EDF3"), Brush.Parse(bDevant ? "#22C55E" : "#E6EDF3"))); // Met en couleur le meilleur des deux.
        }

        DuelPret = true; // Active le rendu côte à côte.
    }
}
