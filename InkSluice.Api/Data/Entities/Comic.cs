using System;
using System.Collections.Generic;

namespace InkSluice.Api.Data.Entities;

public class Comic
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Synopsis { get; set; } = string.Empty;

    public string? SeriesName { get; set; }
    public int? BookNumber { get; set; }
    public bool IsFeatured { get; set; }
    public bool IsPublished { get; set; } = true;

    public List<string> Genres { get; set; } = [];

    // Relative paths only (e.g. /covers/starlight-drifter/cover.webp)
    public string BannerRelativePath { get; set; } = string.Empty;
    public string CoverRelativePath { get; set; } = string.Empty;
    public string ThumbnailRelativePath { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime PublishedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Chapter> Chapters { get; set; } = [];
}

 ;
