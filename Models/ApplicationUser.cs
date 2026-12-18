using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace TuneCartASP.Models;

public class ApplicationUser : IdentityUser
{
    public bool MustChangePassword { get; set; } = false;

    [MaxLength(256)]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(64)]
    public string RoleType { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}