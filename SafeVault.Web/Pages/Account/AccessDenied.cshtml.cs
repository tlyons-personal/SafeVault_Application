using Microsoft.AspNetCore.Mvc.RazorPages;

namespace SafeVault.Web.Pages.Account;

/// <summary>
/// Represents the Access Denied page shown when a user is authenticated
/// but does not have permission to access a protected resource
/// </summary>
public class AccessDeniedModel : PageModel
{
    /// <summary>
    /// Handles GET requests for the Access Denied page.
    /// No additional server-side processing is required; the Razor Page
    /// renders a static authorization error message.
    /// </summary>
    public void OnGet()
    {
    }
}