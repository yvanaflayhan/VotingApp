using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voting_app.Services;

namespace Voting_app.Controllers
{
    [Authorize] // guests go to the login page
    public class DashboardController : BaseController
    {
        private readonly IDashboardService _dashboard;

        public DashboardController(IDashboardService dashboard)
        {
            _dashboard = dashboard;
        }

        // One address, two pages: the role decides which one
        public async Task<IActionResult> Index()
        {
            var now = DateTime.UtcNow;

            if (IsAdmin)
                return View("Admin", await _dashboard.GetAdminAsync(now));

            // [Authorize] means this is never null, but the compiler can't know that
            if (CurrentUserId is not { } userId)
                return Challenge(); // sends the person to the login page

            return View("User", await _dashboard.GetUserAsync(userId, now));
        }
    }
}
