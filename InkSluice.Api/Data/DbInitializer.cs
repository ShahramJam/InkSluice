using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using InkSluice.Api.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace InkSluice.Api.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider services)
    {
      
        using var scope = services.CreateScope();

        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();

         
        var storageConn = configuration["AzureStorage:ConnectionString"];
        var containerName = configuration["AzureStorage:ContainerName"] ?? "media";

        if (!string.IsNullOrWhiteSpace(storageConn))
        {
            var blobServiceClient = new BlobServiceClient(storageConn);

            // Allow direct browser PUT/GET uploads from Blazor WASM
            var properties = await blobServiceClient.GetPropertiesAsync();
            if (properties.Value.Cors.Count == 0)
            {
                properties.Value.Cors.Add(new BlobCorsRule
                {
                    AllowedOrigins = "https://localhost:7001",
                    AllowedMethods = "GET,PUT,OPTIONS",
                    AllowedHeaders = "*",
                    ExposedHeaders = "*",
                    MaxAgeInSeconds = 3600
                });
                await blobServiceClient.SetPropertiesAsync(properties.Value);
            }

            var containerClient = blobServiceClient.GetBlobContainerClient(containerName);
            await containerClient.CreateIfNotExistsAsync(PublicAccessType.Blob);
        }
          

        var db = scope.ServiceProvider.GetRequiredService<InkSluiceDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<int>>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        await db.Database.MigrateAsync();

        string[] roles = ["Creator", "Reader"];
        foreach (var roleName in roles)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole<int>(roleName));
            }
        }
         
        const string devEmail = "creator@inksluice.local";
        var devUser = await userManager.FindByEmailAsync(devEmail);
        if (devUser is null)
        {
            devUser = new ApplicationUser
            {
                UserName = devEmail,
                Email = devEmail,
                DisplayName = "InkSluice Creator",
                EmailConfirmed = true
            };

            var creatorPassword = configuration["SeedCreatorPassword"] ?? "CreatorPass123!";
            await userManager.CreateAsync(devUser, creatorPassword);
            await userManager.AddToRolesAsync(devUser, ["Creator", "Reader"]);
        }
        else if (!await userManager.HasPasswordAsync(devUser))
        {
            await userManager.AddPasswordAsync(devUser, "CreatorPass123!");
        }

        if (await db.Comics.AnyAsync())
        {
            return;
        }

        var now = DateTime.UtcNow;

        var comics = new List<Comic>
        {
            new()
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                Title = "Starlight Drifter",
                Subtitle = "Beyond the Outer Rim",
                Slug = "starlight-drifter",
                Synopsis = "A lone cartographer maps unstable wormholes across a fractured galaxy where ancient beacons have begun waking up.",
                SeriesName = "Starlight Chronicles",
                BookNumber = 1,
                IsFeatured = true,
                IsPublished = true,
                Genres = ["Sci-Fi", "Adventure", "Mystery"],
                BannerRelativePath = "/banners/starlight-drifter/banner.webp",
                CoverRelativePath = "/covers/starlight-drifter/cover.webp",
                ThumbnailRelativePath = "/thumbnails/starlight-drifter/thumb.webp",
                CreatedAt = now.AddDays(-10),
                PublishedAt = now.AddDays(-2),
                Chapters =
                [
                    new Chapter
                    {
                        Id = Guid.Parse("11111111-0001-0001-0001-000000000001"),
                        ChapterNumber = 1,
                        Title = "The Quiet Sector",
                        IsPublished = true,
                        PublishedAt = now.AddDays(-9),
                        Pages = CreateSamplePages("starlight-drifter", 1, 6),
                        Comments =
                        [
                            new Comment
                            {
                                Id = Guid.NewGuid(),
                                UserId = devUser.Id,
                                Body = "Welcome to InkSluice! Let me know what you think of Chapter 1.",
                                CreatedAt = now.AddDays(-8)
                            }
                        ]
                    },
                    new Chapter
                    {
                        Id = Guid.Parse("11111111-0001-0001-0001-000000000002"),
                        ChapterNumber = 2,
                        Title = "Signal in the Drift",
                        IsPublished = true,
                        PublishedAt = now.AddDays(-2),
                        Pages = CreateSamplePages("starlight-drifter", 2, 5)
                    }
                ]
            },
            new()
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                Title = "Starlight Drifter: Echoes of Ash",
                Subtitle = "When the Beacons Answer",
                Slug = "starlight-drifter-echoes-of-ash",
                Synopsis = "Following the coordinates recovered from Sector Nine, the crew enters an abandoned shipyard orbiting a dying star.",
                SeriesName = "Starlight Chronicles",
                BookNumber = 2,
                IsFeatured = false,
                IsPublished = true,
                Genres = ["Sci-Fi", "Action"],
                BannerRelativePath = "/banners/starlight-echoes/banner.webp",
                CoverRelativePath = "/covers/starlight-echoes/cover.webp",
                ThumbnailRelativePath = "/thumbnails/starlight-echoes/thumb.webp",
                CreatedAt = now.AddDays(-5),
                PublishedAt = now.AddDays(-1),
                Chapters =
                [
                    new Chapter
                    {
                        Id = Guid.Parse("22222222-0001-0001-0001-000000000001"),
                        ChapterNumber = 1,
                        Title = "Red Horizon",
                        IsPublished = true,
                        PublishedAt = now.AddDays(-1),
                        Pages = CreateSamplePages("starlight-echoes", 1, 7)
                    }
                ]
            },
            new()
            {
                Id = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                Title = "Clockwork Lantern",
                Subtitle = "Tales of the Fogbound Guild",
                Slug = "clockwork-lantern",
                Synopsis = "In a gaslamp city powered by bottled starlight, an apprentice watchmaker discovers a timepiece that counts backward.",
                SeriesName = "Clockwork Lantern",
                BookNumber = 1,
                IsFeatured = false,
                IsPublished = true,
                Genres = ["Fantasy", "Mystery"],
                BannerRelativePath = "/banners/clockwork-lantern/banner.webp",
                CoverRelativePath = "/covers/clockwork-lantern/cover.webp",
                ThumbnailRelativePath = "/thumbnails/clockwork-lantern/thumb.webp",
                CreatedAt = now.AddDays(-14),
                PublishedAt = now.AddDays(-6),
                Chapters =
                [
                    new Chapter
                    {
                        Id = Guid.Parse("33333333-0001-0001-0001-000000000001"),
                        ChapterNumber = 1,
                        Title = "Thirteen Chimes",
                        IsPublished = true,
                        PublishedAt = now.AddDays(-6),
                        Pages = CreateSamplePages("clockwork-lantern", 1, 8)
                    }
                ]
            },
            new()
            {
                Id = Guid.Parse("44444444-4444-4444-4444-444444444444"),
                Title = "Northern Wind",
                Subtitle = "Letters Across the Fjord",
                Slug = "northern-wind",
                Synopsis = "A quiet slice-of-life drama following a winter ferry captain delivering handwritten letters between remote coastal villages.",
                SeriesName = null,
                BookNumber = null,
                IsFeatured = false,
                IsPublished = true,
                Genres = ["Drama", "Adventure"],
                BannerRelativePath = "/banners/northern-wind/banner.webp",
                CoverRelativePath = "/covers/northern-wind/cover.webp",
                ThumbnailRelativePath = "/thumbnails/northern-wind/thumb.webp",
                CreatedAt = now.AddDays(-20),
                PublishedAt = now.AddDays(-12),
                Chapters =
                [
                    new Chapter
                    {
                        Id = Guid.Parse("44444444-0001-0001-0001-000000000001"),
                        ChapterNumber = 1,
                        Title = "First Frost",
                        IsPublished = true,
                        PublishedAt = now.AddDays(-12),
                        Pages = CreateSamplePages("northern-wind", 1, 5)
                    }
                ]
            }
        };

        db.Comics.AddRange(comics);
        await db.SaveChangesAsync();
    }

    private static List<Page> CreateSamplePages(string comicSlug, int chapterNumber, int pageCount)
    {
        return Enumerable.Range(1, pageCount)
            .Select(pageNumber => new Page
            {
                Id = Guid.NewGuid(),
                PageNumber = pageNumber,
                RelativeImagePath = $"/comics/{comicSlug}/ch-{chapterNumber:D2}/{pageNumber:D2}.webp"
            })
            .ToList();
    }
}
