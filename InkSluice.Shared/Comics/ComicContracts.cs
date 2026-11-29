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


public class CreateComicRequest
{
    [Required(ErrorMessage = "Title is required."), MaxLength(120)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(200)]
    public string Subtitle { get; set; } = string.Empty;

    [Required(ErrorMessage = "Slug is required."), MaxLength(140)]
    [RegularExpression("^[a-z0-9-]+$", ErrorMessage = "Slug can only contain lowercase letters, numbers, and hyphens.")]
    public string Slug { get; set; } = string.Empty;

    [Required(ErrorMessage = "Synopsis is required."), MaxLength(1500)]
    public string Synopsis { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? SeriesName { get; set; }

    [Range(1, 1000)]
    public int? BookNumber { get; set; }

    public bool IsFeatured { get; set; }

    [MinLength(1, ErrorMessage = "Select at least one genre.")]
    public List<string> Genres { get; set; } = [];

    [Required]
    public string BannerRelativePath { get; set; } = string.Empty;

    [Required]
    public string CoverRelativePath { get; set; } = string.Empty;

    [Required]
    public string ThumbnailRelativePath { get; set; } = string.Empty;
}
public class UpdateComicRequest
{
    [Required(ErrorMessage = "Title is required."), MaxLength(120)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(200)]
    public string Subtitle { get; set; } = string.Empty;

    [Required(ErrorMessage = "Synopsis is required."), MaxLength(1500)]
    public string Synopsis { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? SeriesName { get; set; }

    [Range(1, 1000)]
    public int? BookNumber { get; set; }

    public bool IsFeatured { get; set; }
    public bool IsPublished { get; set; }

    [MinLength(1, ErrorMessage = "Select at least one genre.")]
    public List<string> Genres { get; set; } = [];

    public string? BannerRelativePath { get; set; }
    public string? CoverRelativePath { get; set; }
    public string? ThumbnailRelativePath { get; set; }
}


public record CreatorComicManageDto(
    Guid Id,
    string Title,
    string Subtitle,
    string Slug,
    string Synopsis,
    string? SeriesName,
    int? BookNumber,
    bool IsFeatured,
    bool IsPublished,
    List<string> Genres,
    string ThumbnailRelativePath,
    List<ChapterSummaryDto> Chapters);
