namespace Riku.Domain.Administration;

/// <summary>Noticia editorial visible en el portal público cuando está publicada.</summary>
public sealed class NewsArticle
{
    private NewsArticle() { }

    private NewsArticle(string title, string summary, string imageUrl, DateTime publishedAt, bool isPublished, DateTime utcNow)
    {
        Id = Guid.NewGuid();
        Update(title, summary, imageUrl, publishedAt, isPublished, utcNow);
        CreatedAt = utcNow;
    }

    public Guid Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Summary { get; private set; } = string.Empty;
    public string ImageUrl { get; private set; } = string.Empty;
    public DateTime PublishedAt { get; private set; }
    public bool IsPublished { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public static NewsArticle Create(string title, string summary, string imageUrl, DateTime publishedAt, bool isPublished, DateTime utcNow) =>
        new(title, summary, imageUrl, publishedAt, isPublished, utcNow);

    public void Update(string title, string summary, string imageUrl, DateTime publishedAt, bool isPublished, DateTime utcNow)
    {
        Title = title.Trim();
        Summary = summary.Trim();
        ImageUrl = imageUrl.Trim();
        PublishedAt = publishedAt;
        IsPublished = isPublished;
        UpdatedAt = utcNow;
    }
}
