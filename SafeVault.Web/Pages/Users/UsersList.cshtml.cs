using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using SafeVault.Web.Data;
using SafeVault.Web.Models;

namespace SafeVault.Web.Pages.Users;

/// <summary>
/// Displays a list of users and supports optional filtering by username or email.
/// Requires an authenticated user and retrieves results from the Users table,
/// ordered by user identifier.
/// </summary>
[Authorize(Roles = "Admin,Analyst,User")]
public class UsersListModel : PageModel
{
    private readonly SafeVaultContext _context;

    private readonly string _connectionString;

    public UsersListModel(SafeVaultContext context, IConfiguration configuration)
    {
        _context = context;
        _connectionString = configuration.GetConnectionString("SafeVaultDB")
        ?? throw new InvalidOperationException("Connection string 'SafeVaultDB' was not found.");
    }

    public IList<User> users { get; private set; } = new List<User>();

    /// <summary>
    /// Handles GET requests and loads users, optionally filtered by a search term.
    /// </summary>
    /// <param name="searchTerm">
    /// Handles GET requests and loads users, optionally filtered by a search term.
    /// </param>
    public async Task OnGetAsync(string? searchTerm = null)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();

        string sql = @"
            SELECT UserID, Username, Email
            FROM Users
            WHERE (@searchTerm IS NULL OR Username LIKE @searchTerm OR Email LIKE @searchTerm)
            ORDER BY UserID";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@searchTerm", string.IsNullOrWhiteSpace(searchTerm) ? DBNull.Value : "%" + searchTerm + "%");

        await using var reader = await command.ExecuteReaderAsync();

        var results = new List<User>();

        while (await reader.ReadAsync())
        {
            results.Add(new User
            {
                UserID = reader.GetInt32("UserID"),
                Username = reader.GetString("Username"),
                Email = reader.GetString("Email")
            });
        }

        users = results;
    }
}
