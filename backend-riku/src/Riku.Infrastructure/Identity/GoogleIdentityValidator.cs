using Google.Apis.Auth;
using Microsoft.Extensions.Options;
using Riku.Application.Identity;

namespace Riku.Infrastructure.Identity;

/// <summary>Opciones del cliente web de Google. El ClientId se configura mediante Secret Manager o una variable segura.</summary>
public sealed class GoogleOptions
{
    public const string SectionName = "Google";
    public string ClientId { get; set; } = string.Empty;
}

/// <summary>Adaptador que valida la firma, audiencia, emisor y vencimiento de los ID tokens de Google.</summary>
public sealed class GoogleIdentityValidator(IOptions<GoogleOptions> options) : IGoogleIdentityValidator
{
    public bool IsConfigured => !string.IsNullOrWhiteSpace(options.Value.ClientId);

    public async Task<GoogleIdentity?> ValidateAsync(string credential, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!IsConfigured || string.IsNullOrWhiteSpace(credential))
        {
            return null;
        }

        try
        {
            var payload = await GoogleJsonWebSignature.ValidateAsync(credential, new GoogleJsonWebSignature.ValidationSettings
            {
                Audience = [options.Value.ClientId]
            });

            if (string.IsNullOrWhiteSpace(payload.Subject) || string.IsNullOrWhiteSpace(payload.Email) || payload.EmailVerified is not true)
            {
                return null;
            }

            return new GoogleIdentity(payload.Subject, payload.Email, payload.GivenName, payload.FamilyName, payload.Picture);
        }
        catch (InvalidJwtException)
        {
            return null;
        }
    }
}
