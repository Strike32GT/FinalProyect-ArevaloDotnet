using Microsoft.EntityFrameworkCore;
using Riku.Application.Abstractions;
using Riku.Application.Common;
using Riku.Domain.Catalog;
using Riku.Domain.Common;

namespace Riku.Application.Catalog;

/// <summary>Consultas y administración del catálogo de museos.</summary>
public sealed class MuseumService(IRikuDbContext db, IClock clock)
{
    public async Task<PagedResult<MuseumSummaryDto>> ListAsync(MuseumQuery query, bool includeInactive, CancellationToken cancellationToken)
    {
        var museums = db.Museums.AsNoTracking();

        if (!includeInactive)
        {
            museums = museums.Where(museum => museum.IsActive);
        }
        else if (query.IsActive is { } isActive)
        {
            museums = museums.Where(museum => museum.IsActive == isActive);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            museums = museums.Where(museum => museum.Name.Contains(search) || museum.Description.Contains(search) || museum.District.Contains(search));
        }

        if (query.Type is { } type)
        {
            museums = museums.Where(museum => museum.MuseumType == type);
        }

        if (!string.IsNullOrWhiteSpace(query.District))
        {
            museums = museums.Where(museum => museum.District == query.District.Trim());
        }

        if (!string.IsNullOrWhiteSpace(query.City))
        {
            museums = museums.Where(museum => museum.City == query.City.Trim());
        }

        return await museums
            .OrderBy(museum => museum.Name)
            .Select(museum => new MuseumSummaryDto(
                museum.Id,
                museum.Name,
                museum.Slug,
                museum.MuseumType,
                museum.Description,
                museum.Address,
                museum.District,
                museum.City,
                museum.Images.OrderByDescending(image => image.IsCover).ThenBy(image => image.DisplayOrder).Select(image => image.Url).FirstOrDefault(),
                museum.IsActive,
                museum.CreatedAt))
            .ToPagedResultAsync(new PageRequest(query.Page, query.PageSize), cancellationToken);
    }

    public async Task<IReadOnlyList<string>> ListDistrictsAsync(CancellationToken cancellationToken) =>
        await db.Museums.AsNoTracking()
            .Where(museum => museum.IsActive)
            .Select(museum => museum.District)
            .Distinct()
            .OrderBy(district => district)
            .ToListAsync(cancellationToken);

    /// <summary>Busca por identificador o por slug.</summary>
    public async Task<Result<MuseumDetailDto>> GetAsync(string idOrSlug, bool includeInactive, CancellationToken cancellationToken)
    {
        var museums = db.Museums.AsNoTracking().Include(museum => museum.Images).Include(museum => museum.OpeningHours);
        var museum = Guid.TryParse(idOrSlug, out var id)
            ? await museums.FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
            : await museums.FirstOrDefaultAsync(item => item.Slug == idOrSlug.ToLower(), cancellationToken);

        if (museum is null || (!includeInactive && !museum.IsActive))
        {
            return MuseumNotFound();
        }

        return MuseumDetailDto.From(museum);
    }

    public async Task<Result<MuseumDetailDto>> CreateAsync(MuseumUpsertRequest request, CancellationToken cancellationToken)
    {
        var museum = Museum.Create(ToDetails(request), clock.UtcNow);
        museum.SetActive(request.IsActive);

        if (string.IsNullOrEmpty(museum.Slug))
        {
            return Error.Validation("museum.invalid_slug", "El nombre o slug debe contener letras o números.");
        }

        if (await db.Museums.AnyAsync(item => item.Slug == museum.Slug, cancellationToken))
        {
            return SlugTaken(museum.Slug);
        }

        db.Museums.Add(museum);
        await db.SaveChangesAsync(cancellationToken);
        return MuseumDetailDto.From(museum);
    }

    public async Task<Result<MuseumDetailDto>> UpdateAsync(Guid id, MuseumUpsertRequest request, CancellationToken cancellationToken)
    {
        var museum = await LoadAsync(id, cancellationToken);
        if (museum is null)
        {
            return MuseumNotFound();
        }

        museum.Update(ToDetails(request));
        museum.SetActive(request.IsActive);

        if (string.IsNullOrEmpty(museum.Slug))
        {
            return Error.Validation("museum.invalid_slug", "El nombre o slug debe contener letras o números.");
        }

        if (await db.Museums.AnyAsync(item => item.Slug == museum.Slug && item.Id != id, cancellationToken))
        {
            return SlugTaken(museum.Slug);
        }

        await db.SaveChangesAsync(cancellationToken);
        return MuseumDetailDto.From(museum);
    }

    /// <summary>Un museo se desactiva para conservar sesiones, reservas y boletos históricos.</summary>
    public async Task<Result> DeactivateAsync(Guid id, CancellationToken cancellationToken)
    {
        var museum = await db.Museums.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (museum is null)
        {
            return MuseumNotFound();
        }

        museum.SetActive(false);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<MuseumDetailDto>> AddImageAsync(Guid id, AddMuseumImageRequest request, CancellationToken cancellationToken)
    {
        var museum = await LoadAsync(id, cancellationToken);
        if (museum is null)
        {
            return MuseumNotFound();
        }

        var image = museum.AddImage(request.Url, request.AltText, request.IsCover);
        db.MuseumImages.Add(image);
        await db.SaveChangesAsync(cancellationToken);
        return MuseumDetailDto.From(museum);
    }

    public async Task<Result> RemoveImageAsync(Guid id, Guid imageId, CancellationToken cancellationToken)
    {
        var museum = await LoadAsync(id, cancellationToken);
        if (museum is null)
        {
            return MuseumNotFound();
        }

        var result = museum.RemoveImage(imageId);
        if (result.IsFailure)
        {
            return result;
        }

        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<MuseumDetailDto>> ReplaceOpeningHoursAsync(Guid id, ReplaceOpeningHoursRequest request, CancellationToken cancellationToken)
    {
        var museum = await LoadAsync(id, cancellationToken);
        if (museum is null)
        {
            return MuseumNotFound();
        }

        var previous = museum.OpeningHours.ToList();
        var result = museum.ReplaceOpeningHours(request.Days
            .Select(day => new OpeningHourDefinition(day.DayOfWeek, day.OpensAt, day.ClosesAt, day.IsClosed))
            .ToList());

        if (result.IsFailure)
        {
            return result.Error!;
        }

        db.OpeningHours.RemoveRange(previous);
        db.OpeningHours.AddRange(museum.OpeningHours);
        await db.SaveChangesAsync(cancellationToken);
        return MuseumDetailDto.From(museum);
    }

    private Task<Museum?> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        db.Museums
            .Include(museum => museum.Images)
            .Include(museum => museum.OpeningHours)
            .FirstOrDefaultAsync(museum => museum.Id == id, cancellationToken);

    private static MuseumDetails ToDetails(MuseumUpsertRequest request) => new(
        request.Name,
        request.Slug,
        request.MuseumType,
        request.Description,
        request.Address,
        request.District,
        request.City,
        request.Latitude,
        request.Longitude);

    private static Error MuseumNotFound() => Error.NotFound("museum.not_found", "El museo no existe.");

    private static Error SlugTaken(string slug) => Error.Conflict("museum.slug_taken", $"Ya existe un museo con el identificador '{slug}'.");
}
