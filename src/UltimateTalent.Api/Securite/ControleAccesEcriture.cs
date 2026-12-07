using System.Net; // Identifie les adresses IP de boucle locale (127.0.0.1 et ::1).
using System.Security.Cryptography; // Permet de comparer une clé d'accès en temps constant.
using System.Text; // Convertit les chaînes de clé en octets UTF-8.
using Microsoft.AspNetCore.Mvc; // Produit les réponses HTTP de refus d'accès.

namespace UltimateTalent.Api.Securite; // Regroupe les vérifications d'accès et le stockage local de l'API.

public static class ControleAccesEcriture // Protège les routes de modification tant que les comptes complets ne sont pas activés.
{
    public const string NomEnteteCle = "X-UltimateTalent-Cle"; // En-tête HTTP attendu lorsqu'une clé d'écriture est configurée.

    public static ActionResult? Verifier(HttpContext contexte, IConfiguration configuration, IHostEnvironment environnement) // Renvoie null si autorisé, ou une erreur HTTP sinon.
    {
        var cleAttendue = configuration["Securite:CleEcritureEntraineur"]; // Lit la clé d'écriture facultative côté serveur.
        if (!string.IsNullOrWhiteSpace(cleAttendue)) // Exige la clé dès qu'elle est définie, même en local.
        {
            var cleRecue = contexte.Request.Headers[NomEnteteCle].ToString(); // Récupère la clé transmise par le client autorisé.
            var octetsAttendus = Encoding.UTF8.GetBytes(cleAttendue); // Encode la clé de référence en UTF-8.
            var octetsRecus = Encoding.UTF8.GetBytes(cleRecue); // Encode la clé reçue en UTF-8.
            if (octetsAttendus.Length == octetsRecus.Length && CryptographicOperations.FixedTimeEquals(octetsAttendus, octetsRecus)) // Compare sans fuite temporelle.
            {
                return null; // Autorise l'écriture avec la clé valide.
            }

            return new ObjectResult("Clé d'accès entraîneur manquante ou invalide.") { StatusCode = StatusCodes.Status401Unauthorized }; // Refuse avec statut 401.
        }

        var adresseDistante = contexte.Connection.RemoteIpAddress; // Lit l'adresse réseau de l'appelant.
        var appelLocal = adresseDistante is null || IPAddress.IsLoopback(adresseDistante); // Accepte la boucle locale du poste de développement (ou test en mémoire).
        if (environnement.IsDevelopment() && appelLocal) // Limite l'écriture sans clé au poste local en développement.
        {
            return null; // Autorise la saisie locale de démonstration.
        }

        return new ObjectResult("Écriture refusée hors du poste local sans clé 'Securite:CleEcritureEntraineur' configurée.") { StatusCode = StatusCodes.Status403Forbidden }; // Bloque toute exposition externe non protégée.
    }
}

public static class StockageMediasLocal // Résout de façon sûre les chemins de portraits et de clips sur le disque du serveur.
{
    public static void InstallerDemonstration(IConfiguration configuration, IHostEnvironment environnement) // Installe les médias fournis avec la démonstration.
    {
        var source = Path.Combine(AppContext.BaseDirectory, "MediasDemonstration"); // Cherche les fichiers livrés avec le serveur compilé.
        if (!Directory.Exists(source)) source = Path.Combine(environnement.ContentRootPath, "MediasDemonstration"); // Accepte aussi une exécution depuis les sources.
        var destination = ObtenirRacine(configuration, environnement); // Prépare le stockage mutable du serveur.
        foreach (var dossier in new[] { "portraits", "clips" }) // Copie uniquement les deux familles de médias fictifs livrés.
        {
            var dossierSource = Path.Combine(source, dossier); // Sélectionne le dossier de ressources correspondant.
            if (!Directory.Exists(dossierSource)) continue; // Permet une compilation sans ressources de démonstration.
            foreach (var fichier in Directory.EnumerateFiles(dossierSource)) // Parcourt les ressources placées directement dans le dossier.
            {
                var cible = Path.Combine(destination, dossier, Path.GetFileName(fichier)); // Conserve le nom utilisé dans les données fictives.
                if (!File.Exists(cible)) File.Copy(fichier, cible); // Préserve tout portrait ou clip déjà remplacé par un utilisateur.
            }
        }
    }

