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
        // The admin sees the numbers. Users get an empty page for now.
        public async Task<IActionResult> Index()
        {
            if (!IsAdmin)
                return View("User");

            return View("Admin", await _dashboard.GetAdminAsync(DateTime.UtcNow));
        }
    }
}
