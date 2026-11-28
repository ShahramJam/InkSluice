using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using System.Security.Claims;

namespace InkSluice.Api.Features.Comics;

public sealed class ComicCreatorEndpoints : IEndpoint
{
    // Inherits AuthorizationPolicy => "CreatorPolicy" automatically
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/creator/comics")
            .WithTags("Creator Comics");

        group.MapGet("/whoami", (ClaimsPrincipal user) =>
            TypedResults.Ok(new
            {
                UserId = user.FindFirstValue(ClaimTypes.NameIdentifier),
                Name = user.Identity?.Name,
                IsCreator = user.IsInRole("Creator")
            }));
    }
}
