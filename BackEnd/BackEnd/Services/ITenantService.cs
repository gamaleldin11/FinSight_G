namespace BackEnd.Services
{
    /// <summary>
    /// Resolves the tenant (company) for the current request so the DbContext can apply
    /// global query filters automatically. Isolation holds by default — callers no longer
    /// have to remember a manual <c>Where(x =&gt; x.CompanyId == ...)</c> on every query.
    /// </summary>
    public interface ITenantService
    {
        /// <summary>The current user's company id, or null when none applies (Admin / background / anonymous).</summary>
        int? CompanyId { get; }

        /// <summary>
        /// When false, the global query filters are bypassed (Admin users who manage all tenants,
        /// background jobs / webhook agents with no HTTP user, and startup). When true, queries are
        /// scoped to <see cref="CompanyId"/>.
        /// </summary>
        bool EnforceTenant { get; }
    }
}
