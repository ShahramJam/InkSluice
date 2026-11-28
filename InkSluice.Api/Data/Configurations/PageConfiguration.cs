using InkSluice.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InkSluice.Api.Data.Configurations;

public sealed class PageConfiguration : IEntityTypeConfiguration<Page>
{
    public void Configure(EntityTypeBuilder<Page> builder)
    {
        builder.ToTable("Pages");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.RelativeImagePath)
            .IsRequired()
            .HasMaxLength(350);

        builder.HasIndex(p => new { p.ChapterId, p.PageNumber })
            .IsUnique();
    }
}
