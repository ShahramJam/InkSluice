using System;
using System.Collections.Generic;

namespace InkSluice.Api.Data.Entities;

public class Comment
{
    public Guid Id { get; set; }
    public Guid ChapterId { get; set; }
    public int UserId { get; set; }
    public Guid? ParentCommentId { get; set; }

    public string Body { get; set; } = string.Empty;
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public Chapter Chapter { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
    public Comment? ParentComment { get; set; }
    public ICollection<Comment> Replies { get; set; } = [];
}
