using Microsoft.OpenApi.Models;
using UltimateTalent.Infrastructure;
using Microsoft.EntityFrameworkCore; // Fournit l'application des migrations au démarrage.
using UltimateTalent.Infrastructure.Persistence; // Fournit le contexte PostgreSQL et le peuplement fictif.

var builder = WebApplication.CreateBuilder(args);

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

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseAuthorization();
app.MapControllers();

app.Run();

// Nécessaire pour les futurs tests d'intégration (WebApplicationFactory<Program>).
public partial class Program { }
