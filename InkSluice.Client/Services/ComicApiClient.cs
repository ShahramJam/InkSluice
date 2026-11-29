using InkSluice.Shared.Auth;
using InkSluice.Shared.Comics;
using InkSluice.Shared.Comments;
using InkSluice.Shared.Uploads;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;

namespace InkSluice.Client.Services;


public class ComicApiClient(HttpClient http, IConfiguration config)
{
    private readonly string _imageBaseUrl = config["ImageBaseUrl"]?.TrimEnd('/') ?? string.Empty;

    public string GetImageUrl(string relativePath, string fallbackText = "InkSluice Page")
    {
        if (string.IsNullOrWhiteSpace(relativePath)
            || string.IsNullOrWhiteSpace(_imageBaseUrl)
            || _imageBaseUrl.Contains("yourstorageaccount", StringComparison.OrdinalIgnoreCase))
        {
            var safeText = WebUtility.HtmlEncode(fallbackText);


            var svg = $"""
    <svg xmlns="http://www.w3.org/2000/svg" width="800" height="1150" viewBox="0 0 800 1150">
        <rect width="800" height="1150" fill="#1b1d29"/>
        <rect x="28" y="28" width="744" height="1094" fill="none" stroke="#3c4257" stroke-width="4"/>
        <text x="400" y="560" fill="#e2e6f3" font-family="Roboto, sans-serif" font-size="28" font-weight="bold" text-anchor="middle">{safeText}</text>
        <text x="400" y="605" fill="#8e96b0" font-family="Roboto, sans-serif" font-size="16" text-anchor="middle">Local Placeholder · Ready for Azure Blob Storage</text>
    </svg>
    """;


            var base64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(svg));
            return $"data:image/svg+xml;base64,{base64}";
        }

        return $"{_imageBaseUrl}{relativePath}";
    }

    public async Task<List<ComicCardDto>> GetComicsAsync() =>
        await http.GetFromJsonAsync<List<ComicCardDto>>("api/comics") ?? [];

    public async Task<ComicDetailDto?> GetComicBySlugAsync(string slug)
    {
        var response = await http.GetAsync($"api/comics/{Uri.EscapeDataString(slug)}");
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ComicDetailDto>();
    }

    public async Task<ChapterReadDto?> GetChapterAsync(string slug, int chapterNumber)
    {
        var response = await http.GetAsync($"api/comics/{Uri.EscapeDataString(slug)}/chapters/{chapterNumber}");
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ChapterReadDto>();
    }

    public async Task<List<CommentDto>> GetChapterCommentsAsync(Guid chapterId) =>
        await http.GetFromJsonAsync<List<CommentDto>>($"api/chapters/{chapterId}/comments") ?? [];

    public async Task<CommentDto?> PostCommentAsync(Guid chapterId, CreateCommentRequest request)
    {
        var response = await http.PostAsJsonAsync($"api/chapters/{chapterId}/comments", request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CommentDto>();
    }

    public async Task DeleteCommentAsync(Guid chapterId, Guid commentId)
    {
        var response = await http.DeleteAsync($"api/chapters/{chapterId}/comments/{commentId}");
        response.EnsureSuccessStatusCode();
    }
    public async Task<SasUploadResponse> RequestChapterSasUrlsAsync(SasUploadRequest request)
    {
        var response = await http.PostAsJsonAsync("api/uploads/sas", request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<SasUploadResponse>()
               ?? throw new InvalidOperationException("Empty SAS response from server.");
    }

    public async Task<ChapterSummaryDto> PublishChapterAsync(PublishChapterRequest request)
    {
        var response = await http.PostAsJsonAsync("api/creator/comics/chapters", request);
        if (!response.IsSuccessStatusCode)
        {
            var detail = await response.Content.ReadAsStringAsync();
            throw new InvalidOperationException($"Publish failed ({response.StatusCode}): {detail}");
        }

        return await response.Content.ReadFromJsonAsync<ChapterSummaryDto>()
               ?? throw new InvalidOperationException("Empty chapter response from server.");
    }

    public async Task<ComicArtworkSasResponse> RequestComicArtworkSasAsync(ComicArtworkSasRequest request)
    {
        var response = await http.PostAsJsonAsync("api/uploads/comic-artwork-sas", request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ComicArtworkSasResponse>()
               ?? throw new InvalidOperationException("Empty artwork SAS response.");
    }

    public async Task<ComicCardDto> CreateComicAsync(CreateComicRequest request)
    {
        var response = await http.PostAsJsonAsync("api/creator/comics", request);
        if (!response.IsSuccessStatusCode)
        {
            var detail = await response.Content.ReadAsStringAsync();
            throw new InvalidOperationException($"Create comic failed ({response.StatusCode}): {detail}");
        }

        return await response.Content.ReadFromJsonAsync<ComicCardDto>()
               ?? throw new InvalidOperationException("Empty comic response.");
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var response = await http.PostAsJsonAsync("api/auth/login", request);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException("Invalid email or password.");
        }

        return await response.Content.ReadFromJsonAsync<AuthResponse>()
               ?? throw new InvalidOperationException("Empty authentication response.");
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        var response = await http.PostAsJsonAsync("api/auth/register", request);
        if (!response.IsSuccessStatusCode)
        {
            var detail = await response.Content.ReadAsStringAsync();
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(detail) ? "Registration failed." : detail);
        }

        return await response.Content.ReadFromJsonAsync<AuthResponse>()
               ?? throw new InvalidOperationException("Empty authentication response.");
    }
    public async Task<List<CreatorComicManageDto>> GetManageableComicsAsync() =>
    await http.GetFromJsonAsync<List<CreatorComicManageDto>>("api/creator/comics") ?? [];

    public async Task UpdateComicAsync(Guid comicId, UpdateComicRequest request)
    {
        var response = await http.PutAsJsonAsync($"api/creator/comics/{comicId}", request);
        if (!response.IsSuccessStatusCode)
        {
            var detail = await response.Content.ReadAsStringAsync();
            throw new InvalidOperationException($"Update failed ({response.StatusCode}): {detail}");
        }
    }

    public async Task DeleteComicAsync(Guid comicId)
    {
        var response = await http.DeleteAsync($"api/creator/comics/{comicId}");
        response.EnsureSuccessStatusCode();
    }

    public async Task DeleteChapterAsync(Guid comicId, Guid chapterId)
    {
        var response = await http.DeleteAsync($"api/creator/comics/{comicId}/chapters/{chapterId}");
        response.EnsureSuccessStatusCode();
    }



}
