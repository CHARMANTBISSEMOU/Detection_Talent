using Avalonia.Controls; // Fournit Button et la liaison d'événement Click.
using Avalonia.Platform.Storage; // Fournit le sélecteur de fichiers et le filtre .mp4.
using UltimateTalent.Desktop.ViewModels; // Fournit ClipItemViewModel pour récupérer le clip associé au bouton.

namespace UltimateTalent.Desktop.Views; // Regroupe les vues Avalonia.

public partial class FicheJoueurView : UserControl
{
    public FicheJoueurView() => InitializeComponent(); // Charge le fichier XAML associé.

    private async void AssocierMp4_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) // Ouvre le sélecteur MP4 puis dépose le fichier sur le clip associé.
    {
        if (sender is not Button bouton || bouton.DataContext is not ClipItemViewModel clip) // Vérifie que le bouton porte bien le clip concerné.
        {
            return; // Ne fait rien si le contexte est absent.
        }

        var niveauSuperieur = TopLevel.GetTopLevel(this); // Récupère le TopLevel nécessaire au sélecteur de fichiers.
        if (niveauSuperieur is null) // Sécurité si aucune fenêtre n'est accessible.
        {
            return; // Abandonne l'ouverture du sélecteur.
        }

        var stockage = niveauSuperieur.StorageProvider; // Fournisseur de fichiers de la fenêtre.
        if (stockage is null) // Le fournisseur peut être indisponible sur certaines plateformes.
        {
            return; // Abandonne proprement.
        }

        var fichiers = await stockage.OpenFilePickerAsync(new FilePickerOpenOptions // Ouvre le dialogue de sélection.
        {
            Title = "Associer un fichier MP4 au clip", // Titre du dialogue.
            AllowMultiple = false, // Un seul fichier à la fois.
            FileTypeFilter = new[] { new FilePickerFileType("Vidéo MP4") { Patterns = new[] { "*.mp4" } } }, // Filtre l'extension .mp4.
        });

        if (fichiers.Count == 0) // L'utilisateur a annulé la sélection.
        {
            return; // Ne fait rien.
        }

        var chemin = fichiers[0].TryGetLocalPath(); // Obtient le chemin local du fichier choisi.
        if (string.IsNullOrWhiteSpace(chemin)) // Ignore une source qui n'est pas un fichier local.
        {
            return; // Ne poursuit pas.
        }

        await clip.DeposerMp4LocalAsync(chemin); // Dépose le MP4 sur le clip puis recharge la fiche.
    }

    private async void ChoisirPortrait_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) // Ouvre le sélecteur d'image de portrait puis téléverse.
    {
        if (DataContext is not FicheJoueurViewModel vue) return; // Modèle requis.
        var chemin = await ChoisirFichierImageAsync("Choisir un portrait"); // Sélectionne l'image.
        if (chemin is not null) await vue.DeposerPortraitLocalAsync(chemin); // Téléverse le portrait.
    }

    private async void ChoisirPhotoGalerie_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) // Ouvre le sélecteur et mémorise la photo de galerie.
    {
        if (DataContext is not FicheJoueurViewModel vue) return; // Modèle requis.
        var chemin = await ChoisirFichierImageAsync("Choisir une photo de galerie"); // Sélectionne l'image.
        if (chemin is not null) vue.AssignerPortraitEnAttente(chemin); // Mémorise la photo.
    }

    private async void ChoisirClipMp4_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) // Ouvre le sélecteur MP4 et mémorise le chemin.
    {
        if (DataContext is not FicheJoueurViewModel vue) return; // Modèle requis.
        var chemin = await ChoisirFichierMp4Async(); // Sélectionne le MP4.
        if (chemin is not null) vue.AssignerClipChemin(chemin); // Mémorise le chemin.
    }

    private async Task<string?> ChoisirFichierImageAsync(string titre) // Ouvre un sélecteur filtré sur les images.
    {
        var haut = TopLevel.GetTopLevel(this); // TopLevel.
        if (haut is null || haut.StorageProvider is not { } stockage) return null; // Sécurité.
        var fichiers = await stockage.OpenFilePickerAsync(new FilePickerOpenOptions // Ouvre le dialogue.
        {
            Title = titre, // Titre.
            AllowMultiple = false, // Une seule image.
            FileTypeFilter = new[] { new FilePickerFileType("Image") { Patterns = new[] { "*.png", "*.jpg", "*.jpeg", "*.webp" } } }, // Filtre les images.
        });
        if (fichiers.Count == 0) return null; // Annulation.
        return fichiers[0].TryGetLocalPath(); // Chemin local.
    }

    private async Task<string?> ChoisirFichierMp4Async() // Ouvre un sélecteur filtré sur le MP4.
    {
        var haut = TopLevel.GetTopLevel(this); // TopLevel.
        if (haut is null || haut.StorageProvider is not { } stockage) return null; // Sécurité.
        var fichiers = await stockage.OpenFilePickerAsync(new FilePickerOpenOptions // Ouvre le dialogue.
        {
            Title = "Choisir un fichier MP4", // Titre.
            AllowMultiple = false, // Un seul fichier.
            FileTypeFilter = new[] { new FilePickerFileType("Vidéo MP4") { Patterns = new[] { "*.mp4" } } }, // Filtre le MP4.
        });
        if (fichiers.Count == 0) return null; // Annulation.
        return fichiers[0].TryGetLocalPath(); // Chemin local.
    }
}