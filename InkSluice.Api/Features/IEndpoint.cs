using Microsoft.AspNetCore.Routing;

namespace InkSluice.Api.Features;

public interface IEndpoint
{
    // Secure by default: all endpoints require CreatorPolicy unless overridden.
    // Public endpoints must explicitly return null; Reader endpoints return "ReaderPolicy".
    string? AuthorizationPolicy => "CreatorPolicy";

    void MapEndpoint(IEndpointRouteBuilder app);
}
