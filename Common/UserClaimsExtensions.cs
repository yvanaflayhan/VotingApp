using System.Security.Claims;

namespace Voting_app.Common
{
    public static class UserClaimsExtensions //to know who is logged in
    {
        public static long? GetUserId(this ClaimsPrincipal user) =>
            long.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

        public static bool IsAdmin(this ClaimsPrincipal user) => user.IsInRole(Roles.Admin);
    }
}
