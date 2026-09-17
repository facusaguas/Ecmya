using Hangfire.Dashboard;

namespace EMCYA.Web;

/// <summary>
/// Filtro de autorización para el Dashboard de Hangfire
/// Solo permite acceso a usuarios autenticados con rol Admin
/// </summary>
public class HangfireAuthorizationFilter : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context)
    {
        var httpContext = context.GetHttpContext();
        
        // Permitir acceso solo si el usuario está autenticado y es Admin
        return httpContext.User.Identity?.IsAuthenticated == true 
            && httpContext.User.IsInRole("Admin");
    }
}
