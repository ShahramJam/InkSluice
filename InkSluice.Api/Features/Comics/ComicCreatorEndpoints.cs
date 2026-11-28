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
using System.Threading;
using System.Threading.Tasks;

namespace InkSluice.Api.Features.Comics;

public sealed class ComicCreatorEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/creator/comics")
            .WithTags("Creator Comics");

        group.MapPost("/", CreateComic);
        group.MapPost("/chapters", PublishChapter);
    }

    private static async Task<Results<Created<ComicCardDto>, Conflict<string>, BadRequest<string>>> CreateComic(
        CreateComicRequest request,
        InkSluiceDbContext db,
        CancellationToken ct)
    {
        var normalizedSlug = request.Slug.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(normalizedSlug))
        {
            return TypedResults.BadRequest("Slug is required.");
        }

        var slugExists = await db.Comics
            .AsNoTracking()
            .AnyAsync(c => c.Slug == normalizedSlug, ct);

        if (slugExists)
        {
            return TypedResults.Conflict($"A comic with slug '{normalizedSlug}' already exists.");
        }

        if (request.IsFeatured)
        {
            await db.Comics
                .Where(c => c.IsFeatured)
                .ExecuteUpdateAsync(setters => setters.SetProperty(c => c.IsFeatured, false), ct);
        }

        var now = DateTime.UtcNow;
        var comic = new Comic
        {
            Id = Guid.NewGuid(),
            Title = request.Title.Trim(),
            Subtitle = request.Subtitle.Trim(),
            Slug = normalizedSlug,
            Synopsis = request.Synopsis.Trim(),
            SeriesName = string.IsNullOrWhiteSpace(request.SeriesName) ? null : request.SeriesName.Trim(),
            BookNumber = string.IsNullOrWhiteSpace(request.SeriesName) ? null : request.BookNumber,
            IsFeatured = request.IsFeatured,
            IsPublished = true,
            Genres = request.Genres.Distinct().ToList(),
            BannerRelativePath = request.BannerRelativePath,
            CoverRelativePath = request.CoverRelativePath,
            ThumbnailRelativePath = request.ThumbnailRelativePath,
            CreatedAt = now,
            PublishedAt = now
        };

        db.Comics.Add(comic);
        await db.SaveChangesAsync(ct);

        var card = new ComicCardDto(
            comic.Id,
            comic.Title,
            comic.Subtitle,
            comic.Slug,
            comic.Synopsis,
            comic.SeriesName,
            comic.BookNumber,
            comic.IsFeatured,
            comic.Genres,
            comic.BannerRelativePath,
            comic.CoverRelativePath,
            comic.ThumbnailRelativePath,
            0,
            0,
            comic.PublishedAt);

        return TypedResults.Created($"/api/comics/{comic.Slug}", card);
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
