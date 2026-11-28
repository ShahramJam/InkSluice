using InkSluice.Api.Data;
using InkSluice.Api.Data.Entities;
using InkSluice.Shared.Comics;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;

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

        group.MapPost("/chapters", PublishChapter);
    }


    private static async Task<Results<Created<ChapterSummaryDto>, NotFound, Conflict<string>, BadRequest<string>>> PublishChapter(
        PublishChapterRequest request,
        InkSluiceDbContext db,
        CancellationToken ct)
    {
        if (request.Pages.Count == 0)
        {
            return TypedResults.BadRequest("At least one page is required.");
        }

        var comicExists = await db.Comics
            .AsNoTracking()
            .AnyAsync(c => c.Id == request.ComicId, ct);

        if (!comicExists)
        {
            return TypedResults.NotFound();
        }

        var duplicateChapter = await db.Chapters
            .AsNoTracking()
            .AnyAsync(ch => ch.ComicId == request.ComicId && ch.ChapterNumber == request.ChapterNumber, ct);

        if (duplicateChapter)
        {
            return TypedResults.Conflict($"Chapter {request.ChapterNumber} already exists for this comic.");
        }

        var chapter = new Chapter
        {
            Id = Guid.NewGuid(),
            ComicId = request.ComicId,
            ChapterNumber = request.ChapterNumber,
            Title = request.Title.Trim(),
            IsPublished = true,
            PublishedAt = DateTime.UtcNow,
            Pages = request.Pages
                .OrderBy(p => p.PageNumber)
                .Select(p => new Page
                {
                    Id = Guid.NewGuid(),
                    PageNumber = p.PageNumber,
                    RelativeImagePath = p.RelativeImagePath
                })
                .ToList()
        };

        db.Chapters.Add(chapter);
        await db.SaveChangesAsync(ct);

        var summary = new ChapterSummaryDto(
            chapter.Id,
            chapter.ChapterNumber,
            chapter.Title,
            chapter.Pages.Count,
            chapter.PublishedAt);

        return TypedResults.Created($"/api/creator/chapters/{chapter.Id}", summary);
    }
}
