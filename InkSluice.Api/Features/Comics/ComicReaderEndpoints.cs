using InkSluice.Api.Data;
using InkSluice.Shared.Comics;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace InkSluice.Api.Features.Comics;

public sealed class ComicReaderEndpoints : IEndpoint
{
    public string? AuthorizationPolicy => null;

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/comics")
            .WithTags("Public Comics");

        group.MapGet("/", GetComics);
        group.MapGet("/{slug}", GetComicBySlug);
        group.MapGet("/{slug}/chapters/{chapterNumber:int}", GetChapterForReading);
    }

    private static async Task<Ok<List<ComicCardDto>>> GetComics(
        InkSluiceDbContext db,
        CancellationToken ct)
    {
        var comics = await db.Comics
            .AsNoTracking()
            .Where(c => c.IsPublished)
            .OrderByDescending(c => c.PublishedAt)
            .Select(c => new ComicCardDto(
                c.Id,
                c.Title,
                c.Subtitle,
                c.Slug,
                c.Synopsis,
                c.SeriesName,
                c.BookNumber,
                c.IsFeatured,
                c.Genres,
                c.BannerRelativePath,
                c.CoverRelativePath,
                c.ThumbnailRelativePath,
                c.Chapters.Count(ch => ch.IsPublished),
                c.Chapters
                    .Where(ch => ch.IsPublished)
                    .SelectMany(ch => ch.Pages)
                    .Count(),
                c.PublishedAt))
            .ToListAsync(ct);

        return TypedResults.Ok(comics);
    }

    private static async Task<Results<Ok<ComicDetailDto>, NotFound>> GetComicBySlug(
        string slug,
        InkSluiceDbContext db,
        CancellationToken ct)
    {
        var comic = await db.Comics
            .AsNoTracking()
            .Where(c => c.IsPublished && c.Slug == slug)
            .Select(c => new ComicDetailDto(
                c.Id,
                c.Title,
                c.Subtitle,
                c.Slug,
                c.Synopsis,
                c.SeriesName,
                c.BookNumber,
                c.Genres,
                c.CoverRelativePath,
                c.Chapters
                    .Where(ch => ch.IsPublished)
                    .OrderBy(ch => ch.ChapterNumber)
                    .Select(ch => new ChapterSummaryDto(
                        ch.Id,
                        ch.ChapterNumber,
                        ch.Title,
                        ch.Pages.Count,
                        ch.PublishedAt))
                    .ToList()))
            .FirstOrDefaultAsync(ct);

        return comic is null ? TypedResults.NotFound() : TypedResults.Ok(comic);
    }

    private static async Task<Results<Ok<ChapterReadDto>, NotFound>> GetChapterForReading(
        string slug,
        int chapterNumber,
        InkSluiceDbContext db,
        CancellationToken ct)
    {
        var comic = await db.Comics
            .AsNoTracking()
            .Where(c => c.IsPublished && c.Slug == slug)
            .Select(c => new
            {
                c.Slug,
                c.Title,
                Chapters = c.Chapters
                    .Where(ch => ch.IsPublished)
                    .OrderBy(ch => ch.ChapterNumber)
                    .Select(ch => new { ch.Id, ch.ChapterNumber, ch.Title })
                    .ToList()
            })
            .FirstOrDefaultAsync(ct);

        if (comic is null)
        {
            return TypedResults.NotFound();
        }

        var currentIndex = comic.Chapters.FindIndex(ch => ch.ChapterNumber == chapterNumber);
        if (currentIndex < 0)
        {
            return TypedResults.NotFound();
        }
       
        var currentChapter = comic.Chapters[currentIndex];
        var prevChapterNumber = currentIndex > 0 ? comic.Chapters[currentIndex - 1].ChapterNumber : (int?)null;
        var nextChapterNumber = currentIndex < comic.Chapters.Count - 1 ? comic.Chapters[currentIndex + 1].ChapterNumber : (int?)null;

        var pages = await db.Pages
            .AsNoTracking()
            .Where(p => p.ChapterId == currentChapter.Id)
            .OrderBy(p => p.PageNumber)
            .Select(p => new PageDto(p.PageNumber, p.RelativeImagePath))
            .ToListAsync(ct);

        var dto = new ChapterReadDto(
            currentChapter.Id,
            comic.Slug,
            comic.Title,
            currentChapter.ChapterNumber,
            currentChapter.Title,
            prevChapterNumber,
            nextChapterNumber,
            pages);

        return TypedResults.Ok(dto);
    }
}
