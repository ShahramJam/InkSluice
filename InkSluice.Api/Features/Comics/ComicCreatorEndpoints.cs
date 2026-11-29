using Azure.Storage.Blobs;
using InkSluice.Api.Data;
using InkSluice.Api.Data.Entities;
using InkSluice.Shared.Comics;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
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

        group.MapGet("/", GetManageableComics);
        group.MapPost("/", CreateComic);
        group.MapPut("/{comicId:guid}", UpdateComic);
        group.MapDelete("/{comicId:guid}", DeleteComic);
        group.MapPost("/chapters", PublishChapter);
        group.MapDelete("/{comicId:guid}/chapters/{chapterId:guid}", DeleteChapter);
    }

    private static async Task<Ok<List<CreatorComicManageDto>>> GetManageableComics(
        InkSluiceDbContext db,
        CancellationToken ct)
    {
        var comics = await db.Comics
            .AsNoTracking()
            .OrderByDescending(c => c.PublishedAt)
            .Select(c => new CreatorComicManageDto(
                c.Id,
                c.Title,
                c.Subtitle,
                c.Slug,
                c.Synopsis,
                c.SeriesName,
                c.BookNumber,
                c.IsFeatured,
                c.IsPublished,
                c.Genres,
                c.ThumbnailRelativePath,
                c.Chapters
                    .OrderBy(ch => ch.ChapterNumber)
                    .Select(ch => new ChapterSummaryDto(
                        ch.Id,
                        ch.ChapterNumber,
                        ch.Title,
                        ch.Pages.Count,
                        ch.PublishedAt))
                    .ToList()))
            .ToListAsync(ct);

        return TypedResults.Ok(comics);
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

    

    private static async Task<Results<NoContent, NotFound, BadRequest<string>>> UpdateComic(
    Guid comicId,
    UpdateComicRequest request,
    InkSluiceDbContext db,
    IConfiguration config,
    CancellationToken ct)
    {
        if (request.Genres.Count == 0)
        {
            return TypedResults.BadRequest("At least one genre is required.");
        }

        var comic = await db.Comics.FirstOrDefaultAsync(c => c.Id == comicId, ct);
        if (comic is null)
        {
            return TypedResults.NotFound();
        }

        if (request.IsFeatured && !comic.IsFeatured)
        {
            await db.Comics
                .Where(c => c.IsFeatured && c.Id != comicId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(c => c.IsFeatured, false), ct);
        }

        var oldBlobsToDelete = new List<string>();

        if (!string.IsNullOrWhiteSpace(request.BannerRelativePath)
            && !string.Equals(comic.BannerRelativePath, request.BannerRelativePath, StringComparison.OrdinalIgnoreCase))
        {
            oldBlobsToDelete.Add(comic.BannerRelativePath);
            comic.BannerRelativePath = request.BannerRelativePath;
        }

        if (!string.IsNullOrWhiteSpace(request.CoverRelativePath)
            && !string.Equals(comic.CoverRelativePath, request.CoverRelativePath, StringComparison.OrdinalIgnoreCase))
        {
            oldBlobsToDelete.Add(comic.CoverRelativePath);
            comic.CoverRelativePath = request.CoverRelativePath;
        }

        if (!string.IsNullOrWhiteSpace(request.ThumbnailRelativePath)
            && !string.Equals(comic.ThumbnailRelativePath, request.ThumbnailRelativePath, StringComparison.OrdinalIgnoreCase))
        {
            oldBlobsToDelete.Add(comic.ThumbnailRelativePath);
            comic.ThumbnailRelativePath = request.ThumbnailRelativePath;
        }

        comic.Title = request.Title.Trim();
        comic.Subtitle = request.Subtitle.Trim();
        comic.Synopsis = request.Synopsis.Trim();
        comic.SeriesName = string.IsNullOrWhiteSpace(request.SeriesName) ? null : request.SeriesName.Trim();
        comic.BookNumber = string.IsNullOrWhiteSpace(request.SeriesName) ? null : request.BookNumber;
        comic.IsFeatured = request.IsFeatured;
        comic.IsPublished = request.IsPublished;
        comic.Genres = request.Genres.Distinct().ToList();

        await db.SaveChangesAsync(ct);

        if (oldBlobsToDelete.Count > 0)
        {
            await DeleteBlobsBestEffortAsync(oldBlobsToDelete, config, ct);
        }

        return TypedResults.NoContent();
    }


    private static async Task<Results<NoContent, NotFound>> DeleteComic(
        Guid comicId,
        InkSluiceDbContext db,
        IConfiguration config,
        CancellationToken ct)
    {
        var comic = await db.Comics
            .Include(c => c.Chapters)
            .ThenInclude(ch => ch.Pages)
            .FirstOrDefaultAsync(c => c.Id == comicId, ct);

        if (comic is null)
        {
            return TypedResults.NotFound();
        }

        var pathsToDelete = new List<string>
        {
            comic.BannerRelativePath,
            comic.CoverRelativePath,
            comic.ThumbnailRelativePath
        };
        pathsToDelete.AddRange(comic.Chapters.SelectMany(ch => ch.Pages).Select(p => p.RelativeImagePath));

        db.Comics.Remove(comic);
        await db.SaveChangesAsync(ct);

        await DeleteBlobsBestEffortAsync(pathsToDelete, config, ct);
        return TypedResults.NoContent();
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

    private static async Task<Results<NoContent, NotFound>> DeleteChapter(
        Guid comicId,
        Guid chapterId,
        InkSluiceDbContext db,
        IConfiguration config,
        CancellationToken ct)
    {
        var chapter = await db.Chapters
            .Include(ch => ch.Pages)
            .FirstOrDefaultAsync(ch => ch.Id == chapterId && ch.ComicId == comicId, ct);

        if (chapter is null)
        {
            return TypedResults.NotFound();
        }

        var pagePaths = chapter.Pages.Select(p => p.RelativeImagePath).ToList();

        db.Chapters.Remove(chapter);
        await db.SaveChangesAsync(ct);

        await DeleteBlobsBestEffortAsync(pagePaths, config, ct);
        return TypedResults.NoContent();
    }

    private static async Task DeleteBlobsBestEffortAsync(
        IEnumerable<string> relativePaths,
        IConfiguration config,
        CancellationToken ct)
    {
        var connectionString = config["AzureStorage:ConnectionString"];
        var containerName = config["AzureStorage:ContainerName"] ?? "media";

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return;
        }

        try
        {
            var containerClient = new BlobContainerClient(connectionString, containerName);
            var prefix = $"/{containerName}/";

            foreach (var path in relativePaths.Where(p => !string.IsNullOrWhiteSpace(p)))
            {
                var blobName = path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                    ? path[prefix.Length..]
                    : path.TrimStart('/');

                await containerClient.GetBlobClient(blobName).DeleteIfExistsAsync(cancellationToken: ct);
            }
        }
        catch
        {
            // Ignore blob cleanup errors for seeded placeholder paths that do not exist in storage
        }
    }
}

