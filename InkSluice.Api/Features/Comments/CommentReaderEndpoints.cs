using InkSluice.Api.Data;
using InkSluice.Shared.Comments;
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

namespace InkSluice.Api.Features.Comments;

public sealed class CommentReaderEndpoints : IEndpoint
{
    public string? AuthorizationPolicy => null;

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/chapters/{chapterId:guid}/comments")
            .WithTags("Public Comments");

        group.MapGet("/", GetChapterComments);
    }

    private static async Task<Ok<List<CommentDto>>> GetChapterComments(
        Guid chapterId,
        InkSluiceDbContext db,
        CancellationToken ct)
    {
        var flatComments = await db.Comments
            .AsNoTracking()
            .Where(c => c.ChapterId == chapterId)
            .OrderBy(c => c.CreatedAt)
            .Select(c => new
            {
                c.Id,
                c.UserId,
                AuthorDisplayName = c.User.DisplayName,
                c.ParentCommentId,
                Body = c.IsDeleted ? "[Comment deleted]" : c.Body,
                c.IsDeleted,
                c.CreatedAt
            })
            .ToListAsync(ct);

        var repliesByParent = flatComments
            .Where(c => c.ParentCommentId.HasValue)
            .GroupBy(c => c.ParentCommentId!.Value)
            .ToDictionary(
                g => g.Key,
                g => g.Select(r => new CommentDto(
                    r.Id,
                    r.UserId,
                    r.AuthorDisplayName,
                    r.ParentCommentId,
                    r.Body,
                    r.IsDeleted,
                    r.CreatedAt,
                    [])).ToList());

        var topLevel = flatComments
            .Where(c => c.ParentCommentId is null)
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new CommentDto(
                c.Id,
                c.UserId,
                c.AuthorDisplayName,
                null,
                c.Body,
                c.IsDeleted,
                c.CreatedAt,
                repliesByParent.GetValueOrDefault(c.Id, [])))
            .ToList();

        return TypedResults.Ok(topLevel);
    }
}
