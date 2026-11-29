using InkSluice.Api.Data;
using InkSluice.Api.Data.Entities;
using InkSluice.Api.Features;
using InkSluice.Api.Features.Auth;
using InkSluice.Api.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using System;
using System.Text;
using System.Threading.Tasks;

namespace InkSluice.Api;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddOpenApi();

        builder.Services.AddDbContext<InkSluiceDbContext>(options =>
            options.UseSqlServer(builder.Configuration.GetConnectionString("InkSluiceDb")));

        builder.Services.AddIdentityCore<ApplicationUser>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = 8;
        })
        .AddRoles<IdentityRole<int>>()
        .AddEntityFrameworkStores<InkSluiceDbContext>();

        builder.Services.AddScoped<JwtTokenService>();

        builder.Services.AddCors(options =>
        {
            options.AddPolicy("ClientPolicy", policy =>
            {
                var clientUrl = builder.Configuration["ClientUrl"] ?? "https://localhost:7001";
                policy.WithOrigins(clientUrl)
                      .AllowAnyHeader()
                      .AllowAnyMethod();
            });
        });

        builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
        builder.Services.AddProblemDetails();

        var useDevAuth = builder.Environment.IsDevelopment()
                         && builder.Configuration.GetValue<bool>("UseDevAuth");

        if (useDevAuth)
        {
            builder.Services.AddAuthentication(DevAuthHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, DevAuthHandler>(DevAuthHandler.SchemeName, _ => { });
        }
        else
        {
            var secretKey = builder.Configuration["Jwt:SecretKey"]
                ?? throw new InvalidOperationException("Jwt:SecretKey is missing from configuration.");

            builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "InkSluice.Api",
                        ValidAudience = builder.Configuration["Jwt:Audience"] ?? "InkSluice.Client",
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey))
                    };
                });
        }

        builder.Services.AddAuthorizationBuilder()
            .AddPolicy("CreatorPolicy", policy => policy.RequireRole("Creator"))
            .AddPolicy("ReaderPolicy", policy => policy.RequireAuthenticatedUser());

        builder.Services.AddEndpoints(typeof(Program).Assembly);

        var app = builder.Build();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.MapScalarApiReference();
            await DbInitializer.SeedAsync(app.Services);
        }

        app.UseExceptionHandler();

        app.UseHttpsRedirection();
        app.UseCors("ClientPolicy");

        app.UseAuthentication();
        app.UseAuthorization();

        app.MapEndpoints();

        await app.RunAsync();
    }
}
