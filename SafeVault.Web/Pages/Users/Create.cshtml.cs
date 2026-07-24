using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MySqlConnector;
using SafeVault.Web.Data;
using SafeVault.Web.Models;

namespace SafeVault.Web.Pages.Users;

/// <summary>
/// Handles creation of user records from the Users/Create page.
/// Requires an authenticated user, performs basic input sanitization checks,
/// and inserts a new user row into the Users table using parameterized SQL.
/// </summary>
[Authorize(Roles = "Admin")]
public class CreateModel : PageModel
{
    private readonly SafeVaultContext _context;
    private readonly IConfiguration _configuration;

    public CreateModel(SafeVaultContext context, IConfiguration configuration)
    {
        _context = context;
        _configuration = configuration;
    }

    [BindProperty]
    public User user { get; set; } = new();

    /// <summary>
    /// Processes form submission, validates and sanitizes input, 
    /// and creates a new user record.
    /// </summary>
    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
            return Page();

        var connectionString = _configuration.GetConnectionString("SafeVaultDB");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            ModelState.AddModelError(string.Empty, "Database connection is not configured.");
            return Page();
        }

        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();

        await using var command = new MySqlCommand(
            "INSERT INTO Users (Username, Email) VALUES (@username, @email)",
            connection);

        command.Parameters.AddWithValue("@username", user.Username);
        command.Parameters.AddWithValue("@email", user.Email);

        await command.ExecuteNonQueryAsync();

        return RedirectToPage("/Index");
    }
}
