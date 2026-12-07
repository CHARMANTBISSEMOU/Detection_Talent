using Avalonia.Media.Imaging; // Décode la miniature du portrait.
using UltimateTalent.Desktop.Services; // Télécharge les octets du portrait publié.
using UltimateTalent.Shared.Contracts; // Fournit le résumé partagé d'un joueur.

namespace UltimateTalent.Desktop.ViewModels; // Regroupe les modèles de vue de l'interface.

/// <summary>Présente un joueur dans la liste, avec des libellés français prêts à afficher.</summary>
public sealed class JoueurItemViewModel : ViewModelBase
{
    private readonly JoueurResume _source; // Résumé partagé conservé en référence.

    public JoueurItemViewModel(JoueurResume source) // Prépare l'affichage d'un joueur.
    {
        _source = source; // Conserve le résumé reçu de l'API ou du repli local.
    }

    public Guid Id => _source.Id; // Identifiant stable utilisé pour ouvrir la fiche.
    public string NomComplet => $"{_source.Prenom} {_source.Nom}"; // Nom affiché dans la carte.
    public string Club => _source.Club; // Club actuel du joueur.
    public string Poste => LibellesSportifs.TraduirePoste(_source.PostePrincipal); // Poste principal traduit en français.
    public string CodePoste => _source.PostePrincipal; // Code d'énumération conservé au besoin.
    public string PosteSecondaireAffiche => string.IsNullOrWhiteSpace(_source.PosteSecondaire) ? string.Empty : $"Secondaire : {LibellesSportifs.TraduirePoste(_source.PosteSecondaire)}"; // Poste secondaire éventuel.
    public bool APosteSecondaire => !string.IsNullOrWhiteSpace(_source.PosteSecondaire); // Active l'affichage du poste secondaire.
    public string NumeroAffiche => _source.Numero is { } numero ? $"N° {numero}" : "N° —"; // Numéro de maillot lisible.
    public string Initiale => string.IsNullOrEmpty(_source.Prenom) ? "?" : _source.Prenom[..1]; // Initiale affichée dans l'avatar.
    public bool PortraitAttendu => string.IsNullOrWhiteSpace(_source.Portrait); // Vrai tant que le fichier portrait n'est pas déposé.
    public bool EstDemonstration => _source.EstDemonstration; // Signale un profil fictif de démonstration.

    private Bitmap? _imagePortrait; // Miniature du portrait chargée, si publiée.
    public Bitmap? ImagePortrait { get => _imagePortrait; private set { _imagePortrait = value; OnPropertyChanged(nameof(ImagePortrait)); OnPropertyChanged(nameof(PortraitDisponible)); } } // Notifie la vue.
    public bool PortraitDisponible => _imagePortrait is not null; // Vrai si une miniature est prête à afficher.

    public async Task ChargerPortraitAsync(IEffectifsService effectifs) // Charge la miniature du portrait si elle est annoncée.
    {
        if (string.IsNullOrWhiteSpace(_source.Portrait) || _imagePortrait is not null) return; // Rien à charger.
        var octets = await effectifs.LireOctetsMediaAsync(_source.Portrait); // Télécharge les octets de l'image.
        if (octets is not { Length: > 0 }) return; // Portrait encore absent côté serveur.
        using var memoire = new MemoryStream(octets); // Flux mémoire pour Avalonia.
        ImagePortrait = new Bitmap(memoire); // Décode la miniature.
    }
}
