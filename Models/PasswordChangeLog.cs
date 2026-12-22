namespace Voting_app.Models
{
    public class PasswordChangeLog
    {
        public int Id { get; set; }
        public long UserId { get; set; }
        public ApplicationUser? User { get; set; }
        public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
        public string Source { get; set; } = "";   // "Profile" or "ForgotPassword"
    }

    // One row of the admin page
    public class PasswordChangeItem
    {
        public long UserId { get; set; }
        public string UserName { get; set; } = "";
        public string FullName { get; set; } = "";
        public string Email { get; set; } = "";
        public string? ProfileImagePath { get; set; }
        public string Source { get; set; } = "";
        public DateTime ChangedAt { get; set; }
    }
}