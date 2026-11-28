using System;

namespace InkSluice.Api.Data.Entities;

public class Page
{
    public Guid Id { get; set; }
    public Guid ChapterId { get; set; }
    public int PageNumber { get; set; }
    public string RelativeImagePath { get; set; } = string.Empty;

    public Chapter Chapter { get; set; } = null!;
}
