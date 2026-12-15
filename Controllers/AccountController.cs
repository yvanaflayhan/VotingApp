using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Voting_app.Common;
using Voting_app.Models;
using Voting_app.Services;

namespace Voting_app.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IPasswordResetService _reset;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IPasswordResetService reset
        )
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _reset = reset;
        }

        #region Public actions

        [HttpGet]
        public IActionResult Register() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = new ApplicationUser
            {
                UserName = model.Username,
                Email = model.Email.Trim(),
                FullName = model.FullName,
                DateOfBirth = model.DateOfBirth,
            };

            var result = await _userManager.CreateAsync(user, model.Password);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return View(model);
            }

            // A public form only ever creates normal users
            await _userManager.AddToRoleAsync(user, Roles.User);
            await _signInManager.SignInAsync(user, isPersistent: false);
            return RedirectToAction("Index", "Dashboard");
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            if (!ModelState.IsValid)
            {
                ViewData["ReturnUrl"] = returnUrl;
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(
                model.Username,
                model.Password,
                model.RememberMe,
                lockoutOnFailure: false
            );

            if (result.Succeeded)
            {
                // The page they wanted before the login, if it is on our site
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return LocalRedirect(returnUrl);

                return RedirectToAction("Index", "Dashboard");
            }

            // The same message for a wrong username or a wrong password
            ModelState.AddModelError(string.Empty, "Wrong username or password.");
            ViewData["ReturnUrl"] = returnUrl;
            model.Password = string.Empty;
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        // The three steps of "Forgot password" (called by the card with fetch)
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotSend(string email) =>
            Json(await _reset.SendCodeAsync(email));

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotVerify(string email, string code) =>
            Json(await _reset.VerifyCodeAsync(email, code));

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotReset(
            string email,
            string token,
            string newPassword
        ) => Json(await _reset.ResetPasswordAsync(email, token, newPassword));

        public IActionResult AccessDenied() => View();

        #endregion
    }
}
