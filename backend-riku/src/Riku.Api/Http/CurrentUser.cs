using Riku.Application.Abstractions;
using Riku.Domain.Identity;
using Riku.Infrastructure.Identity;

namespace Riku.Api.Http;

public sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Guid? UserId =>
        Guid.TryParse(accessor.HttpContext?.User.FindFirst(RikuClaimTypes.Subject)?.Value, out var id) ? id : null;

    public bool IsAuthenticated => accessor.HttpContext?.User.Identity?.IsAuthenticated == true;

    public bool IsAdministrator => accessor.HttpContext?.User.IsInRole(RoleNames.Administrator) == true;
}
