using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace HRAEducationPortal.Models;

public sealed class AppUser : IdentityUser<Guid>
{
    [Required]
    [MaxLength(120)]
    public string FullName { get; set; } = string.Empty;


}
