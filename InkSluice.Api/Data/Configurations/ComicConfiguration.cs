using InkSluice.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace InkSluice.Api.Data.Configurations;

public sealed class ComicConfiguration : IEntityTypeConfiguration<Comic>
{
    public void Configure(EntityTypeBuilder<Comic> builder)
    {
        builder.ToTable("Comics");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Title)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(c => c.Subtitle)
            .HasMaxLength(200);

        builder.Property(c => c.Slug)
            .IsRequired()
            .HasMaxLength(140);

        builder.HasIndex(c => c.Slug)
            .IsUnique();

        builder.Property(c => c.Synopsis)
            .HasMaxLength(1500);

        builder.Property(c => c.SeriesName)
            .HasMaxLength(100);

        builder.Property(c => c.BannerRelativePath)
            .HasMaxLength(300);

        builder.Property(c => c.CoverRelativePath)
            .HasMaxLength(300);

        builder.Property(c => c.ThumbnailRelativePath)
            .HasMaxLength(300);

        var genresComparer = new ValueComparer<List<string>>(
            (c1, c2) => c1 != null && c2 != null && c1.SequenceEqual(c2),
            c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v.GetHashCode())),
            c => c.ToList());

        builder.Property(c => c.Genres)
            .HasConversion(
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                v => JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions?)null) ?? new List<string>())
            .Metadata.SetValueComparer(genresComparer);

        builder.HasMany(c => c.Chapters)
            .WithOne(ch => ch.Comic)
            .HasForeignKey(ch => ch.ComicId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
