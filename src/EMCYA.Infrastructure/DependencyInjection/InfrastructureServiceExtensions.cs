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
        // Registrar el interceptor como singleton
        services.AddSingleton<DateTimeInterceptor>();
        
        services.AddDbContext<AppDbContext>((serviceProvider, options) =>
        {
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection"));
            // Usar la instancia del DI container en lugar de crear una nueva
            options.AddInterceptors(serviceProvider.GetRequiredService<DateTimeInterceptor>());
        });

        services.AddScoped<IEncryptionService, AesEncryptionService>();

        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));

        services.AddHttpClient<IAIService, AIServiceClient>(client =>
        {
            client.BaseAddress = new Uri(configuration["AIService:BaseUrl"] ?? "https://api.openai.com/");
        });

        return services;
    }
}
