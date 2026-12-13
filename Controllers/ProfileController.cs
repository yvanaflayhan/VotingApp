using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Voting_app.Models;

namespace Voting_app.Controllers
{
    [Authorize]
    public class ProfileController : BaseController
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public ProfileController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager
        )
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            return user == null ? Challenge() : View(BuildPage(user));
        }

        // Form 1: name, username, email, date of birth
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateInfo([Bind(Prefix = "Info")] ProfileInfoInput info)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Challenge();

            if (info.DateOfBirth is { } dob && dob > DateOnly.FromDateTime(DateTime.UtcNow))
                ModelState.AddModelError(
                    "Info.DateOfBirth",
                    "The date of birth cannot be in the future."
                );

            if (!ModelState.IsValid)
                return View("Index", BuildPage(user, info));

            user.FullName = info.FullName.Trim();
            user.UserName = info.Username.Trim();
            user.Email = info.Email.Trim();
            user.DateOfBirth = info.DateOfBirth!.Value;

            // Identity checks that the username and the email are not used by somebody else
            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return View("Index", BuildPage(user, info));
            }

            // The name shown in the navbar comes from the cookie, so we renew it
            await _signInManager.RefreshSignInAsync(user);

            TempData["Success"] = "Your information was saved.";
            return RedirectToAction(nameof(Index));
        }

        // Form 2: change the password (the old one is required)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(
            [Bind(Prefix = "Password")] ChangePasswordInput input
        )
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Challenge();

            if (!ModelState.IsValid)
                return View("Index", BuildPage(user));

            var result = await _userManager.ChangePasswordAsync(
                user,
                input.CurrentPassword,
                input.NewPassword
            );
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    // A wrong old password goes under its own field, the other rules under the new password
                    var field =
                        error.Code == "PasswordMismatch"
                            ? "Password.CurrentPassword"
                            : "Password.NewPassword";
                    ModelState.AddModelError(field, error.Description);
                }
                return View("Index", BuildPage(user));
            }

            // The password changed, so Identity renewed the security stamp: keep this person signed in
            await _signInManager.RefreshSignInAsync(user);

            TempData["Success"] = "Your password was changed.";
            return RedirectToAction(nameof(Index));
        }

        private ProfilePageViewModel BuildPage(
            ApplicationUser user,
            ProfileInfoInput? typed = null
        ) =>
            new()
            {
                // After an error, the form keeps what the person typed
                Info =
                    typed
                    ?? new ProfileInfoInput
                    {
                        FullName = user.FullName,
                        Username = user.UserName ?? "",
                        Email = user.Email ?? "",
                        DateOfBirth = user.DateOfBirth,
                    },
                DisplayName = string.IsNullOrWhiteSpace(user.FullName)
                    ? user.UserName ?? ""
                    : user.FullName,
                Role = IsAdmin ? "Admin" : "User",
                CreatedAt = user.CreatedAt,
            };
    }
}
