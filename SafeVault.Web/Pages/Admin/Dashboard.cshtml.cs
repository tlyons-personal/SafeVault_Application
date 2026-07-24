using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SafeVault.Web.Data;
using SafeVault.Web.Models;

namespace SafeVault.Web.Pages.Admin;

/// <summary>
/// Provides administrative dashboard data for privileged users.
/// Access is restricted to users in the Admin role. The dashboard summarizes
/// identity account totals, role membership counts, and recent directory users.
/// </summary>
[Authorize(Roles = "Admin")]
public class DashboardModel : PageModel
{
    private readonly SafeVaultContext _context;

    public DashboardModel(SafeVaultContext context)
    {
        _context = context;
    }

    public int TotalIdentityUsers { get; private set; }
    public int TotalDirectoryUsers { get; private set; }
    public int TotalAdmins { get; private set; }
    public int TotalAnalysts { get; private set; }
    public int TotalStandardUsers { get; private set; }

    public IList<User> RecentDirectoryUsers { get; private set; } = new List<User>();

    /// <summary>
    /// Handles the dashboard GET request and loads summary metrics for display.
    /// Queries both Identity tables and application user records to build the dashboard view model.
    /// </summary>
    /// <returns></returns>
    public async Task OnGetAsync()
    {
        TotalIdentityUsers = await _context.Set<ApplicationUser>().CountAsync();
        TotalDirectoryUsers = await _context.DirectoryUsers.CountAsync();

        var roleCounts = await (
            from userRole in _context.UserRoles
            join role in _context.Roles on userRole.RoleId equals role.Id
            where role.Name == "Admin" || role.Name == "Analyst" || role.Name == "User"
            group userRole by role.Name into grouped
            select new
            {
                RoleName = grouped.Key,
                Count = grouped.Select(x => x.UserId).Distinct().Count()
            }
        ).ToListAsync();

        TotalAdmins = roleCounts.FirstOrDefault(x => x.RoleName == "Admin")?.Count ?? 0;
        TotalAnalysts = roleCounts.FirstOrDefault(x => x.RoleName == "Analyst")?.Count ?? 0;
        TotalStandardUsers = roleCounts.FirstOrDefault(x => x.RoleName == "User")?.Count ?? 0;

        RecentDirectoryUsers = await _context.DirectoryUsers
            .AsNoTracking()
            .OrderByDescending(x => x.UserID)
            .Take(8)
            .ToListAsync();
    }
}