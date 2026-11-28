using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace InkSluice.Shared.Uploads;

public class SasUploadRequest
{
    [Required]
    public string ComicSlug { get; set; } = string.Empty;

    [Range(1, 10000)]
    public int ChapterNumber { get; set; }

    [MinLength(1, ErrorMessage = "Select at least one page to upload.")]
    public List<string> FileNames { get; set; } = [];
}

public record SasFileTarget(
    string OriginalFileName,
    int PageNumber,
    string RelativePath,
    string UploadSasUrl);

public record SasUploadResponse(List<SasFileTarget> Targets);


public class ComicArtworkSasRequest
{
    [Required]
    public string ComicSlug { get; set; } = string.Empty;
}

public record ComicArtworkSasResponse(
    string BannerRelativePath,
    string BannerUploadSasUrl,
    string CoverRelativePath,
    string CoverUploadSasUrl,
    string ThumbnailRelativePath,
    string ThumbnailUploadSasUrl);
