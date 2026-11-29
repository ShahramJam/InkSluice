using Microsoft.JSInterop;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace InkSluice.Client.Services;

public record ReadingProgressEntry(
    string ComicSlug,
    string ComicTitle,
    int ChapterNumber,
    string ChapterTitle,
    DateTime LastReadUtc);

public sealed class ReadingProgressService(IJSRuntime js)
{
    private const string StorageKey = "inksluice_reading_progress";

    public async Task<List<ReadingProgressEntry>> GetAllAsync()
    {
        string? json = null;
        try
        {
            json = await js.InvokeAsync<string?>("localStorage.getItem", StorageKey);
        }
        catch (Exception)
        {
        }

        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            var items = JsonSerializer.Deserialize<List<ReadingProgressEntry>>(json) ?? [];
            return items.OrderByDescending(i => i.LastReadUtc).ToList();
        }
        catch
        {
            return [];
        }
    }

    public async Task<ReadingProgressEntry?> GetForComicAsync(string comicSlug)
    {
        var all = await GetAllAsync();
        return all.FirstOrDefault(x => string.Equals(x.ComicSlug, comicSlug, StringComparison.OrdinalIgnoreCase));
    }

    public async Task SaveProgressAsync(string comicSlug, string comicTitle, int chapterNumber, string chapterTitle)
    {
        var all = await GetAllAsync();
        all.RemoveAll(x => string.Equals(x.ComicSlug, comicSlug, StringComparison.OrdinalIgnoreCase));

        all.Insert(0, new ReadingProgressEntry(
            comicSlug,
            comicTitle,
            chapterNumber,
            chapterTitle,
            DateTime.UtcNow));

        // Keep the 12 most recent books
        if (all.Count > 12)
        {
            all = all.Take(12).ToList();
        }

        var json = JsonSerializer.Serialize(all);
        try
        {
            await js.InvokeVoidAsync("localStorage.setItem", StorageKey, json);
        }
        catch (Exception)
        {
        }



    }
}
