using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Threading.Tasks;

namespace InkSluice.Api.Infrastructure;

public sealed class DevAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "DevAuth";
    public const int DevCreatorId = 1;

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {

        if (Request.Headers.ContainsKey("X-Dev-Anonymous"))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var claims = new[]
            {
            new Claim(ClaimTypes.NameIdentifier, DevCreatorId.ToString()),
            new Claim("sub", DevCreatorId.ToString()),
            new Claim(ClaimTypes.Name, "InkSluice Creator"),
            new Claim(ClaimTypes.Email, "creator@inksluice.local"),
            new Claim(ClaimTypes.Role, "Creator"),
            new Claim(ClaimTypes.Role, "Reader")
        };

        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
