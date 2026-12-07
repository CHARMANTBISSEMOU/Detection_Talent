using Avalonia.Controls.ApplicationLifetimes; // Fournit la durée de vie du bureau Windows.
using Avalonia.Markup.Xaml; // Charge les styles et DataTemplates de App.axaml.
using UltimateTalent.Desktop.Services; // Fournit les clients HTTP et le secours local.
using UltimateTalent.Desktop.ViewModels; // Fournit le modèle de la fenêtre principale.
using UltimateTalent.Desktop.Views; // Fournit la fenêtre principale Avalonia.

namespace UltimateTalent.Desktop; // Espace racine de l'application cliente.

public partial class App : Avalonia.Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this); // Charge les ressources XAML.

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime bureau) // Vérifie l'exécution sur poste Windows.
        {
            var urlConfiguree = Environment.GetEnvironmentVariable("ULTIMATETALENT_API_URL"); // Lit d'abord la variable d'environnement du groupe.
            if (string.IsNullOrWhiteSpace(urlConfiguree)) // Cherche aussi un fichier api-url.txt éventuel dans le dossier du paquet local.
            {
                var cheminFichierUrl = Path.Combine(AppContext.BaseDirectory, "api-url.txt"); // Fichier texte simple livrable avec l'exécutable.
                if (File.Exists(cheminFichierUrl)) urlConfiguree = File.ReadAllText(cheminFichierUrl).Trim(); // Lit l'adresse configurée localement.
            }

            var urlBase = string.IsNullOrWhiteSpace(urlConfiguree) ? "http://localhost:5080" : urlConfiguree.Trim(); // Utilise le port local 5080 par défaut.
            var apiUri = new Uri(urlBase.TrimEnd('/') + "/"); // Garantit le slash final attendu par HttpClient.BaseAddress.
            var cleEcriture = Environment.GetEnvironmentVariable("ULTIMATETALENT_API_KEY"); // Clé entraîneur facultative si configurée côté serveur.
            var serviceEffectifs = new EffectifsAvecRepli(new EffectifsHttpService(apiUri, cleEcriture), new EffectifsLocalService()); // Branche l'API avec secours hors ligne.

            bureau.MainWindow = new MainWindow // Instancie la fenêtre principale.
            {
                DataContext = new MainWindowViewModel(serviceEffectifs, new ApiHealthClient(apiUri)) // Fournit le modèle de vue principal.
            };
        }

        base.OnFrameworkInitializationCompleted(); // Finalise le démarrage Avalonia.
    }
}
