using EMCYA.Application.Interfaces;
using EMCYA.Application.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EMCYA.Application.DependencyInjection;

public static class ApplicationServiceExtensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services, string webRootPath, IConfiguration configuration)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IClientService, ClientService>();
        services.AddScoped<IArcaAccessService, ArcaAccessService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IExcelProcessingService, ExcelProcessingService>();
        services.AddScoped<IPdfProcessingService, PdfProcessingService>();
        services.AddScoped<IMonthlyReportValidationService, MonthlyReportValidationService>();
        services.AddScoped<IEmailService, EmailService>();
        
        // Register ReportFileService with WebRootPath and Configuration
        services.AddScoped<IReportFileService>(provider => 
            new ReportFileService(
                provider.GetRequiredService<EMCYA.Infrastructure.Persistence.AppDbContext>(),
                webRootPath,
                configuration
            )
        );
        
        return services;
    }
}
