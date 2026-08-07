using EMCYA.Domain.Interfaces;
using EMCYA.Infrastructure.ExternalServices.AI;
using EMCYA.Infrastructure.Persistence;
using EMCYA.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EMCYA.Infrastructure.DependencyInjection;

public static class InfrastructureServiceExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<IEncryptionService, AesEncryptionService>();

        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));

        services.AddHttpClient<IAIService, AIServiceClient>(client =>
        {
            client.BaseAddress = new Uri(configuration["AIService:BaseUrl"] ?? "https://api.openai.com/");
        });

        return services;
    }
}
