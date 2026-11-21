using System.Globalization;
using System.Text;
using Riku.Domain.Common;

namespace Riku.Domain.Catalog;

public enum MuseumType
{
    National,
    Private
}

public sealed class Museum
{
    private readonly List<MuseumImage> _images = [];
    private readonly List<OpeningHour> _openingHours = [];

    private Museum()
    {
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public MuseumType MuseumType { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public string Address { get; private set; } = string.Empty;
    public string District { get; private set; } = string.Empty;
    public string City { get; private set; } = string.Empty;
    public decimal? Latitude { get; private set; }
    public decimal? Longitude { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public IReadOnlyCollection<MuseumImage> Images => _images;
    public IReadOnlyCollection<OpeningHour> OpeningHours => _openingHours;

    public static Museum Create(MuseumDetails details, DateTime utcNow)
    {
        var museum = new Museum { Id = Guid.NewGuid(), CreatedAt = utcNow, IsActive = true };
        museum.Update(details);
        return museum;
    }

    public void Update(MuseumDetails details)
    {
        Name = details.Name.Trim();
        Slug = string.IsNullOrWhiteSpace(details.Slug) ? CreateSlug(details.Name) : CreateSlug(details.Slug);
        MuseumType = details.MuseumType;
        Description = details.Description.Trim();
        Address = details.Address.Trim();
        District = details.District.Trim();
        City = details.City.Trim();
        Latitude = details.Latitude;
        Longitude = details.Longitude;
    }

    public void SetActive(bool isActive) => IsActive = isActive;

    public MuseumImage AddImage(string url, string altText, bool isCover)
    {
        if (isCover || _images.Count == 0)
        {
            foreach (var image in _images)
            {
                image.SetCover(false);
            }

            isCover = true;
        }

        var displayOrder = _images.Count == 0 ? 1 : _images.Max(image => image.DisplayOrder) + 1;
        var created = new MuseumImage(Id, url.Trim(), altText.Trim(), displayOrder, isCover);
        _images.Add(created);
        return created;
    }

    public Result RemoveImage(Guid imageId)
    {
        var image = _images.FirstOrDefault(item => item.Id == imageId);
        if (image is null)
        {
            return Error.NotFound("museum.image_not_found", "La imagen no pertenece al museo.");
        }

        _images.Remove(image);
        if (image.IsCover && _images.Count > 0)
        {
            _images.OrderBy(item => item.DisplayOrder).First().SetCover(true);
        }

        return Result.Success();
    }

    /// <summary>Reemplaza el horario semanal. Cada día puede aparecer una sola vez.</summary>
    public Result ReplaceOpeningHours(IReadOnlyCollection<OpeningHourDefinition> definitions)
    {
        if (definitions.Select(item => item.DayOfWeek).Distinct().Count() != definitions.Count)
        {
            return Error.Validation("museum.duplicated_day", "Cada día de la semana solo puede registrarse una vez.");
        }

        foreach (var definition in definitions)
        {
            if (!definition.IsClosed && (definition.OpensAt is null || definition.ClosesAt is null || definition.OpensAt >= definition.ClosesAt))
            {
                return Error.Validation("museum.invalid_hours", $"El horario de {definition.DayOfWeek} no es válido.");
            }
        }

        _openingHours.Clear();
        _openingHours.AddRange(definitions.Select(definition => new OpeningHour(
            Id,
            definition.DayOfWeek,
            definition.IsClosed ? null : definition.OpensAt,
            definition.IsClosed ? null : definition.ClosesAt,
            definition.IsClosed)));
        return Result.Success();
    }

    public static string CreateSlug(string value)
    {
        var normalized = value.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        var previousDash = false;

        foreach (var character in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsAsciiLetterOrDigit(character))
            {
                builder.Append(character);
                previousDash = false;
            }
            else if (!previousDash && builder.Length > 0)
            {
                builder.Append('-');
                previousDash = true;
            }
        }

        return builder.ToString().TrimEnd('-');
    }
}

public sealed record MuseumDetails(
    string Name,
    string? Slug,
    MuseumType MuseumType,
    string Description,
    string Address,
    string District,
    string City,
    decimal? Latitude,
    decimal? Longitude);

public sealed record OpeningHourDefinition(DayOfWeek DayOfWeek, TimeOnly? OpensAt, TimeOnly? ClosesAt, bool IsClosed);

public sealed class MuseumImage
{
    private MuseumImage()
    {
    }

    internal MuseumImage(Guid museumId, string url, string altText, int displayOrder, bool isCover)
    {
        Id = Guid.NewGuid();
        MuseumId = museumId;
        Url = url;
        AltText = altText;
        DisplayOrder = displayOrder;
        IsCover = isCover;
    }

    public Guid Id { get; private set; }
    public Guid MuseumId { get; private set; }
    public string Url { get; private set; } = string.Empty;
    public string AltText { get; private set; } = string.Empty;
    public int DisplayOrder { get; private set; }
    public bool IsCover { get; private set; }

    internal void SetCover(bool isCover) => IsCover = isCover;
}

public sealed class OpeningHour
{
    private OpeningHour()
    {
    }

    internal OpeningHour(Guid museumId, DayOfWeek dayOfWeek, TimeOnly? opensAt, TimeOnly? closesAt, bool isClosed)
    {
        Id = Guid.NewGuid();
        MuseumId = museumId;
        DayOfWeek = dayOfWeek;
        OpensAt = opensAt;
        ClosesAt = closesAt;
        IsClosed = isClosed;
    }

    public Guid Id { get; private set; }
    public Guid MuseumId { get; private set; }
    public DayOfWeek DayOfWeek { get; private set; }
    public TimeOnly? OpensAt { get; private set; }
    public TimeOnly? ClosesAt { get; private set; }
    public bool IsClosed { get; private set; }
}
