using System.Text.Json; // Détecte les réponses JSON invalides.
using Avalonia.Media; // Fournit IBrush pour les couleurs compilées des badges Avalonia.
using CommunityToolkit.Mvvm.ComponentModel; // Génère les propriétés observables MVVM.
using CommunityToolkit.Mvvm.Input; // Génère les commandes de navigation.
using UltimateTalent.Desktop.Services; // Fournit le service des effectifs et le client de santé.

namespace UltimateTalent.Desktop.ViewModels; // Regroupe les modèles de vue Avalonia.

/// <summary>Fenêtre principale : navigation entre Joueurs, Classements, Comparaison, Saisie et état API.</summary>
public partial class MainWindowViewModel : ViewModelBase
{
    private readonly IEffectifsService _effectifs; // Source HTTP prioritaire avec repli hors ligne.
    private readonly IApiHealthClient _clientSante; // Client de contrôle de santé de l'API et de PostgreSQL.

    public MainWindowViewModel(IEffectifsService effectifs, IApiHealthClient clientSante) // Initialise la fenêtre principale.
    {
        _effectifs = effectifs; // Conserve le service de données.
        _clientSante = clientSante; // Conserve le client de santé.
        _effectifs.EtatSourceChange += MettreAJourBadgeSource; // Suit automatiquement les bascules en ligne / hors ligne.
        MettreAJourBadgeSource(); // Initialise le badge de source.
        PageCourante = new ClassementViewModel(_effectifs, id => OuvrirFiche(id, AfficherClassements), OuvrirComparaisonDepuisClassement); // Le parcours de démonstration part du classement !
        _ = VerifierConnexionAsync(); // Vérifie automatiquement l'API et PostgreSQL dès l'ouverture.
    }

    public string Slogan => "Discover Talent. Create Opportunities. Shape Football."; // Slogan officiel du projet.
    public string AdresseApiAffichee => $"API : {_effectifs.AdresseApi}"; // Rappelle l'adresse configurée via ULTIMATETALENT_API_URL.

    [ObservableProperty] private ViewModelBase? _pageCourante; // Écran actuellement affiché dans la zone centrale.
    [ObservableProperty] private string _messageConnexion = "Vérification de l'API en cours…"; // Détail de l'état de connexion.
    [ObservableProperty] private string _libelleSource = "Connexion API…"; // Texte court du badge dans la barre supérieure.
    [ObservableProperty] private IBrush _fondBadgeSource = Brush.Parse("#1E293B"); // Couleur de fond du badge de source.
    [ObservableProperty] private IBrush _texteBadgeSource = Brush.Parse("#9FB0C3"); // Couleur du texte du badge de source.
    [ObservableProperty] private bool _estOccupe; // Désactive le bouton pendant la vérification.

    private void MettreAJourBadgeSource() // Reflète visuellement si l'application lit PostgreSQL ou le secours local.
    {
        if (_effectifs.EstHorsLigne) // Cas où l'API ne répond pas.
        {
            LibelleSource = "Hors ligne (données locales)"; // Avertit clairement l'utilisateur.
            FondBadgeSource = Brush.Parse("#451A03"); // Fond ambre.
            TexteBadgeSource = Brush.Parse("#FBBF24"); // Texte ambre.
        }
        else // Cas normal connecté à l'API.
        {
            LibelleSource = "Connecté à l'API"; // Confirme la lecture distante.
            FondBadgeSource = Brush.Parse("#0F2942"); // Fond bleu soutenu.
            TexteBadgeSource = Brush.Parse("#38BDF8"); // Texte bleu clair.
        }
    }

    [RelayCommand]
    private void AfficherJoueurs() => PageCourante = new JoueursViewModel(_effectifs, id => OuvrirFiche(id, AfficherJoueurs)); // Ouvre l'annuaire filtrable des 33 joueurs.

    [RelayCommand]
    private void AfficherClassements() => PageCourante = new ClassementViewModel(_effectifs, id => OuvrirFiche(id, AfficherClassements), OuvrirComparaisonDepuisClassement); // Ouvre le classement statistique.

    [RelayCommand]
    private void AfficherComparaison() => PageCourante = new ComparaisonViewModel(_effectifs, id => OuvrirFiche(id, AfficherComparaison)); // Ouvre le duel côte à côte de deux joueurs.

    [RelayCommand]
    private void AfficherSaisieMatch() => PageCourante = new SaisieMatchViewModel(_effectifs, OuvrirClassementPourPoste); // Ouvre le formulaire entraîneur de saisie par match.

    [RelayCommand]
    private async Task VerifierConnexionAsync() // Interroge GET /api/v1/health et rafraîchit le statut.
    {
        EstOccupe = true; // Indique l'appel en cours.
        MessageConnexion = $"Vérification sur {_effectifs.AdresseApi}…"; // Affiche l'URL testée.
        try
        {
            var sante = await _clientSante.GetHealthAsync(); // Appelle le point de santé de l'API.
            MessageConnexion = sante switch // Traduit la réponse reçue.
            {
                null => "Réponse vide reçue de l'API.", // Cas anormal.
                { DatabaseReachable: true } => $"API active (v{sante.Version}) — PostgreSQL connecté.", // Tout le socle serveur répond.
                _ => $"API joignable (v{sante.Version}) mais PostgreSQL injoignable.", // Base arrêtée ou mal configurée.
            };
            if (sante is { DatabaseReachable: true } && _effectifs.EstHorsLigne) // Si l'API vient d'être démarrée, recharge l'écran courant sur l'API !
            {
                await _effectifs.LireEquipesAsync(); // Réinitialise le drapeau EstHorsLigne à false.
                AfficherClassements(); // Rafraîchit l'affichage avec les vraies données PostgreSQL.
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException) // Serveur arrêté.
        {
            MessageConnexion = $"API injoignable ({_effectifs.AdresseApi}). Mode hors ligne actif."; // Indique le repli.
            LibelleSource = "Hors ligne (données locales)"; FondBadgeSource = Brush.Parse("#451A03"); TexteBadgeSource = Brush.Parse("#FBBF24"); // Met le badge en ambre.
        }
        finally
        {
            EstOccupe = false; // Réactive le bouton.
        }
    }

    private void OuvrirFiche(Guid joueurId, Action actionRetour) => PageCourante = new FicheJoueurViewModel(_effectifs, joueurId, actionRetour); // Ouvre la fiche et revient à l'écran appelant.
    private void OuvrirComparaisonDepuisClassement(string codePoste, Guid joueurId) => PageCourante = new ComparaisonViewModel(_effectifs, id => OuvrirFiche(id, AfficherComparaison), codePoste, joueurId); // Ouvre le duel sur ce joueur.
    private void OuvrirClassementPourPoste(string codePoste) => PageCourante = new ClassementViewModel(_effectifs, id => OuvrirFiche(id, AfficherClassements), OuvrirComparaisonDepuisClassement, codePoste); // Vérifie aussitôt le recalcul.
}
