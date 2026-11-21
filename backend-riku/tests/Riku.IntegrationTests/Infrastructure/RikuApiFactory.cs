using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Riku.Application.Identity;
using Testcontainers.MsSql;

namespace Riku.IntegrationTests.Infrastructure;

/// <summary>
/// Levanta la API completa contra un SQL Server real en Docker, aplica migraciones
/// y crea el administrador inicial.
/// </summary>
public sealed class RikuApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminEmail = "admin@riku.test";
    public const string AdminPassword = "Admin-Riku-Test-2026!";

    public static readonly JsonSerializerOptions Json = CreateJsonOptions();

    private readonly MsSqlContainer _sqlServer = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    public async Task InitializeAsync() => await _sqlServer.StartAsync();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _sqlServer.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Riku", _sqlServer.GetConnectionString().Replace("Database=master", "Database=RikuTests"));
        builder.UseSetting("Jwt:SigningKey", "integration-tests-signing-key-with-more-than-32-bytes");
        builder.UseSetting("Database:ApplyMigrationsOnStartup", "true");
        builder.UseSetting("Database:SeedDemoData", "false");
        builder.UseSetting("Database:AdminEmail", AdminEmail);
        builder.UseSetting("Database:AdminPassword", AdminPassword);
        builder.UseSetting("Reservations:ExpirationWorkerEnabled", "false");
        builder.UseSetting("Ticketing:RequireVisitDate", "false");
        builder.UseSetting("RateLimiting:GlobalPermitPerMinute", "100000");
        builder.UseSetting("RateLimiting:AuthenticationPermitPerMinute", "100000");
    }

    public async Task<HttpClient> CreateAdminClientAsync() => await CreateAuthenticatedClientAsync(AdminEmail, AdminPassword);

    public async Task<(HttpClient Client, AuthResponse Auth)> CreateVisitorAsync()
    {
        var client = CreateClient();
        var email = $"visitor-{Guid.NewGuid():N}@riku.test";
        var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, "Visitante-2026!", "Ana", "Prueba"), Json);
        response.EnsureSuccessStatusCode();
        var auth = (await response.Content.ReadFromJsonAsync<AuthResponse>(Json))!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return (client, auth);
    }

    public async Task<HttpClient> CreateAuthenticatedClientAsync(string email, string password)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password), Json);
        response.EnsureSuccessStatusCode();
        var auth = (await response.Content.ReadFromJsonAsync<AuthResponse>(Json))!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return client;
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<RikuApiFactory>
{
    public const string Name = "Riku API";
}
