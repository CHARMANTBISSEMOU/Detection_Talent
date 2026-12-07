using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using UltimateTalent.Application.Abstractions;
using UltimateTalent.Infrastructure.Persistence;
using UltimateTalent.Infrastructure.Services;

namespace UltimateTalent.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException(
                "La chaîne de connexion 'ConnectionStrings:Default' est absente. " +
                "Définissez-la via les User Secrets (développement) ou les variables d'environnement (production).");

        services.AddDbContext<UltimateTalentDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsAssembly(typeof(UltimateTalentDbContext).Assembly.FullName)));

        services.AddSingleton<IClock, SystemClock>();
        return services;
    }
}
