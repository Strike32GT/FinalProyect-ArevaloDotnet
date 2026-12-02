using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Riku.Api.Http;
using Riku.Application.Common;
using Riku.Application.Identity;

namespace Riku.Api.Controllers;

[ApiController]
[Route("api/auth")]
[EnableRateLimiting(RateLimitPolicies.Authentication)]
[Tags("Identity")]
public sealed class AuthController(AuthService auth) : ControllerBase
{
    /// <summary>Expone el ClientId público para que la SPA inicialice Google Identity Services.</summary>
    [HttpGet("google/config")]
    [AllowAnonymous]
    public IActionResult GoogleConfiguration([FromServices] IGoogleIdentityValidator validator, [FromServices] Microsoft.Extensions.Options.IOptions<Riku.Infrastructure.Identity.GoogleOptions> options) =>
        validator.IsConfigured ? Ok(new { clientId = options.Value.ClientId }) : StatusCode(StatusCodes.Status503ServiceUnavailable, new ProblemDetails { Title = "Google no está configurado.", Status = StatusCodes.Status503ServiceUnavailable });

    /// <summary>Registra un visitante y devuelve su token de acceso.</summary>
    [HttpPost("register")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var result = await auth.RegisterAsync(request, cancellationToken);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : this.Problem(result.Error!);
    }

    /// <summary>Inicia sesión con correo y contraseña.</summary>
    [HttpPost("login")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await auth.LoginAsync(request, cancellationToken));

    /// <summary>Verifica un ID token emitido por Google y crea el JWT local de Riku.</summary>
    [HttpPost("google")]
    [AllowAnonymous]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> LoginWithGoogle(GoogleLoginRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await auth.LoginWithGoogleAsync(request, cancellationToken));
}

[ApiController]
[Route("api/me")]
[Authorize]
[Tags("Identity")]
public sealed class MeController(ProfileService profile) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<UserDto>> Get(CancellationToken cancellationToken) =>
        this.ToActionResult(await profile.GetAsync(cancellationToken));

    /// <summary>Actualiza nombres, apellidos y correo del usuario autenticado.</summary>
    [HttpPut]
    public async Task<ActionResult<UserDto>> Update(UpdateProfileRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await profile.UpdateAsync(request, cancellationToken));

    [HttpPut("password")]
    [EnableRateLimiting(RateLimitPolicies.Authentication)]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await profile.ChangePasswordAsync(request, cancellationToken));
}

[ApiController]
[Route("api/admin/users")]
[Authorize(Policy = AuthorizationPolicies.Administrator)]
[Tags("Administration")]
public sealed class AdminUsersController(UserAdminService users) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<UserDto>> List([FromQuery] UserQuery query, CancellationToken cancellationToken) =>
        users.ListAsync(query, cancellationToken);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<UserDto>> Get(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await users.GetAsync(id, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<UserDto>> Create(CreateUserRequest request, CancellationToken cancellationToken) =>
        this.ToCreatedResult(await users.CreateAsync(request, cancellationToken), nameof(Get), user => new { id = user.Id });

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UserDto>> Update(Guid id, UpdateUserRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await users.UpdateAsync(id, request, cancellationToken));

    /// <summary>Elimina físicamente una cuenta sin historial operativo.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await users.DeleteAsync(id, cancellationToken));
}
