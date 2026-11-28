using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProvisionerCore.Data;

namespace ProvisionerCore;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddProvisionerData(this IServiceCollection services, string connectionString)
    {
        Action<DbContextOptionsBuilder> cfg = o => o.UseNpgsql(connectionString);
        services.AddDbContext<AppDbContext>(cfg, ServiceLifetime.Scoped, ServiceLifetime.Singleton);
        services.AddDbContextFactory<AppDbContext>(cfg);
        return services;
    }
}
