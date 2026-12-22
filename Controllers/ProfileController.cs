using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Voting_app.Common;
using Voting_app.Data;
using Voting_app.Models;
using Voting_app.Services;

namespace Voting_app.Controllers
{
    [Authorize]
    public class ProfileController : BaseController
    {
        private const string AvatarFolder = "avatars";

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ApplicationDbContext _db;
        private readonly IImageService _images;
        private readonly IPasswordLogService _passwordLog;

        public ProfileController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ApplicationDbContext db,
            IImageService images,
            IPasswordLogService passwordLog
        )
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _db = db;
            _images = images;
            _passwordLog = passwordLog;
        }

        // My profile
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            return user == null ? Challenge() : View(await BuildPageAsync(user));
        }

        // The profile of another user: admins only, read only
        [Authorize(Roles = Roles.Admin)]
        public async Task<IActionResult> Details(long id)
        {
            var user = await _userManager.FindByIdAsync(id.ToString());
            return user == null ? NotFound() : View(await BuildPageAsync(user));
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
                return View("Index", await BuildPageAsync(user, info));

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
                return View("Index", await BuildPageAsync(user, info));
            }

            // The name in the navbar comes from the cookie, so we renew it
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
                return View("Index", await BuildPageAsync(user));

            var result = await _userManager.ChangePasswordAsync(
                user,
                input.CurrentPassword,
                input.NewPassword
            );
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    var field =
                        error.Code == "PasswordMismatch"
                            ? "Password.CurrentPassword"
                            : "Password.NewPassword";
                    ModelState.AddModelError(field, error.Description);
                }
                return View("Index", await BuildPageAsync(user));
            }

            await _passwordLog.LogAsync(user.Id, "Profile");

            await _signInManager.RefreshSignInAsync(user);

            TempData["Success"] = "Your password was changed.";
            return RedirectToAction(nameof(Index));
        }

        // The profile photo
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(3_000_000)]
        public async Task<IActionResult> UploadPhoto(IFormFile? photo)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Challenge();

            if (photo == null || photo.Length == 0)
            {
                TempData["Error"] = "Choose a photo first.";
                return RedirectToAction(nameof(Index));
            }

            var problem = await _images.ValidateAsync(photo);
            if (problem != null)
            {
                TempData["Error"] = problem;
                return RedirectToAction(nameof(Index));
            }

            var oldPath = user.ProfileImagePath;
            var newPath = await _images.SaveAsync(photo, AvatarFolder);
            user.ProfileImagePath = newPath;

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                _images.Delete(newPath); // no orphan file
                TempData["Error"] = "The photo could not be saved.";
                return RedirectToAction(nameof(Index));
            }

            _images.Delete(oldPath); // deleted only after the save worked
            TempData["Success"] = "Your photo was updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemovePhoto()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Challenge();

            var oldPath = user.ProfileImagePath;
            user.ProfileImagePath = null;
            await _userManager.UpdateAsync(user);
            _images.Delete(oldPath);

            TempData["Success"] = "Your photo was removed.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<ProfilePageViewModel> BuildPageAsync(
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
                UserId = user.Id,
                DisplayName = string.IsNullOrWhiteSpace(user.FullName)
                    ? user.UserName ?? ""
                    : user.FullName,
                Role = await _userManager.IsInRoleAsync(user, Roles.Admin) ? "Admin" : "User",
                CreatedAt = user.CreatedAt,
                ProfileImagePath = user.ProfileImagePath,
                VotesCount = await _db.Votes.CountAsync(v =>
                    v.UserId == user.Id && v.Poll!.IsActive
                ),
                PollsCount = await _db.Polls.CountAsync(p => p.CreatorId == user.Id && p.IsActive),
            };
    }
}
