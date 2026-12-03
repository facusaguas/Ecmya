using EMCYA.Application.DependencyInjection;
using EMCYA.Infrastructure.DependencyInjection;
using EMCYA.Modulos.Proyecciones.DependencyInjection;
using EMCYA.Web;
using Microsoft.AspNetCore.Authentication.Cookies;
using Hangfire;
using Hangfire.PostgreSql;

var builder = WebApplication.CreateBuilder(args);

// Configure file upload size limits (20MB for voucher images, 10MB default for reports)
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 20 * 1024 * 1024; // 20 MB
});

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 20 * 1024 * 1024; // 20 MB
});

builder.Services.AddControllersWithViews();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication(builder.Environment.WebRootPath, builder.Configuration);
builder.Services.AddProyecciones(builder.Configuration);

// Configurar Hangfire con PostgreSQL
builder.Services.AddHangfire(config => config
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UsePostgreSqlStorage(options => 
        options.UseNpgsqlConnection(builder.Configuration.GetConnectionString("DefaultConnection")))
);

// Agregar servidor de Hangfire con múltiples workers para procesamiento paralelo
builder.Services.AddHangfireServer(options =>
{
    options.WorkerCount = 5; // 5 workers en paralelo para procesar múltiples imágenes a la vez
    options.Queues = new[] { "vouchers", "default" }; // Cola prioritaria para vouchers
});

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// Habilitar Hangfire Dashboard (solo para administradores)
app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    Authorization = new[] { new HangfireAuthorizationFilter() }
});

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}")
    .WithStaticAssets();

// Seed inicial solo en Development
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<EMCYA.Infrastructure.Persistence.AppDbContext>();
    await EMCYA.Infrastructure.Persistence.DbSeeder.SeedAsync(db);
}

app.Run();
