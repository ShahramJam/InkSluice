using InkSluice.Shared.Comics;
using Microsoft.Extensions.Configuration;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace InkSluice.Client.Services;

public class ComicApiClient(HttpClient http, IConfiguration config)
{
    private readonly string _imageBaseUrl = config["ImageBaseUrl"]?.TrimEnd('/') ?? string.Empty;

    public string GetImageUrl(string relativePath) =>
        string.IsNullOrWhiteSpace(relativePath) ? string.Empty : $"{_imageBaseUrl}{relativePath}";

    public async Task<List<ComicCardDto>> GetComicsAsync() =>
        await http.GetFromJsonAsync<List<ComicCardDto>>("api/comics") ?? [];
}
