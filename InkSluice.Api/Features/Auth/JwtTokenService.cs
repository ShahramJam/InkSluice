using InkSluice.Api.Data.Entities;
using InkSluice.Shared.Auth;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;

namespace InkSluice.Api.Features.Auth;

public sealed class JwtTokenService(IConfiguration config)
{
    public AuthResponse CreateToken(ApplicationUser user, IList<string> roles)
    {
        var secretKey = config["Jwt:SecretKey"]
            ?? throw new InvalidOperationException("Jwt:SecretKey is missing from configuration.");
        var issuer = config["Jwt:Issuer"] ?? "InkSluice.Api";
        var audience = config["Jwt:Audience"] ?? "InkSluice.Client";
        var expiryDays = int.TryParse(config["Jwt:ExpiryDays"], out var d) ? d : 7;

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(ClaimTypes.Name, user.DisplayName),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expiresAt = DateTime.UtcNow.AddDays(expiryDays);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: creds);

        var encodedToken = new JwtSecurityTokenHandler().WriteToken(token);

        return new AuthResponse(
            encodedToken,
            expiresAt,
            user.Id,
            user.DisplayName,
            user.Email ?? string.Empty,
            [.. roles]);
    }
}
