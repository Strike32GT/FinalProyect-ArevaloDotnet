using System.ComponentModel.DataAnnotations;
using Riku.Domain.Catalog;

namespace Riku.Application.Catalog;

public sealed record MuseumQuery(
    string? Search = null,
    MuseumType? Type = null,
    string? District = null,
    string? City = null,
    bool? IsActive = null,
    int Page = 1,
    int PageSize = 20);

public sealed record MuseumUpsertRequest(
    [Required, MaxLength(200)] string Name,
    [MaxLength(220)] string? Slug,
    [Required] MuseumType MuseumType,
    [Required, MaxLength(4000)] string Description,
    [Required, MaxLength(300)] string Address,
    [Required, MaxLength(100)] string District,
    [Required, MaxLength(100)] string City,
    [Range(-90, 90)] decimal? Latitude,
    [Range(-180, 180)] decimal? Longitude,
    bool IsActive = true);

public sealed record AddMuseumImageRequest(
    [Required, Url, MaxLength(2048)] string Url,
    [Required, MaxLength(250)] string AltText,
    bool IsCover = false);

public sealed record OpeningHourRequest(DayOfWeek DayOfWeek, TimeOnly? OpensAt, TimeOnly? ClosesAt, bool IsClosed);

public sealed record ReplaceOpeningHoursRequest([Required, MaxLength(7)] IReadOnlyList<OpeningHourRequest> Days);

public sealed record MuseumSummaryDto(
    Guid Id,
    string Name,
    string Slug,
    MuseumType MuseumType,
    string Description,
    string Address,
    string District,
    string City,
    string? CoverImageUrl,
    bool IsActive,
    DateTime CreatedAt);

public sealed record MuseumImageDto(Guid Id, string Url, string AltText, int DisplayOrder, bool IsCover);

public sealed record OpeningHourDto(DayOfWeek DayOfWeek, TimeOnly? OpensAt, TimeOnly? ClosesAt, bool IsClosed);

public sealed record MuseumDetailDto(
    Guid Id,
    string Name,
    string Slug,
    MuseumType MuseumType,
    string Description,
    string Address,
    string District,
    string City,
    decimal? Latitude,
    decimal? Longitude,
    bool IsActive,
    DateTime CreatedAt,
    IReadOnlyList<MuseumImageDto> Images,
    IReadOnlyList<OpeningHourDto> OpeningHours)
{
    public static MuseumDetailDto From(Museum museum) => new(
        museum.Id,
        museum.Name,
        museum.Slug,
        museum.MuseumType,
        museum.Description,
        museum.Address,
        museum.District,
        museum.City,
        museum.Latitude,
        museum.Longitude,
        museum.IsActive,
        museum.CreatedAt,
        museum.Images.OrderBy(image => image.DisplayOrder)
            .Select(image => new MuseumImageDto(image.Id, image.Url, image.AltText, image.DisplayOrder, image.IsCover))
            .ToList(),
        museum.OpeningHours.OrderBy(hour => ((int)hour.DayOfWeek + 6) % 7)
            .Select(hour => new OpeningHourDto(hour.DayOfWeek, hour.OpensAt, hour.ClosesAt, hour.IsClosed))
            .ToList());
}
