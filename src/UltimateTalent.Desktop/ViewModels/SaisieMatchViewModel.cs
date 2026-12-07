using System.Collections.ObjectModel; // Fournit les collections observables des matchs et joueurs.
using Avalonia.Media; // Fournit IBrush pour la couleur d'état du formulaire.
using CommunityToolkit.Mvvm.ComponentModel; // Génère les propriétés observables MVVM.
using CommunityToolkit.Mvvm.Input; // Génère les commandes d'enregistrement et de création.
using UltimateTalent.Desktop.Services; // Utilise le service connecté à l'API.
using UltimateTalent.Shared.Contracts; // Manipule les contrats de saisie de match.

namespace UltimateTalent.Desktop.ViewModels; // Regroupe les modèles de vue Avalonia.

/// <summary>Élément de liste déroulante pour choisir une rencontre existante.</summary>
public sealed record MatchChoixItem(MatchResume Source)
{
    public override string ToString() => $"{Source.DateUtc:dd/MM/yyyy} · {Source.EquipeDomicile} ({Source.ButsDomicile?.ToString() ?? "—"} - {Source.ButsExterieur?.ToString() ?? "—"}) {Source.EquipeExterieure}"; // Libellé complet du match.
}

/// <summary>Élément de sélection d'une participation joueur dans le formulaire de saisie.</summary>
public sealed record ParticipationChoixItem(ParticipationMatchEditable Source)
{
    public override string ToString() => $"{Source.Equipe} · N° {Source.Numero?.ToString() ?? "—"} {Source.Prenom} {Source.Nom} ({Source.MinutesJouees} min)"; // Résumé clair du joueur.
}

/// <summary>Formulaire entraîneur : saisie et correction des faits d'un match avec recalcul du classement.</summary>
public partial class SaisieMatchViewModel : ViewModelBase
{
    private readonly IEffectifsService _effectifs; // Service d'écriture vers l'API (ou mémoire hors ligne).
    private readonly Action<string> _ouvrirClassementDuPoste; // Ouvre directement le classement du poste modifié.

    public SaisieMatchViewModel(IEffectifsService effectifs, Action<string> ouvrirClassementDuPoste) // Prépare l'écran entraîneur.
    {
        _effectifs = effectifs; // Conserve le service.
        _ouvrirClassementDuPoste = ouvrirClassementDuPoste; // Conserve le raccourci vers le classement recalculé.
        _posteJoueSelectionne = Postes[7]; // Ailier droit par défaut.
        _ = ChargerInitialAsync(); // Charge les équipes et les rencontres existantes.
    }

    public IReadOnlyList<OptionPoste> Postes { get; } = LibellesSportifs.PostesIndividuels; // Postes jouables pendant un match.
    [ObservableProperty] private ObservableCollection<MatchChoixItem> _matchs = new(); // Rencontres existantes.
    [ObservableProperty] private MatchChoixItem? _matchSelectionne; // Rencontre actuellement ouverte en édition.
    [ObservableProperty] private ObservableCollection<ParticipationChoixItem> _participations = new(); // Joueurs des deux équipes du match.
    [ObservableProperty] private ParticipationChoixItem? _participationSelectionnee; // Joueur en cours de saisie ou correction.

    [ObservableProperty] private string _butsDomicileTexte = "0"; // Score domicile éditable (vide = non renseigné).
    [ObservableProperty] private string _butsExterieurTexte = "0"; // Score extérieur éditable (vide = non renseigné).

    [ObservableProperty] private OptionPoste _posteJoueSelectionne; // Poste réellement occupé pendant ce match.
    [ObservableProperty] private string _minutesTexte = "90"; // Temps de jeu en minutes (0 autorisé si resté sur le banc).
    [ObservableProperty] private string _butsTexte = "0"; // Buts du joueur (vide = non relevé, 0 = zéro mesuré).
    [ObservableProperty] private string _passesDecisivesTexte = "0"; // Passes décisives (vide = non relevé).
    [ObservableProperty] private string _tirsTexte = ""; // Tirs tentés (vide = non relevé).
    [ObservableProperty] private string _tirsCadresTexte = ""; // Tirs cadrés (ne doit pas dépasser les tirs).
    [ObservableProperty] private string _duelsTentesTexte = ""; // Duels disputés.
    [ObservableProperty] private string _duelsGagnesTexte = ""; // Duels remportés.
    [ObservableProperty] private string _passesTenteesTexte = ""; // Passes tentées.
    [ObservableProperty] private string _passesReussiesTexte = ""; // Passes réussies.
    [ObservableProperty] private string _arretsTexte = ""; // Arrêts effectués (gardien).
    [ObservableProperty] private string _tirsSubisTexte = ""; // Tirs cadrés subis (gardien).

