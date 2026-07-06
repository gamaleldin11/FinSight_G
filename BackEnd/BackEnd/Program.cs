using BackEnd.Services.Scenarios;
using BackEnd.Configurations;
using BackEnd.Context;
using BackEnd.DTOs.Commands;
using BackEnd.Infrastructure;
using BackEnd.Infrastructure.Security;
using BackEnd.Infrastructure.Forecasting;
using BackEnd.Models;
using BackEnd.Profilers;
using BackEnd.Repositories;
using BackEnd.Services;
using BackEnd.Hubs;
using Hangfire;
using Hangfire.SqlServer;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace BackEnd
{
    public class Program
    {
        static async Task SeedRolesAsync(WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            foreach (var role in new[] { "Admin", "Owner", "Accountant" })
            {
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        static async Task SeedTestUserAsync(WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var serviceProvider = scope.ServiceProvider;
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var context = serviceProvider.GetRequiredService<FinSightContext>();

            const string testUserName = "testuser";
            const string testEmail = "testuser@example.com";
            const string testPassword = "Test123!";

            var existingUser = await userManager.FindByNameAsync(testUserName);
            if (existingUser != null)
            {
                return;
            }

            var company = new Company
            {
                Name = "Test User Company",
                Industry = "General",
                EmployeeCount = 1,
                Description = "Default test company",
                CashBalance = 10000,
                CashThreshold = 3000,
                CreatedBy = testUserName,
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            await context.Companies.AddAsync(company);
            await context.SaveChangesAsync();

            var user = new ApplicationUser
            {
                FullName = "Test User",
                UserName = testUserName,
                Email = testEmail,
                CompanyId = company.CompanyId,
                CreatedBy = testUserName,
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            var result = await userManager.CreateAsync(user, testPassword);
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(user, "Owner");
            }
        }

        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Swagger
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            // Controllers
            builder.Services.AddControllers().AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
            });

            // DB
            builder.Services.AddDbContext<FinSightContext>(opt =>
                opt.UseSqlServer(builder.Configuration.GetConnectionString("default")));

            builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
                {
                    // Block a second account from registering with an email already in use
                    // (the cause of the duplicate ge.hazem@gmail.com accounts across companies).
                    options.User.RequireUniqueEmail = true;
                })
                .AddEntityFrameworkStores<FinSightContext>();

            // Multi-tenancy — resolve the current company per request for the DbContext query filters.
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<ITenantService, TenantService>();

            // AutoMapper
            builder.Services.AddAutoMapper(x => x.AddProfile(new DomainProfile()));

            // JWT
            var jwtSettings = builder.Configuration.GetSection("JwtSettings");
            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.SaveToken = true;
                options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtSettings["Issuer"],

                    ValidateAudience = true,
                    ValidAudience = jwtSettings["Audience"],

                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,

                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(jwtSettings["SecretKey"]!))
                };

                // Also accept the JWT from the HTTP-only cookie named "jwt"
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        // Prefer the Authorization header; fall back to the cookie
                        if (string.IsNullOrEmpty(context.Token))
                        {
                            context.Token = context.Request.Cookies["jwt"];
                        }
                        return Task.CompletedTask;
                    }
                };
            });

            // CORS — explicit allowlist from config (Cors:AllowedOrigins), credentials enabled.
            var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                                 ?? new[] { "http://localhost:4200" };
            builder.Services.AddCors(options =>
                options.AddPolicy("AllUsers", policy =>
                    policy.WithOrigins(allowedOrigins)
                          .AllowAnyMethod()
                          .AllowAnyHeader()
                          .AllowCredentials()));

            builder.Services.AddSignalR();

            // Config sections
            builder.Services.Configure<LLMSettings>(builder.Configuration.GetSection("LLMSettings"));
            builder.Services.Configure<ForecastingSettings>(builder.Configuration.GetSection("ForecastingSettings"));

            // Hangfire (requires SQL Server; skipped under the "Testing" environment so
            // integration tests can boot the app without a database).
            var enableHangfire = !builder.Environment.IsEnvironment("Testing");
            if (enableHangfire)
            {
                builder.Services.AddHangfire(configuration => configuration
                    .UseSimpleAssemblyNameTypeSerializer()
                    .UseRecommendedSerializerSettings()
                    .UseColouredConsoleLogProvider()
                    .UseSqlServerStorage(builder.Configuration.GetConnectionString("default"),
                        new SqlServerStorageOptions
                        {
                            CommandBatchMaxTimeout = TimeSpan.FromMinutes(5),
                            SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
                            QueuePollInterval = TimeSpan.Zero,
                            UseRecommendedIsolationLevel = true,
                            DisableGlobalLocks = true
                        }));

                builder.Services.AddHangfireServer();
            }

            builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
            builder.Services.AddScoped<IEmailService, EmailService>();

            // HTTP clients — production (unchanged) + scenario (new, registered side by side)
            builder.Services.AddHttpClient<ILLMService, AnthropicClaudeService>();
            builder.Services.AddHttpClient<IForecastingService, NixtlaTimeGptClient>();
            builder.Services.AddHttpClient<ILangFlowOrchestratorClient, LangFlowOrchestratorClient>();
            builder.Services.AddHttpClient<IScenarioLangFlowOrchestratorClient, ScenarioLangFlowOrchestratorClient>();

            // App services
            builder.Services.AddScoped<ITokenService, TokenService>();
            builder.Services.AddScoped<IGoogleAuthService, GoogleAuthService>();

            builder.Services.AddScoped<ICsvParserService<InvoiceCsvRecord>, InvoiceCsvParser>();
            builder.Services.AddScoped<ICsvParserService<BankStatementRecord>, BankStatementCsvParser>();

            builder.Services.AddScoped<IInvoiceService, InvoiceService>();
            builder.Services.AddScoped<ITransactionService, TransactionService>();
            builder.Services.AddScoped<ITransactionCategorizer, TransactionCategorizer>();
            builder.Services.AddScoped<IAggregationHelper, AggregationHelper>();

            builder.Services.AddScoped<ForecastingJob>();
            builder.Services.AddScoped<DatabaseSeeder>();
            builder.Services.AddScoped<IChatService, ChatService>();

            // Repository layer & Unit of Work
            builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
            builder.Services.AddScoped<IForecastRepository, ForecastRepository>();
            builder.Services.AddScoped<IAlertRepository, AlertRepository>();
            builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

            // Scenario Simulator services
            builder.Services.AddScoped<IScenarioTransactionGenerator, ScenarioTransactionGenerator>();
            builder.Services.AddScoped<IScenarioForecastService, ScenarioForecastService>();
            // IScenarioLangFlowOrchestratorClient is already registered above as an HttpClient

            // Health Checks
            builder.Services.AddCustomHealthChecks(builder.Configuration);
            builder.Services.AddScoped<IAdminDashboardService, AdminDashboardService>();

            // Global exception handling → logged server-side, generic ProblemDetails to clients.
            builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
            builder.Services.AddProblemDetails();

            var app = builder.Build();

            // Startup DB work is skipped under the "Testing" environment (integration tests boot
            // the app without a real database).
            if (!app.Environment.IsEnvironment("Testing"))
            {
                // Apply migrations BEFORE any seeding runs. This creates the database on a
                // fresh machine and brings an existing one up to the current schema, so the
                // role/user seeding below never hits a missing-table/column error.
                using (var scope = app.Services.CreateScope())
                {
                    var db = scope.ServiceProvider.GetRequiredService<FinSightContext>();
                    db.Database.Migrate();
                }

                // Seed roles
                await SeedRolesAsync(app);

                // Test user (testuser/Test123!) is a demo backdoor — never seed it in production.
                if (app.Environment.IsDevelopment())
                    await SeedTestUserAsync(app);

                // Seed DB
                using (var scope = app.Services.CreateScope())
                {
                    var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
                    await seeder.SeedAsync();
                }
            }

            // Global exception handler — must be early in the pipeline.
            app.UseExceptionHandler();

            // Swagger — Development only (do not expose the API surface in production).
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();
            app.UseCors("AllUsers");

            app.UseAuthentication();   // IMPORTANT
            app.UseAuthorization();

            app.MapHub<FinSightHub>("/hubs/finsight");
            app.MapControllers();

            // Hangfire dashboard — Admin-only outside Development.
            if (enableHangfire)
            {
                app.UseHangfireDashboard("/hangfire", new DashboardOptions
                {
                    Authorization = new[] { new HangfireAdminAuthorizationFilter(app.Environment.IsDevelopment()) }
                });
            }

            // Lightweight liveness probe for container orchestration (Docker/Compose healthcheck).
            // Runs NO dependency checks — reports 200 as long as the process is up and serving,
            // so the container isn't marked unhealthy just because an external API (Groq/Nixtla/
            // LangFlow) is unreachable. Use /api/health for the full readiness/dependency report.
            app.MapHealthChecks("/health/live", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
            {
                Predicate = _ => false
            });

            app.MapHealthChecks("/api/health", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
            {
                ResponseWriter = async (context, report) =>
                {
                    context.Response.ContentType = "application/json";
                    var response = new
                    {
                        Status = report.Status.ToString(),
                        Checks = report.Entries.Select(e => new
                        {
                            Component = e.Key,
                            Status = e.Value.Status.ToString(),
                            Description = e.Value.Description
                        })
                    };
                    await context.Response.WriteAsJsonAsync(response);
                }
            });

            // Schedule recurring forecasting job
            if (enableHangfire)
            {
                using var scope = app.Services.CreateScope();
                var recurringJobManager = scope.ServiceProvider.GetRequiredService<IRecurringJobManager>();
                recurringJobManager.AddOrUpdate<ForecastingJob>(
                    "nightly-forecasting-job",
                    job => job.ExecuteAsync(null),
                    Cron.Daily);
            }

            app.Run();
        }
    }
}
