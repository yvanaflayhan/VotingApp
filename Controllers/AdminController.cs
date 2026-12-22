using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voting_app.Common;
using Voting_app.Models;
using Voting_app.Services;

namespace Voting_app.Controllers
{
    [Authorize(Roles = Roles.Admin)]
    public class AdminController : BaseController
    {
        private readonly IUserService _users;
        private readonly IPasswordLogService _passwordLog;

        public AdminController(IUserService users, IPasswordLogService passwordLog)
        {
            _users = users;
            _passwordLog = passwordLog;
        }

        #region Public actions

        // Only the empty page. The table fills itself with AJAX.
        public IActionResult Users() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> List([FromForm] DataTableRequest request) =>
            Json(await _users.GetListAsync(request, CurrentUserId));

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeRole(long userId, string role)
        {
            if (role != Roles.Admin && role != Roles.User)
                return BadRequest();

            return ToJson(await _users.ChangeRoleAsync(userId, role, CurrentUserId));
        }

        public IActionResult PasswordChanges() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PasswordChangesList([FromForm] DataTableRequest request) =>
            Json(await _passwordLog.GetListAsync(request));

        #endregion
    }
}