    [ObservableProperty] private IReadOnlyList<EquipeResume> _equipes = Array.Empty<EquipeResume>(); // Équipes disponibles pour créer un match.
    [ObservableProperty] private EquipeResume? _nouvelleDomicile; // Équipe domicile d'un nouveau match.
    [ObservableProperty] private EquipeResume? _nouvelleExterieure; // Équipe extérieure d'un nouveau match.
    [ObservableProperty] private string _nouvelleDateTexte = "2026-11-14"; // Date AAAA-MM-JJ d'un nouveau match.
    [ObservableProperty] private string _nouveauScoreDomicile = "1"; // Score domicile initial d'un nouveau match.
    [ObservableProperty] private string _nouveauScoreExterieur = "0"; // Score extérieur initial d'un nouveau match.

    [ObservableProperty] private string _messageStatut = "Sélectionnez une rencontre puis un joueur pour saisir ou corriger sa prestation."; // Retour d'action en français.
    [ObservableProperty] private IBrush _couleurStatut = Brush.Parse("#7DD3FC"); // Couleur informative, verte au succès ou rouge sur erreur métier.
    [ObservableProperty] private bool _estOccupe; // Désactive les boutons pendant un enregistrement.

    partial void OnMatchSelectionneChanged(MatchChoixItem? value) { if (value is not null) _ = ChargerDetailMatchAsync(value.Source.Id); } // Charge les joueurs du match choisi.
    partial void OnParticipationSelectionneeChanged(ParticipationChoixItem? value) { if (value is not null) RemplirChampsDepuisParticipation(value.Source); } // Préremplit les champs avec les valeurs actuelles.

    private async Task ChargerInitialAsync() // Charge les équipes et la liste des matchs au démarrage de l'écran.
    {
        EstOccupe = true; // Indique le chargement.
        try
        {
            Equipes = await _effectifs.LireEquipesAsync(); // Récupère les trois clubs.
            if (Equipes.Count >= 2) { NouvelleDomicile = Equipes[0]; NouvelleExterieure = Equipes[1]; } // Pré-remplit deux équipes distinctes.
            var listeMatchs = await _effectifs.LireMatchsAsync(); // Lit les rencontres enregistrées.
            Matchs = new ObservableCollection<MatchChoixItem>(listeMatchs.Select(m => new MatchChoixItem(m))); // Alimente la liste déroulante.
            MatchSelectionne = Matchs.FirstOrDefault(); // Ouvre automatiquement la rencontre la plus récente.
        }
        catch (Exception erreur) // Signale une erreur éventuelle.
        {
            CouleurStatut = Brush.Parse("#F87171"); // Couleur d'alerte.
            MessageStatut = $"Impossible de charger les rencontres : {erreur.Message}"; // Explique le problème.
        }
        finally
        {
            EstOccupe = false; // Réactive l'interface.
        }
    }

    private async Task ChargerDetailMatchAsync(Guid matchId, Guid? joueurAConserver = null) // Charge les fiches individuelles d'un match.
    {
        var detail = await _effectifs.LireDetailMatchAsync(matchId); // Interroge l'API (ou le secours hors ligne).
        if (detail is null) return; // Ignore un match disparu.
        ButsDomicileTexte = detail.Match.ButsDomicile?.ToString() ?? ""; // Affiche le score domicile.
        ButsExterieurTexte = detail.Match.ButsExterieur?.ToString() ?? ""; // Affiche le score extérieur.
        Participations = new ObservableCollection<ParticipationChoixItem>(detail.Participations.Select(p => new ParticipationChoixItem(p))); // Remplit les fiches joueurs.
        ParticipationSelectionnee = joueurAConserver.HasValue // Conserve le joueur qui vient d'être enregistré s'il est précisé.
            ? Participations.FirstOrDefault(p => p.Source.JoueurId == joueurAConserver.Value) ?? Participations.FirstOrDefault() // Retrouve sa ligne mise à jour.
            : Participations.FirstOrDefault(p => p.Source.Nom == "Avelis") ?? Participations.FirstOrDefault(); // Privilégie Nolan Avelis s'il joue ce match.
    }

