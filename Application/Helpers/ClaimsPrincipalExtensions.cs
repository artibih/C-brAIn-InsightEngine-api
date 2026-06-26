using System;
using System.Security.Claims;

namespace Cbrain.Application.Helpers
{
    public static class ClaimsPrincipalExtensions
    {
        /// <summary>
        /// Returns user id from token ("nameid").
        /// </summary>
        public static string GetUserId(this ClaimsPrincipal user)
        {
            var value =
                user.FindFirst(ClaimTypes.NameIdentifier)?.Value ??
                user.FindFirst("nameid")?.Value;

            if (string.IsNullOrEmpty(value))
                throw new InvalidOperationException("UserId claim (nameid) is missing from token.");

            return value;
        }

        /// <summary>
        /// Returns organization id from token ("groupsid") as int.
        /// </summary>
        public static int GetOrganizationId(this ClaimsPrincipal user)
        {
            var raw =
             user.FindFirst(ClaimTypes.GroupSid)?.Value ??
             user.FindFirst("groupid")?.Value;

            if (string.IsNullOrEmpty(raw))
                throw new InvalidOperationException("OrganizationId claim (groupsid) is missing from token.");

            if (!int.TryParse(raw, out var orgId))
                throw new InvalidOperationException($"Invalid OrganizationId claim value: '{raw}'.");

            return orgId;
        }
    }
}
