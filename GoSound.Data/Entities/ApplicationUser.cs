using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
namespace GoSound.Data.Entities;

public class ApplicationUser : IdentityUser
{
    [MaxLength(DataConstants.DisplayNameLength)] public string DisplayName { get; set; } = "";
}