    private void RemplirChampsDepuisParticipation(ParticipationMatchEditable p) // Copie les valeurs d'une fiche dans les champs de saisie.
    {
        PosteJoueSelectionne = Postes.FirstOrDefault(opt => opt.Code == p.PosteJoue) ?? Postes[0]; // Sélectionne le poste occupé.
        MinutesTexte = p.MinutesJouees.ToString(); // Affiche les minutes jouées.
        ButsTexte = p.Buts?.ToString() ?? ""; // Vide représente une statistique non relevée (null).
        PassesDecisivesTexte = p.PassesDecisives?.ToString() ?? ""; // Passes décisives ou vide.
        TirsTexte = p.Tirs?.ToString() ?? ""; // Tirs ou vide.
        TirsCadresTexte = p.TirsCadres?.ToString() ?? ""; // Tirs cadrés ou vide.
        DuelsTentesTexte = p.DuelsTentes?.ToString() ?? ""; // Duels tentés ou vide.
        DuelsGagnesTexte = p.DuelsGagnes?.ToString() ?? ""; // Duels gagnés ou vide.
        PassesTenteesTexte = p.PassesTentees?.ToString() ?? ""; // Passes tentées ou vide.
        PassesReussiesTexte = p.PassesReussies?.ToString() ?? ""; // Passes réussies ou vide.
        ArretsTexte = p.ArretsEffectues?.ToString() ?? ""; // Arrêts ou vide.
        TirsSubisTexte = p.TirsCadresSubis?.ToString() ?? ""; // Tirs cadrés subis ou vide.
    }

    private static int? LireEntierOptionnel(string texte, string nomChamp) // Convertit un champ vide en null et un nombre en int.
    {
        if (string.IsNullOrWhiteSpace(texte)) return null; // Un champ laissé vide signifie « statistique absente / non relevée ».
        if (int.TryParse(texte.Trim(), out var valeur)) return valeur; // Conserve un zéro mesuré ou un entier positif.
        throw new InvalidOperationException($"Le champ « {nomChamp} » doit contenir un nombre entier ou rester vide."); // Signale une saisie non numérique.
    }

    [RelayCommand]
    private async Task EnregistrerParticipationAsync() // Valide et enregistre les indicateurs du joueur sélectionné.
    {
        if (MatchSelectionne is null || ParticipationSelectionnee is null) return; // Nécessite un match et un joueur.
        EstOccupe = true; // Bloque les clics multiples.
        try
        {
            var minutes = LireEntierOptionnel(MinutesTexte, "Minutes jouées") ?? 0; // Exige un entier pour le temps de jeu.
            var requete = new RequeteSaisieParticipation( // Construit la demande d'écriture.
                ParticipationSelectionnee.Source.JoueurId, ParticipationSelectionnee.Source.EquipeId, // Joueur et équipe représentée.
                PosteJoueSelectionne.Code, minutes, // Poste occupé et minutes jouées.
                LireEntierOptionnel(ButsTexte, "Buts"), LireEntierOptionnel(PassesDecisivesTexte, "Passes décisives"), // Indicateurs décisifs.
                LireEntierOptionnel(TirsTexte, "Tirs"), LireEntierOptionnel(TirsCadresTexte, "Tirs cadrés"), // Tirs.
                LireEntierOptionnel(DuelsTentesTexte, "Duels tentés"), LireEntierOptionnel(DuelsGagnesTexte, "Duels gagnés"), // Duels.
                LireEntierOptionnel(PassesTenteesTexte, "Passes tentées"), LireEntierOptionnel(PassesReussiesTexte, "Passes réussies"), // Passes.
                LireEntierOptionnel(ArretsTexte, "Arrêts"), LireEntierOptionnel(TirsSubisTexte, "Tirs cadrés subis"), // Gardien.
                "saisie entraîneur"); // Trace explicitement l'origine humaine de la correction.

            var idJoueur = ParticipationSelectionnee.Source.JoueurId; // Garde l'identifiant du joueur modifié.
            var enregistree = await _effectifs.EnregistrerParticipationAsync(MatchSelectionne.Source.Id, requete); // Envoie à l'API PostgreSQL.
            await ChargerDetailMatchAsync(MatchSelectionne.Source.Id, idJoueur); // Recharge la liste avec les nouvelles minutes.
            CouleurStatut = Brush.Parse("#22C55E"); // Vert de confirmation.
            MessageStatut = $"Fiche enregistrée pour {enregistree.Prenom} {enregistree.Nom} ({enregistree.MinutesJouees} min, provenance : {enregistree.Provenance}). Le classement est recalculé."; // Confirme le recalcul.
        }
        catch (Exception erreur) // Affiche toute erreur métier (ex. tirs cadrés > tirs) ou d'accès.
        {
            CouleurStatut = Brush.Parse("#F87171"); // Rouge d'erreur.
            MessageStatut = erreur.Message; // Affiche le message français exact.
        }
        finally
        {
            EstOccupe = false; // Réactive les boutons.
        }
    }

