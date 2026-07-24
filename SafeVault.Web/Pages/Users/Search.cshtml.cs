using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Configuration;
using MySqlConnector;
using SafeVault.Web.Models;

namespace SafeVault.Web.Pages.Users;

/// <summary>
/// Handles user search operations for the Users/Search page.
/// Requires authentication and queries the Users table by partial username or email match.
/// </summary>
[Authorize(Roles = "Admin,Analyst,User")]
public class SearchModel : PageModel
{
    private readonly string _connectionString;

    public SearchModel(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("SafeVaultDB")
            ?? throw new InvalidOperationException("Connection string 'SafeVaultDB' was not found.");
    }
    
    public string? searchTerm { get; set; }

    public IList<User> users { get; private set; } = new List<User>();

    /// <summary>
    /// Processes a GET request and loads users that match the provided search term.
    /// </summary>
    /// <param name="searchTerm">
    /// The partial username or email text to search for.
    /// </param>
    public async Task OnGetAsync(string? searchTerm)
    {
        this.searchTerm = searchTerm;

        if (searchTerm?.Length > 100)
        {
            users = new List<User>();
            return;
        }

        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            users = new List<User>();
            return;
        }

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();

        var sql = @"
            SELECT UserID, Username, Email
            FROM Users
            WHERE Username LIKE @searchTerm
               OR Email LIKE @searchTerm";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@searchTerm", "%" + searchTerm + "%");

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
