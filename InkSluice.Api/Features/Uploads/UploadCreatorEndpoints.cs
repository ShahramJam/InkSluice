
using Azure.Storage.Blobs;
using Azure.Storage.Sas;
using InkSluice.Shared.Uploads;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;

namespace InkSluice.Api.Features.Uploads;

public sealed class UploadCreatorEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/uploads")
            .WithTags("Creator Uploads");

        group.MapPost("/sas", GenerateChapterSasUrls);
    }

    private static Results<Ok<SasUploadResponse>, BadRequest<string>, ProblemHttpResult> GenerateChapterSasUrls(
        SasUploadRequest request,
        IConfiguration config)
    {
        if (request.FileNames.Count == 0 || request.FileNames.Count > 150)
        {
            return TypedResults.BadRequest("Provide between 1 and 150 pages per chapter.");
        }

        var connectionString = config["AzureStorage:ConnectionString"];
        var containerName = config["AzureStorage:ContainerName"] ?? "media";

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return TypedResults.Problem("AzureStorage:ConnectionString is not configured.");
        }

        var blobServiceClient = new BlobServiceClient(connectionString);
        var containerClient = blobServiceClient.GetBlobContainerClient(containerName);

        var safeSlug = SanitizeSlug(request.ComicSlug);
        var expiresOn = DateTimeOffset.UtcNow.AddMinutes(5);
        var targets = new List<SasFileTarget>(request.FileNames.Count);

        for (var i = 0; i < request.FileNames.Count; i++)
        {
            var pageNumber = i + 1;
            var blobName = $"comics/{safeSlug}/ch-{request.ChapterNumber:D2}/{pageNumber:D2}.webp";
            var blobClient = containerClient.GetBlobClient(blobName);

            if (!blobClient.CanGenerateSasUri)
            {
                return TypedResults.Problem("Storage client cannot generate SAS URIs. Ensure a shared-key connection string is configured.");
            }

            var sasBuilder = new BlobSasBuilder
            {
                BlobContainerName = containerName,
                BlobName = blobName,
                Resource = "b",
                ExpiresOn = expiresOn
            };
            sasBuilder.SetPermissions(BlobSasPermissions.Create | BlobSasPermissions.Write);

            var sasUri = blobClient.GenerateSasUri(sasBuilder);
            var relativePath = $"/{containerName}/{blobName}";

            targets.Add(new SasFileTarget(
                request.FileNames[i],
                pageNumber,
                relativePath,
                sasUri.ToString()));
        }

        return TypedResults.Ok(new SasUploadResponse(targets));
    }

    private static string SanitizeSlug(string raw)
    {
        var chars = raw.Trim().ToLowerInvariant()
            .Select(c => char.IsLetterOrDigit(c) || c == '-' ? c : '-')
            .ToArray();
        return new string(chars).Trim('-');
    }
}
