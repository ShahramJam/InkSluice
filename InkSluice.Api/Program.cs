using InkSluice.Api.Data;
using InkSluice.Api.Data.Entities;
using InkSluice.Api.Features;

using InkSluice.Api.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Scalar.AspNetCore;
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
        }).AddRoles<IdentityRole<int>>().AddEntityFrameworkStores<InkSluiceDbContext>();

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

        if (builder.Environment.IsDevelopment())
        {
            builder.Services.AddAuthentication(DevAuthHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, DevAuthHandler>(DevAuthHandler.SchemeName, _ => { });
        }
        else
        {
            builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer();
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

        app.UseHttpsRedirection();
        app.UseCors("ClientPolicy");

        app.UseAuthentication();
        app.UseAuthorization();

        app.MapEndpoints();

        await app.RunAsync();
    }
}
