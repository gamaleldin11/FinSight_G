using System.Security.Claims;

namespace BackEnd.Services
{
    /// <summary>
    /// Resolves the current company from the authenticated user's JWT claims.
    /// Registered as scoped and injected into <c>FinSightContext</c>.
    /// </summary>
    public class TenantService : ITenantService
    {
        public const string CompanyClaim = "CompanyId";

        public int? CompanyId { get; }
        public bool EnforceTenant { get; }

        public TenantService(IHttpContextAccessor accessor)
        {
            var user = accessor.HttpContext?.User;

            // No authenticated HTTP user → background job / webhook agent / startup: run unfiltered.
            if (user?.Identity?.IsAuthenticated != true)
            {
                EnforceTenant = false;
                CompanyId = null;
                return;
            }

            // Admins manage every tenant → do not enforce the company filter.
            if (user.IsInRole("Admin"))
            {
                EnforceTenant = false;
                CompanyId = null;
                return;
            }

            EnforceTenant = true;
            var raw = user.FindFirstValue(CompanyClaim);
            if (int.TryParse(raw, out var companyId))
            {
                CompanyId = companyId;
            }
            else
            {
                // Authenticated but not attached to a company (e.g. an accountant awaiting
                // assignment). Use a sentinel that matches no real company (identity ids start at 1)
                // so tenant-scoped queries return nothing until they are assigned.
                CompanyId = 0;
            }
        }
    }
}
