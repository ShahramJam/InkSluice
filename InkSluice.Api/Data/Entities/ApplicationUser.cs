using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;

namespace InkSluice.Api.Data.Entities;

public class ApplicationUser : IdentityUser<int>
{
    public string DisplayName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Comment> Comments { get; set; } = [];
}
