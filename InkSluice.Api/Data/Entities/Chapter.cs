using System;
using System.Collections.Generic;

namespace InkSluice.Api.Data.Entities;

public class Chapter
{
    public Guid Id { get; set; }
    public Guid ComicId { get; set; }
    public int ChapterNumber { get; set; }
    public string Title { get; set; } = string.Empty;
    public bool IsPublished { get; set; } = true;
    public DateTime PublishedAt { get; set; } = DateTime.UtcNow;

    public Comic Comic { get; set; } = null!;
    public ICollection<Page> Pages { get; set; } = [];
    public ICollection<Comment> Comments { get; set; } = [];
}
