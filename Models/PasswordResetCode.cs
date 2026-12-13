using Microsoft.EntityFrameworkCore;

namespace Voting_app.Models
{
    // One row per user: a new code replaces the old one
    [Index(nameof(UserId), IsUnique = true)]
    public class PasswordResetCode
    {
        public int Id { get; set; }
        public long UserId { get; set; }
        public string CodeHash { get; set; } = "";   // never the real code
        public DateTime ExpiresAt { get; set; }
        public int Attempts { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}