using System.ComponentModel.DataAnnotations;

namespace Voting_app.Models
{
    // The form "My information"
    public class ProfileInfoInput
    {
        [Required, StringLength(100)]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = string.Empty;

        [Required, StringLength(50)]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required.")]
        [StringLength(100)]
        [RegularExpression(
            @"^[^@\s]+@[^@\s]+\.[^@\s]{2,}$",
            ErrorMessage = "Enter a valid email, like name@gmail.com."
        )]
        public string Email { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Date of birth")]
        public DateOnly? DateOfBirth { get; set; }
    }

    // The form "Change password"
    public class ChangePasswordInput
    {
        [Required, DataType(DataType.Password)]
        [Display(Name = "Current password")]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        [Display(Name = "New password")]
        public string NewPassword { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        [Compare(nameof(NewPassword), ErrorMessage = "The two passwords are not the same.")]
        [Display(Name = "Confirm new password")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    // The whole page: the two forms and the info shown at the top
    public class ProfilePageViewModel
    {
        public ProfileInfoInput Info { get; set; } = new();
        public ChangePasswordInput Password { get; set; } = new();

        public string DisplayName { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }

        public long UserId { get; set; }
        public string? ProfileImagePath { get; set; }
        public int VotesCount { get; set; }
        public int PollsCount { get; set; }
    }
}
