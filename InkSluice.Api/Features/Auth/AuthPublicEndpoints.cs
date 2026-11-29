using InkSluice.Api.Data;
using InkSluice.Api.Data.Entities;
using InkSluice.Shared.Auth;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace InkSluice.Api.Features.Auth;

public sealed class AuthPublicEndpoints : IEndpoint
{
    public string? AuthorizationPolicy => null;

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth")
            .WithTags("Authentication");

        group.MapPost("/register", Register);
        group.MapPost("/login", Login);
    }

    private static async Task<Results<Ok<AuthResponse>, BadRequest<string>, Conflict<string>>> Register(
        RegisterRequest request,
        UserManager<ApplicationUser> userManager,
        InkSluiceDbContext db,
        JwtTokenService tokenService,
        CancellationToken ct)
    {
        var normalizedDisplayName = request.DisplayName.Trim();
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var displayNameTaken = await db.Users
            .AsNoTracking()
            .AnyAsync(u => u.DisplayName == normalizedDisplayName, ct);

        if (displayNameTaken)
        {
            return TypedResults.Conflict("That display name is already taken.");
        }

        var user = new ApplicationUser
        {
            UserName = normalizedEmail,
            Email = normalizedEmail,
            DisplayName = normalizedDisplayName,
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            var errors = string.Join(" ", createResult.Errors.Select(e => e.Description));
            return TypedResults.BadRequest(errors);
        }

        await userManager.AddToRoleAsync(user, "Reader");

        var roles = await userManager.GetRolesAsync(user);
        var authResponse = tokenService.CreateToken(user, roles);

        return TypedResults.Ok(authResponse);
    }

    private static async Task<Results<Ok<AuthResponse>, UnauthorizedHttpResult>> Login(
        LoginRequest request,
        UserManager<ApplicationUser> userManager,
        JwtTokenService tokenService)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await userManager.FindByEmailAsync(normalizedEmail);

        if (user is null || !await userManager.CheckPasswordAsync(user, request.Password))
        {
            return TypedResults.Unauthorized();
        }

        var roles = await userManager.GetRolesAsync(user);
        var authResponse = tokenService.CreateToken(user, roles);

        return TypedResults.Ok(authResponse);
    }
}
