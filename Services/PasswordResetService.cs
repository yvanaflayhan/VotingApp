using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Voting_app.Data;
using Voting_app.Models;

namespace Voting_app.Services
{
    public class ResetResult
    {
        public bool Success { get; init; }
        public string Message { get; init; } = "";
        public string? Token { get; init; }
    }

    public interface IPasswordResetService
    {
        Task<ResetResult> SendCodeAsync(string email);
        Task<ResetResult> VerifyCodeAsync(string email, string code);
        Task<ResetResult> ResetPasswordAsync(string email, string token, string newPassword);
    }

    public class PasswordResetService : IPasswordResetService
    {
        private const int CodeMinutes = 10;
        private const int MaxAttempts = 5;
        private const int ResendSeconds = 60;
        private const string BadCode = "That code is not correct or has expired.";

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _db;
        private readonly IEmailService _email;
        private readonly ILogger<PasswordResetService> _log;

        public PasswordResetService(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext db,
            IEmailService email,
            ILogger<PasswordResetService> log
        )
        {
            _userManager = userManager;
            _db = db;
            _email = email;
            _log = log;
        }

        private static ResetResult Fail(string message) =>
            new() { Success = false, Message = message };

        // Step 1: send the code. The answer is the same whether the email exists or not.
        public async Task<ResetResult> SendCodeAsync(string email)
        {
            email = (email ?? "").Trim();
            if (!email.Contains('@'))
                return Fail("Enter a valid email.");

            var answer = new ResetResult
            {
                Success = true,
                Message = $"We sent an email to {email}. Check your inbox and your spam folder.",
            };

            try
            {
                var user = await _userManager.FindByEmailAsync(email);

                if (user == null)
                {
                    await _email.SendAsync(
                        email,
                        "VotingApp: no account with this email",
                        EmailTemplates.NoAccount()
                    );
                    _log.LogInformation("RESET: 'no account' email sent to {Email}", email);
                    return answer;
                }

                var now = DateTime.UtcNow;
                var row = await _db.PasswordResetCodes.FirstOrDefaultAsync(r =>
                    r.UserId == user.Id
                );

                // Asked again within a minute: do not send a second code
                if (row != null && row.CreatedAt > now.AddSeconds(-ResendSeconds))
                {
                    _log.LogWarning(
                        "RESET: skipped, last code was less than {S}s ago",
                        ResendSeconds
                    );
                    return answer;
                }

                var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

                if (row == null)
                {
                    row = new PasswordResetCode { UserId = user.Id };
                    _db.PasswordResetCodes.Add(row);
                }
                row.CodeHash = _userManager.PasswordHasher.HashPassword(user, code);
                row.ExpiresAt = now.AddMinutes(CodeMinutes);
                row.Attempts = 0;
                row.CreatedAt = now;
                await _db.SaveChangesAsync();

                await _email.SendAsync(
                    user.Email!,
                    $"{code} is your VotingApp code",
                    EmailTemplates.ResetCode(user.UserName ?? "", code, CodeMinutes)
                );

                _log.LogInformation("RESET: code email sent to {Email}", user.Email);
                return answer;
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "RESET: the email could not be sent");
                return Fail("We could not send the email. Check the email settings and try again.");
            }
        }

        // Step 2: check the code. On success, Identity gives a token for step 3.
        public async Task<ResetResult> VerifyCodeAsync(string email, string code)
        {
            var user = await _userManager.FindByEmailAsync((email ?? "").Trim());
            if (user == null)
                return Fail(BadCode);

            var row = await _db.PasswordResetCodes.FirstOrDefaultAsync(r => r.UserId == user.Id);
            if (row == null || row.ExpiresAt < DateTime.UtcNow)
                return Fail(BadCode);

            if (row.Attempts >= MaxAttempts)
            {
                _db.PasswordResetCodes.Remove(row);
                await _db.SaveChangesAsync();
                return Fail("Too many wrong tries. Ask for a new code.");
            }

            var check = _userManager.PasswordHasher.VerifyHashedPassword(
                user,
                row.CodeHash,
                (code ?? "").Trim()
            );
            if (check == PasswordVerificationResult.Failed)
            {
                row.Attempts++;
                await _db.SaveChangesAsync();
                return Fail(BadCode);
            }

            // The code works only once
            _db.PasswordResetCodes.Remove(row);
            await _db.SaveChangesAsync();

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            return new ResetResult
            {
                Success = true,
                Message = "Code verified.",
                Token = token,
            };
        }

        // Step 3: the new password
        public async Task<ResetResult> ResetPasswordAsync(
            string email,
            string token,
            string newPassword
        )
        {
            var user = await _userManager.FindByEmailAsync((email ?? "").Trim());
            if (user == null || string.IsNullOrEmpty(token))
                return Fail("This request expired. Please start again.");

            var result = await _userManager.ResetPasswordAsync(user, token, newPassword ?? "");
            if (!result.Succeeded)
            {
                var message = result.Errors.Any(e => e.Code == "InvalidToken")
                    ? "This request expired. Please start again."
                    : string.Join(" ", result.Errors.Select(e => e.Description));
                return Fail(message);
            }

            try
            {
                await _email.SendAsync(
                    user.Email!,
                    "Your VotingApp password was changed",
                    EmailTemplates.PasswordChanged(user.UserName ?? "")
                );
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "The confirmation email could not be sent.");
            }

            return new ResetResult { Success = true, Message = "Your password was changed." };
        }
    }
}
