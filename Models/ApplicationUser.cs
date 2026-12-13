using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace Voting_app.Models
{
    public class ApplicationUser : IdentityUser<long>
    {
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;
        public DateOnly DateOfBirth { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string? ProfileImagePath { get; set; }
    }
}
