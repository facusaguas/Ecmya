using Hangfire.Dashboard;

namespace EMCYA.Web;

/// <summary>
/// Filtro de autorización para el Dashboard de Hangfire
/// Permite acceso a cualquier usuario autenticado
/// </summary>
public class HangfireAuthorizationFilter : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context)
    {
        var httpContext = context.GetHttpContext();
        
        // Permitir acceso a cualquier usuario autenticado
        return httpContext.User.Identity?.IsAuthenticated == true;
    }
}
