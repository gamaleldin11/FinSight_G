using BackEnd.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace BackEnd.Context
{
    /// <summary>
    /// Design-time factory so EF tooling (`dotnet ef migrations add`, `database update`)
    /// can build the context without the ASP.NET DI graph (no ITenantService / HTTP context).
    /// The connection string is read from configuration / env vars / user-secrets.
    /// </summary>
    public class FinSightContextFactory : IDesignTimeDbContextFactory<FinSightContext>
    {
        public FinSightContext CreateDbContext(string[] args)
        {
            var config = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: true)
                .AddJsonFile("appsettings.Development.json", optional: true)
                .AddUserSecrets<FinSightContextFactory>(optional: true)
                .AddEnvironmentVariables()
                .Build();

            var conn = config.GetConnectionString("default");
            if (string.IsNullOrEmpty(conn))
            {
                // Placeholder — enough to scaffold a migration; `database update` needs a real value.
                conn = "Server=localhost;Database=FinSight;Trusted_Connection=True;TrustServerCertificate=True;";
            }

            var options = new DbContextOptionsBuilder<FinSightContext>()
                .UseSqlServer(conn)
                .Options;

            return new FinSightContext(options, new NullTenantService());
        }

        /// <summary>Design-time tenant: never enforce the company filter.</summary>
        private sealed class NullTenantService : ITenantService
        {
            public int? CompanyId => null;
            public bool EnforceTenant => false;
        }
    }
}
