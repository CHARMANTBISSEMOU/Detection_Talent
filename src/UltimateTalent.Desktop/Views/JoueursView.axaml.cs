using Avalonia.Controls; // Fournit UserControl pour l'écran.
using Avalonia.Platform.Storage; // Fournit le sélecteur de fichiers et le filtre des images.
using UltimateTalent.Desktop.ViewModels; // Fournit JoueursViewModel pour récupérer le contexte.

namespace UltimateTalent.Desktop.Views; // Regroupe les vues Avalonia.

public partial class JoueursView : UserControl
{
    public JoueursView() => InitializeComponent(); // Charge le fichier XAML associé.

    private async void ChoisirPortraitNouveau_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) // Ouvre le sélecteur d'image et mémorise le chemin.
    {
        if (DataContext is not JoueursViewModel vm) return; // Nécessite le modèle de vue.
        var haut = TopLevel.GetTopLevel(this); // Récupère le TopLevel.
        if (haut is null || haut.StorageProvider is not { } stockage) return; // Sécurité.
        var fichiers = await stockage.OpenFilePickerAsync(new FilePickerOpenOptions // Ouvre le dialogue.
        {
            Title = "Choisir une photo de portrait", // Titre.
            AllowMultiple = false, // Une seule image.
            FileTypeFilter = new[] { new FilePickerFileType("Image") { Patterns = new[] { "*.png", "*.jpg", "*.jpeg", "*.webp" } } }, // Filtre les images.
        });
        if (fichiers.Count == 0) return; // Annulation.
        var chemin = fichiers[0].TryGetLocalPath(); // Chemin local.
        if (!string.IsNullOrWhiteSpace(chemin)) vm.AssignerPortraitNouveau(chemin); // Mémorise le chemin.
    }
}