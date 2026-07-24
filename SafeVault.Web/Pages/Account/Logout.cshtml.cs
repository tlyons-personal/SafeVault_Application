using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SafeVault.Web.Models;

namespace SafeVault.Web.Pages.Account;

/// <summary>
/// Handles sign-out operations for the account pages.
/// </summary>
public class LogoutModel : PageModel
{
    private readonly SignInManager<ApplicationUser> _signInManager;

    public LogoutModel(SignInManager<ApplicationUser> signInManager)
    {
        _signInManager = signInManager;
    }

    /// <summary>
    /// Signs out the current user and redirects to the home page.
    /// </summary>
    public async Task<IActionResult> OnPostAsync()
    {
        await _signInManager.SignOutAsync();

        return RedirectToPage("/Index");
    }

    /// <summary>
    /// Signs out the current user and returns the current page.
    /// </summary>
    /// <returns></returns>
    public async Task<IActionResult> OnGetAsync()
    {
        await _signInManager.SignOutAsync();

        return Page();
    }
}