    private static bool EstDansRacine(string racine, string chemin) // Vérifie que le chemin se trouve dans un vrai sous-dossier de la racine.
    {
        var relatif = Path.GetRelativePath(racine, chemin); // Calcule le trajet depuis le dossier de stockage.
        return !Path.IsPathRooted(relatif) && relatif != ".." && !relatif.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal); // Écarte les chemins absolus et les remontées de dossier.
    }

    public static string ObtenirRacine(IConfiguration configuration, IHostEnvironment environnement) // Détermine le dossier racine des médias locaux.
    {
        var cheminConfigure = configuration["Medias:DossierStockage"]; // Permet au serveur commun de choisir un emplacement dédié.
        var racine = string.IsNullOrWhiteSpace(cheminConfigure) // Choisit le dossier par défaut si rien n'est configuré.
            ? Path.Combine(environnement.ContentRootPath, "App_Data", "medias") // Garde les médias dans un sous-dossier local à l'API.
            : Path.GetFullPath(cheminConfigure); // Normalise le chemin personnalisé.
        Directory.CreateDirectory(Path.Combine(racine, "portraits")); // Garantit l'existence du sous-dossier des portraits.
        Directory.CreateDirectory(Path.Combine(racine, "clips")); // Garantit l'existence du sous-dossier des clips MP4.
        Directory.CreateDirectory(Path.Combine(racine, "galerie")); // Garantit l'existence du sous-dossier des photos de galerie.
        return racine; // Retourne la racine prête à l'emploi.
    }

    public static string? TrouverCheminPortrait(string racine, string? clePortrait, Guid joueurId) // Cherche un fichier portrait réellement disponible.
    {
        var candidats = new List<string>(); // Liste les emplacements locaux autorisés pour ce joueur.
        if (!string.IsNullOrWhiteSpace(clePortrait)) // Teste d'abord la clé enregistrée dans PostgreSQL.
        {
            var relatifNettoye = clePortrait.Replace('/', Path.DirectorySeparatorChar).TrimStart(Path.DirectorySeparatorChar); // Normalise les séparateurs.
            var complet = Path.GetFullPath(Path.Combine(racine, relatifNettoye)); // Calcule le chemin absolu.
            if (EstDansRacine(racine, complet)) candidats.Add(complet); // Rejette aussi un dossier voisin dont le nom commence par celui de la racine.
        }

        candidats.Add(Path.Combine(racine, "portraits", $"{joueurId:N}.png")); // Retrouve le portrait livré même si une ancienne clé de démonstration est restée en base.
        candidats.Add(Path.Combine(racine, "portraits", $"{joueurId:D}.png")); // Accepte aussi l'identifiant avec tirets.
        candidats.Add(Path.Combine(racine, "portraits", $"{joueurId:D}.jpg")); // Accepte aussi un JPEG nommé par l'identifiant du joueur.
        candidats.Add(Path.Combine(racine, "portraits", $"{joueurId:D}.jpeg")); // Accepte aussi un JPEG à extension longue.
        candidats.Add(Path.Combine(racine, "portraits", $"{joueurId:D}.webp")); // Accepte aussi une image WebP.
        return candidats.FirstOrDefault(File.Exists); // Retourne le premier fichier trouvé, ou null si le portrait est encore attendu.
    }

    public static string? TrouverCheminClip(string racine, string? cleStockage, string nomFichierAttendu) // Cherche le fichier MP4 d'un extrait vidéo.
    {
        var racineAbsolue = Path.GetFullPath(racine); // Fixe la frontière de sécurité du stockage.
        if (!string.IsNullOrWhiteSpace(cleStockage)) // Vérifie d'abord la clé enregistrée lors d'un dépôt.
        {
            var cheminCle = Path.GetFullPath(Path.Combine(racineAbsolue, cleStockage.Replace('/', Path.DirectorySeparatorChar))); // Résout le chemin du fichier déposé.
            if (EstDansRacine(racineAbsolue, cheminCle) && File.Exists(cheminCle)) return cheminCle; // Retourne le fichier s'il est dans la racine et présent.
        }

        var nomSeul = Path.GetFileName(nomFichierAttendu); // Élimine tout chemin relatif éventuel du nom attendu.
        if (string.IsNullOrWhiteSpace(nomSeul)) return null; // Abandonne si aucun nom de fichier n'est défini.
        var cheminAttendu = Path.Combine(racineAbsolue, "clips", nomSeul); // Cherche dans le sous-dossier clips par son nom de référence.
        return File.Exists(cheminAttendu) ? cheminAttendu : null; // Indique si le MP4 a été déposé ou reste attendu.
    }
}
