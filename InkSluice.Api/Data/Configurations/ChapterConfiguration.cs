using InkSluice.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InkSluice.Api.Data.Configurations;

public sealed class ChapterConfiguration : IEntityTypeConfiguration<Chapter>
{
    public void Configure(EntityTypeBuilder<Chapter> builder)
    {
        builder.ToTable("Chapters");

        builder.HasKey(ch => ch.Id);

        builder.Property(ch => ch.Title)
            .IsRequired()
            .HasMaxLength(150);

        // Prevent duplicate chapter numbers within the same comic
        builder.HasIndex(ch => new { ch.ComicId, ch.ChapterNumber })
            .IsUnique();

        builder.HasMany(ch => ch.Pages)
            .WithOne(p => p.Chapter)
            .HasForeignKey(p => p.ChapterId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(ch => ch.Comments)
            .WithOne(c => c.Chapter)
            .HasForeignKey(c => c.ChapterId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