    [RelayCommand]
    private async Task EnregistrerScoreMatchAsync() // Met à jour le score officiel de la rencontre sélectionnée.
    {
        if (MatchSelectionne is null) return; // Requiert un match choisi.
        EstOccupe = true; // Signale l'écriture.
        try
        {
            var scoreDom = LireEntierOptionnel(ButsDomicileTexte, "Buts domicile"); // Lit le score domicile.
            var scoreExt = LireEntierOptionnel(ButsExterieurTexte, "Buts extérieur"); // Lit le score extérieur.
            var maj = await _effectifs.MettreAJourMatchAsync(MatchSelectionne.Source.Id, new RequeteMiseAJourMatch(scoreDom, scoreExt, "Termine")); // Appelle PUT /api/v1/matchs/{id}.
            var listeMatchs = await _effectifs.LireMatchsAsync(); // Rafraîchit les libellés de scores dans la liste déroulante.
            Matchs = new ObservableCollection<MatchChoixItem>(listeMatchs.Select(m => new MatchChoixItem(m))); // Met à jour la liste.
            MatchSelectionne = Matchs.FirstOrDefault(m => m.Source.Id == maj.Id); // Resélectionne la rencontre mise à jour.
            CouleurStatut = Brush.Parse("#22C55E"); // Confirme en vert.
            MessageStatut = $"Score mis à jour : {maj.EquipeDomicile} {maj.ButsDomicile?.ToString() ?? "—"} - {maj.ButsExterieur?.ToString() ?? "—"} {maj.EquipeExterieure}."; // Message clair.
        }
        catch (Exception erreur) // Affiche l'erreur éventuelle.
        {
            CouleurStatut = Brush.Parse("#F87171"); // Rouge d'erreur.
            MessageStatut = erreur.Message; // Explique le rejet.
        }
        finally
        {
            EstOccupe = false; // Termine l'action.
        }
    }

    [RelayCommand]
    private async Task CreerNouveauMatchAsync() // Ajoute une nouvelle rencontre au calendrier puis l'ouvre pour la saisie.
    {
        if (NouvelleDomicile is null || NouvelleExterieure is null) return; // Vérifie que deux équipes sont choisies.
        EstOccupe = true; // Bloque les actions concurrentes.
        try
        {
            if (!DateTime.TryParse(NouvelleDateTexte.Trim(), out var dateLocale)) throw new InvalidOperationException("Format de date attendu : AAAA-MM-JJ (ex. 2026-11-14)."); // Valide la date saisie.
            var butsDom = LireEntierOptionnel(NouveauScoreDomicile, "Score domicile"); // Lit le score domicile initial.
            var butsExt = LireEntierOptionnel(NouveauScoreExterieur, "Score extérieur"); // Lit le score extérieur initial.
            var cree = await _effectifs.CreerMatchAsync(new RequeteCreationMatch(NouvelleDomicile.Id, NouvelleExterieure.Id, DateTime.SpecifyKind(dateLocale, DateTimeKind.Utc), "2026/2027", "Championnat de démonstration", butsDom, butsExt, "Termine")); // Crée le match sur l'API.
            var listeMatchs = await _effectifs.LireMatchsAsync(); // Recharge la liste complète.
            Matchs = new ObservableCollection<MatchChoixItem>(listeMatchs.Select(m => new MatchChoixItem(m))); // Met à jour les choix.
            MatchSelectionne = Matchs.FirstOrDefault(m => m.Source.Id == cree.Id); // Bascule immédiatement sur le nouveau match.
            CouleurStatut = Brush.Parse("#22C55E"); // Confirme en vert.
            MessageStatut = $"Nouvelle rencontre créée : {cree.EquipeDomicile} contre {cree.EquipeExterieure}. Vous pouvez saisir les prestations individuelles."; // Invite à saisir les joueurs.
        }
        catch (Exception erreur) // Remonte une erreur métier (ex. même équipe deux fois).
        {
            CouleurStatut = Brush.Parse("#F87171"); // Rouge d'alerte.
            MessageStatut = erreur.Message; // Affiche l'explication.
        }
        finally
        {
            EstOccupe = false; // Réactive les contrôles.
        }
    }

    [RelayCommand]
    private void VoirClassementRecalcule() => _ouvrirClassementDuPoste(PosteJoueSelectionne.Code); // Bascule vers le classement du poste modifié.
}
