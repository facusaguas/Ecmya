using EMCYA.Application.Abstractions;
using EMCYA.Application.DTOs;
using EMCYA.Application.Interfaces;
using EMCYA.Application.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EMCYA.Application.DependencyInjection;

public static class ApplicationServiceExtensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services, string webRootPath, IConfiguration configuration)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IClientService, ClientService>();
        services.AddScoped<IArcaAccessService, ArcaAccessService>();
        services.AddScoped<IClientEmailService, ClientEmailService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IExcelProcessingService, ExcelProcessingService>();
        services.AddScoped<IPdfProcessingService, PdfProcessingService>();
        services.AddScoped<IMonthlyReportValidationService, MonthlyReportValidationService>();
        services.AddScoped<ITaxReportValidationService, TaxReportValidationService>();
        services.AddScoped<IEmailService, EmailService>();
        
        // Register ReportFileService with WebRootPath and Configuration
        services.AddScoped<IReportFileService>(provider => 
            new ReportFileService(
                provider.GetRequiredService<EMCYA.Infrastructure.Persistence.AppDbContext>(),
                webRootPath,
                configuration
            )
        );
        
        // Register Voucher services for AI-powered receipt processing
        services.AddScoped<IVoucherImageService>(provider =>
            new VoucherImageService(
                provider.GetRequiredService<EMCYA.Infrastructure.Persistence.AppDbContext>(),
                webRootPath,
                configuration,
                provider.GetRequiredService<ILogger<VoucherImageService>>(),
                provider.GetRequiredService<IPdfImageExtractorService>()
            )
        );
        
        services.AddScoped<IVoucherReportService>(provider =>
            new VoucherReportService(
                provider.GetRequiredService<EMCYA.Infrastructure.Persistence.AppDbContext>(),
                provider.GetRequiredService<IVoucherImageService>(),
                configuration,
                webRootPath,
                provider.GetRequiredService<ILogger<VoucherReportService>>()
            )
        );
        
        // Register Gemini AI configuration
        services.Configure<GeminiConfiguration>(configuration.GetSection(GeminiConfiguration.SectionName));
        
        // Register Gemini Voucher Service for direct AI processing
        services.AddScoped<IGeminiVoucherService, GeminiVoucherService>();
        
        // Register Gemini Tax PDF Service for extracting amounts from tax PDFs
        services.AddScoped<IGeminiTaxPdfService, GeminiTaxPdfService>();
        
        // Register Gemini Monthly PDF Service for validating CUIT and period in monthly salary reports
        services.AddScoped<IGeminiMonthlyPdfService, GeminiMonthlyPdfService>();
        
        // Register Voucher Excel Service for generating Excel files
        services.AddScoped<IVoucherExcelService, VoucherExcelService>();
        
        // Register ARCA TXT Service for generating ARCA format files
        services.AddScoped<IArcaTxtService, ArcaTxtService>();
        
        // Register Voucher Processing Background Service for Hangfire jobs
        services.AddScoped<VoucherProcessingBackgroundService>();
        
        // Register PDF Image Extractor Service for processing PDF vouchers
        services.AddScoped<IPdfImageExtractorService, PdfImageExtractorService>();
        
        // Register HttpClient for n8n webhook integration and Gemini API
        services.AddHttpClient();
        services.AddHttpClient("Gemini", client =>
        {
            client.DefaultRequestHeaders.Add("Accept", "application/json");
        });
        
        return services;
    }
}
