using InkSluice.Api.Data;
using InkSluice.Api.Data.Entities;
using InkSluice.Shared.Comments;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;

namespace InkSluice.Api.Features.Comments;

public sealed class CommentMemberEndpoints : IEndpoint
{
    public string? AuthorizationPolicy => "ReaderPolicy";

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/chapters/{chapterId:guid}/comments")
            .WithTags("Member Comments");

        group.MapPost("/", PostComment);
        group.MapDelete("/{commentId:guid}", DeleteComment);
    }

    private static async Task<Results<Created<CommentDto>, NotFound, BadRequest<string>, UnauthorizedHttpResult>> PostComment(
        Guid chapterId,
        CreateCommentRequest request,
        ClaimsPrincipal user,
        InkSluiceDbContext db,
        CancellationToken ct)
    {
        var rawUserId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(rawUserId, out var userId))
        {
            return TypedResults.Unauthorized();
        }

        var trimmedBody = request.Body?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(trimmedBody) || trimmedBody.Length > 2000)
        {
            return TypedResults.BadRequest("Comment must be between 1 and 2000 characters.");
        }

        var chapterExists = await db.Chapters
            .AsNoTracking()
            .AnyAsync(ch => ch.Id == chapterId && ch.IsPublished, ct);

        if (!chapterExists)
        {
            return TypedResults.NotFound();
        }

        if (request.ParentCommentId.HasValue)
        {
            var parent = await db.Comments
                .AsNoTracking()
                .Where(c => c.Id == request.ParentCommentId.Value && c.ChapterId == chapterId)
                .Select(c => new { c.ParentCommentId })
                .FirstOrDefaultAsync(ct);

            if (parent is null)
            {
                return TypedResults.BadRequest("Parent comment not found in this chapter.");
            }

            if (parent.ParentCommentId.HasValue)
            {
                return TypedResults.BadRequest("Replies can only be nested one level deep.");
            }
        }

        var comment = new Comment
        {
            Id = Guid.NewGuid(),
            ChapterId = chapterId,
            UserId = userId,
            ParentCommentId = request.ParentCommentId,
            Body = trimmedBody,
            CreatedAt = DateTime.UtcNow
        };

        db.Comments.Add(comment);
        await db.SaveChangesAsync(ct);

        var authorName = await db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.DisplayName)
            .FirstOrDefaultAsync(ct) ?? user.Identity?.Name ?? "Reader";

        var dto = new CommentDto(
            comment.Id,
            comment.UserId,
            authorName,
            comment.ParentCommentId,
            comment.Body,
            false,
            comment.CreatedAt,
            []);

        return TypedResults.Created($"/api/chapters/{chapterId}/comments/{comment.Id}", dto);
    }

    private static async Task<Results<NoContent, NotFound, ForbidHttpResult, UnauthorizedHttpResult>> DeleteComment(
        Guid chapterId,
        Guid commentId,
        ClaimsPrincipal user,
        InkSluiceDbContext db,
        CancellationToken ct)
    {
        var rawUserId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(rawUserId, out var userId))
        {
            return TypedResults.Unauthorized();
        }

        var comment = await db.Comments
            .FirstOrDefaultAsync(c => c.Id == commentId && c.ChapterId == chapterId, ct);

        if (comment is null)
        {
            return TypedResults.NotFound();
        }

        var isCreator = user.IsInRole("Creator");
        if (comment.UserId != userId && !isCreator)
        {
            return TypedResults.Forbid();
        }

        comment.IsDeleted = true;
        comment.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        return TypedResults.NoContent();
    }
}
