using EMCYA.Application.Interfaces;
using EMCYA.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace EMCYA.Application.DependencyInjection;

public static class ApplicationServiceExtensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IClientService, ClientService>();
        services.AddScoped<IArcaAccessService, ArcaAccessService>();
        services.AddScoped<IReportService, ReportService>();
        return services;
    }
}
