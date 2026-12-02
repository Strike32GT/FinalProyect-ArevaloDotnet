using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Riku.Application.Abstractions;
using Riku.Application.Common;
using Riku.Domain.Administration;
using Riku.Domain.Common;

namespace Riku.Application.Administration;

public sealed record NewsQuery(string? Search = null, int Page = 1, int PageSize = 20);
public sealed record NewsUpsertRequest(
    [Required, MaxLength(200)] string Title,
    [Required, MaxLength(1200)] string Summary,
    [Required, Url, MaxLength(2048)] string ImageUrl,
    DateTime PublishedAt,
    bool IsPublished);
public sealed record NewsArticleDto(Guid Id, string Title, string Summary, string ImageUrl, DateTime PublishedAt, bool IsPublished, DateTime CreatedAt, DateTime UpdatedAt)
{
    public static NewsArticleDto From(NewsArticle article) => new(article.Id, article.Title, article.Summary, article.ImageUrl, article.PublishedAt, article.IsPublished, article.CreatedAt, article.UpdatedAt);
}

/// <summary>Casos de uso editoriales del módulo Administration.</summary>
public sealed class NewsService(IRikuDbContext db, IClock clock)
{
    public async Task<PagedResult<NewsArticleDto>> ListAsync(NewsQuery query, bool includeUnpublished, CancellationToken cancellationToken)
    {
        var articles = db.NewsArticles.AsNoTracking();
        if (!includeUnpublished)
        {
            articles = articles.Where(article => article.IsPublished && article.PublishedAt <= clock.UtcNow);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            articles = articles.Where(article => article.Title.Contains(search) || article.Summary.Contains(search));
        }

        return await articles.OrderByDescending(article => article.PublishedAt)
            .Select(article => new NewsArticleDto(article.Id, article.Title, article.Summary, article.ImageUrl, article.PublishedAt, article.IsPublished, article.CreatedAt, article.UpdatedAt))
            .ToPagedResultAsync(new PageRequest(query.Page, query.PageSize), cancellationToken);
    }

    public async Task<Result<NewsArticleDto>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var article = await db.NewsArticles.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        return article is null ? NotFound() : NewsArticleDto.From(article);
    }

    public async Task<Result<NewsArticleDto>> CreateAsync(NewsUpsertRequest request, CancellationToken cancellationToken)
    {
        var article = NewsArticle.Create(request.Title, request.Summary, request.ImageUrl, request.PublishedAt, request.IsPublished, clock.UtcNow);
        db.NewsArticles.Add(article);
        await db.SaveChangesAsync(cancellationToken);
        return NewsArticleDto.From(article);
    }

    public async Task<Result<NewsArticleDto>> UpdateAsync(Guid id, NewsUpsertRequest request, CancellationToken cancellationToken)
    {
        var article = await db.NewsArticles.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (article is null) return NotFound();
        article.Update(request.Title, request.Summary, request.ImageUrl, request.PublishedAt, request.IsPublished, clock.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        return NewsArticleDto.From(article);
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var article = await db.NewsArticles.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (article is null) return NotFound();
        db.NewsArticles.Remove(article);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private static Error NotFound() => Error.NotFound("news.not_found", "La noticia no existe.");
}
