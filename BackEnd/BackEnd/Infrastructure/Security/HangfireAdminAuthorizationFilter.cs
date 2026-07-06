using Hangfire.Dashboard;

namespace BackEnd.Infrastructure.Security
{
    /// <summary>
    /// Restricts the Hangfire dashboard. In Development it is open for convenience; otherwise it
    /// requires an authenticated user in the Admin role (resolved from the JWT cookie/bearer once
    /// the auth middleware has run).
    /// </summary>
    public sealed class HangfireAdminAuthorizationFilter : IDashboardAuthorizationFilter
    {
        private readonly bool _allowAll;

        public HangfireAdminAuthorizationFilter(bool allowAll)
        {
            _allowAll = allowAll;
        }

        public bool Authorize(DashboardContext context)
        {
            if (_allowAll) return true;
            var user = context.GetHttpContext().User;
            return user?.Identity?.IsAuthenticated == true && user.IsInRole("Admin");
        }
    }
}
