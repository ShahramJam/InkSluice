using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace InkSluice.Shared.Comics;

public record ComicCardDto(
    Guid Id,
    string Title,
    string Subtitle,
    string Slug,
    string Synopsis,
    string? SeriesName,
    int? BookNumber,
    bool IsFeatured,
    List<string> Genres,
    string BannerRelativePath,
    string CoverRelativePath,
    string ThumbnailRelativePath,
    int ChapterCount,
    int TotalPageCount,
    DateTime PublishedAt);

public record ComicDetailDto(
    Guid Id,
    string Title,
    string Subtitle,
    string Slug,
    string Synopsis,
    string? SeriesName,
    int? BookNumber,
    List<string> Genres,
    string CoverRelativePath,
    List<ChapterSummaryDto> Chapters);

public record ChapterSummaryDto(
    Guid Id,
    int ChapterNumber,
    string Title,
    int PageCount,
    DateTime PublishedAt);

public record ChapterReadDto(
    Guid Id,
    string ComicSlug,
    string ComicTitle,
    int ChapterNumber,
    string Title,
    int? PreviousChapterNumber,
    int? NextChapterNumber,
    List<PageDto> Pages);

 

public record PageDto(int PageNumber, string RelativeImagePath);

public class PublishChapterRequest
{
    [Required]
    public Guid ComicId { get; set; }

    [Range(1, 10000)]
    public int ChapterNumber { get; set; }

    [Required, MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    [MinLength(1, ErrorMessage = "At least one comic page is required.")]
    public List<PageDto> Pages { get; set; } = [];
}
