using System.ComponentModel.DataAnnotations;
using System.Net;

namespace SafeVault.Web.Models;

public class User
{
    public int UserID { get; set; }

    [Required]
    [StringLength(100)]
    [RegularExpression(@"^[a-zA-Z0-9 _-]{1,100}$",
        ErrorMessage = "Only letters, numbers, spaces, underscores, and hyphens are allowed.")]
    public string? Username { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(100)]
    public string? Email { get; set; } = string.Empty;
}
