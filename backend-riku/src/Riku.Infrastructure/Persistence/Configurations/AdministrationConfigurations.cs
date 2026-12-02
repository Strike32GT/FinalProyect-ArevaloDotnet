using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Riku.Domain.Administration;

namespace Riku.Infrastructure.Persistence.Configurations;

internal sealed class NewsArticleConfiguration : IEntityTypeConfiguration<NewsArticle>
{
    public void Configure(EntityTypeBuilder<NewsArticle> builder)
    {
        builder.ToTable("NewsArticles");
        builder.HasKey(article => article.Id);
        builder.Property(article => article.Title).HasMaxLength(200).IsRequired();
        builder.Property(article => article.Summary).HasMaxLength(1200).IsRequired();
        builder.Property(article => article.ImageUrl).HasMaxLength(2048).IsRequired();
        builder.HasIndex(article => new { article.IsPublished, article.PublishedAt });
    }
}
