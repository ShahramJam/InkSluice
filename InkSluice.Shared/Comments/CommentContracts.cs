using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace InkSluice.Shared.Comments;

public record CommentDto(
    Guid Id,
    int UserId,
    string AuthorDisplayName,
    Guid? ParentCommentId,
    string Body,
    bool IsDeleted,
    DateTime CreatedAt,
    List<CommentDto> Replies);

public class CreateCommentRequest
{
    public Guid? ParentCommentId { get; set; }

    [Required(ErrorMessage = "Comment cannot be empty.")]
    [MaxLength(2000, ErrorMessage = "Comment cannot exceed 2000 characters.")]
    public string Body { get; set; } = string.Empty;
}
