namespace UltimateTalent.Desktop.ViewModels; // Regroupe les modèles de vue de l'interface.

/// <summary>Page de présentation pour un module en cours de préparation.</summary>
public sealed class PageIndisponibleViewModel : ViewModelBase
{
    public PageIndisponibleViewModel(string titre, string message) // Prépare le contenu de la page.
    {
        Titre = titre; // Conserve le titre du module.
        Message = message; // Conserve le message d'état.
    }

    public string Titre { get; } // Titre affiché en haut de la page.
    public string Message { get; } // Message expliquant l'état du module.
}