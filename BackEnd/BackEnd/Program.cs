
using BackEnd.Context;
using BackEnd.Models;
using BackEnd.Profilers;
using BackEnd.Services;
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
            var roleManager = scope.ServiceProvider
                .GetRequiredService<RoleManager<IdentityRole>>();

            foreach (var role in new[] { "Admin","Owner", "Accountant" })
            {
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));
            }
        }
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            //swagger
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();
            // Add services to the container.

            builder.Services.AddControllers();
            builder.Services.AddOpenApi();
            //DB
            builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
               .AddEntityFrameworkStores<FinSightContext>();
            builder.Services.AddDbContext<FinSightContext>(opt => opt.UseSqlServer(builder.Configuration.GetConnectionString("default")));
            //automapper
            builder.Services.AddAutoMapper(x => x.AddProfile(new DomainProfile()));

            //JWT
            var jwtSettings = builder.Configuration.GetSection("JwtSettings");
            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;//use Bearer as defualt instead of cookies
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;//if there is no authenication use the jwt default ==> return unatherized
                options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
            }).AddJwtBearer(option => { //this to make the user verified
                option.SaveToken = true;
                option.RequireHttpsMetadata = false;
                option.TokenValidationParameters = new TokenValidationParameters()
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
            });


            //Cors
            builder.Services.AddCors(options => options.AddPolicy("AllUsers", opt => opt.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

            //scopes
            builder.Services.AddScoped<ITokenService, TokenService>();
            var app = builder.Build();
            //roles seeding
            SeedRolesAsync(app).Wait();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
                //app.MapOpenApi();
            }

            app.UseHttpsRedirection();
            app.UseCors("AllUsers");

            app.UseAuthorization();


            app.MapControllers();

            app.Run();
        }
    }
}
