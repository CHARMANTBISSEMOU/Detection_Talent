using Microsoft.OpenApi.Models;
using UltimateTalent.Infrastructure;
using Microsoft.EntityFrameworkCore; // Fournit l'application des migrations au démarrage.
using Microsoft.AspNetCore.Connections; // Identifie un port déjà occupé lors du lancement.
using UltimateTalent.Infrastructure.Persistence; // Fournit le contexte PostgreSQL et le peuplement fictif.

var builder = WebApplication.CreateBuilder(args);
var enDeveloppement = builder.Environment.IsDevelopment(); // Garde le mode de lancement disponible même après l'arrêt du serveur.
const string adresseLocale = "http://localhost:5080"; // Donne au client et au terminal une adresse de développement prévisible.
const string routeSwagger = "swagger"; // Définit le chemin de l'interface de documentation HTTP.
if (enDeveloppement && string.IsNullOrWhiteSpace(builder.Configuration["urls"]) && !builder.Configuration.GetSection("Kestrel:Endpoints").Exists()) // Conserve les adresses configurées explicitement.
{
    builder.WebHost.UseUrls(adresseLocale); // Utilise le port de développement même sans profil IDE.
}

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "UltimateTalent API",
        Version = "v1",
        Description = "Discover Talent. Create Opportunities. Shape Football."
    });
});

var app = builder.Build();

var initialiserBase = app.Configuration.GetValue<bool>("BaseDeDonnees:Initialiser"); // Lit l'option destinée au serveur installé pour le groupe.
var chargerDemonstration = app.Configuration.GetValue<bool>("BaseDeDonnees:PeuplerDemonstration"); // Active explicitement les trois équipes fictives.
if (initialiserBase || chargerDemonstration) // Prépare la base avant d'accepter les connexions des applications.
{
    await using var portee = app.Services.CreateAsyncScope(); // Ouvre une portée pour le contexte EF Core.
    var baseDeDonnees = portee.ServiceProvider.GetRequiredService<UltimateTalentDbContext>(); // Récupère la connexion configurée côté serveur.
    await baseDeDonnees.Database.MigrateAsync(); // Crée la base si le compte y est autorisé, puis applique les migrations manquantes.
    if (chargerDemonstration) // Réserve les données fictives aux installations qui les demandent.
    {
        await DonneesDemonstration.PeuplerAsync(baseDeDonnees); // Prépare les profils et les six matchs une seule fois.
        await DonneesDemonstration.CompleterIndicateursAsync(baseDeDonnees); // Enrichit sans doublon les bases créées avant les indicateurs détaillés.
        await DonneesDemonstration.CompleterProfilsEtClipsAsync(baseDeDonnees); // Ajoute les clés de portraits et les trois clips fictifs sans doublon.
        UltimateTalent.Api.Securite.StockageMediasLocal.InstallerDemonstration(app.Configuration, app.Environment); // Met les portraits et clips livrés à disposition sur le serveur de démonstration.
    }
}

if (enDeveloppement) // Rend Swagger accessible sur le poste de développement.
{
    app.UseSwagger();
    app.UseSwaggerUI(options => options.RoutePrefix = routeSwagger); // Expose Swagger sur /swagger.
    app.Lifetime.ApplicationStarted.Register(() => // Affiche les adresses après l'ouverture effective du serveur.
    {
        foreach (var adresse in app.Urls) // Reprend le port effectivement utilisé, y compris s'il a été personnalisé.
        {
            Console.WriteLine($"Swagger : {adresse.TrimEnd('/')}/{routeSwagger}"); // Affiche le lien complet et cliquable dans le terminal.
        }
    });
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseAuthorization();
app.MapControllers();

try // Distingue le port occupé des autres erreurs de démarrage.
{
    await app.RunAsync(); // Lance l'API et attend son arrêt.
}
catch (IOException erreur) when (erreur.InnerException is AddressInUseException) // Détecte une adresse sur laquelle Kestrel ne peut pas écouter.
{
    Console.Error.WriteLine("Le port de l'API est déjà occupé. Si UltimateTalent est déjà ouvert, utilise son onglet Swagger existant."); // Indique pourquoi une deuxième instance ne démarre pas.
    if (enDeveloppement) Console.Error.WriteLine($"Adresse Swagger locale habituelle : {adresseLocale}/{routeSwagger}"); // Donne le lien local au lieu d'un message abstrait.
    Environment.ExitCode = 1; // Conserve un code d'échec pour la seconde instance.
}

// Nécessaire pour les futurs tests d'intégration (WebApplicationFactory<Program>).
public partial class Program { }
