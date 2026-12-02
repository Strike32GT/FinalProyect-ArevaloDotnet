using System.Net;
using System.Net.Http.Json;
using Riku.Application.Administration;
using Riku.Application.Catalog;
using Riku.Application.Common;
using Riku.Application.Identity;
using Riku.Domain.Catalog;
using Riku.Domain.Identity;
using Riku.IntegrationTests.Infrastructure;

namespace Riku.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class IdentityAndAdministrationTests(RikuApiFactory factory)
{
    private static readonly System.Text.Json.JsonSerializerOptions Json = RikuApiFactory.Json;

    [Fact]
    public async Task Health_endpoints_report_ready_database()
    {
        var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/ready")).StatusCode);
    }

    [Fact]
    public async Task Register_rejects_duplicated_email_and_login_rejects_wrong_password()
    {
        var client = factory.CreateClient();
        var email = $"dup-{Guid.NewGuid():N}@riku.test";
        var request = new RegisterRequest(email, "Visitante-2026!", "Luis", "Quispe");

        var created = await client.PostAsJsonAsync("/api/auth/register", request, Json);
        var duplicated = await client.PostAsJsonAsync("/api/auth/register", request with { Email = email.ToUpperInvariant() }, Json);
        var wrongPassword = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "incorrecta-123"), Json);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var auth = await created.Content.ReadFromJsonAsync<AuthResponse>(Json);
        Assert.Equal([RoleNames.Visitor], auth!.User.Roles);
        Assert.Equal(HttpStatusCode.Conflict, duplicated.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
    }

    [Fact]
    public async Task Invalid_payload_returns_validation_problem()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/register", new RegisterRequest("no-es-correo", "corta", "", ""), Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
    }

    [Fact]
    public async Task Visitor_cannot_use_administration_endpoints()
    {
        var (visitor, _) = await factory.CreateVisitorAsync();

        Assert.Equal(HttpStatusCode.Forbidden, (await visitor.GetAsync("/api/admin/dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync("/api/reservations/mine")).StatusCode);
    }

    [Fact]
    public async Task Profile_can_be_updated_by_the_visitor()
    {
        var (visitor, auth) = await factory.CreateVisitorAsync();
        var newEmail = $"nuevo-{Guid.NewGuid():N}@riku.test";

        var response = await visitor.PutAsJsonAsync("/api/me", new UpdateProfileRequest("Lucía", "Ramos", newEmail), Json);
        var updated = await response.Content.ReadFromJsonAsync<UserDto>(Json);

        Assert.Equal(auth.User.Id, updated!.Id);
        Assert.Equal("Lucía Ramos", updated.FullName);
        Assert.Equal(newEmail, updated.Email);
    }

    [Fact]
    public async Task Deleted_user_token_is_rejected_immediately()
    {
        var admin = await factory.CreateAdminClientAsync();
        var (visitor, auth) = await factory.CreateVisitorAsync();
        Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync("/api/me")).StatusCode);

        var deactivate = await admin.DeleteAsync($"/api/admin/users/{auth.User.Id}");

        Assert.Equal(HttpStatusCode.NoContent, deactivate.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync("/api/me")).StatusCode);
    }

    [Fact]
    public async Task Admin_changes_are_audited_and_dashboard_is_available()
    {
        var admin = await factory.CreateAdminClientAsync();
        var created = await admin.PostAsJsonAsync("/api/admin/museums", new MuseumUpsertRequest(
            $"Museo Auditoría {Guid.NewGuid():N}", null, MuseumType.Private, "Prueba de auditoría.", "Jr. Prueba 1", "Barranco", "Lima", null, null), Json);
        var museum = (await created.Content.ReadFromJsonAsync<MuseumDetailDto>(Json))!;

        var logs = await admin.GetFromJsonAsync<PagedResult<AuditLogDto>>("/api/admin/audit-logs?entityName=Museum&pageSize=100", Json);
        var dashboard = await admin.GetFromJsonAsync<DashboardAnalyticsDto>("/api/admin/dashboard", Json);

        Assert.Contains(logs!.Items, log => log.EntityId == museum.Id.ToString() && log.Action == "Added" && log.UserEmail == RikuApiFactory.AdminEmail);
        Assert.Equal(30, dashboard!.Period.Days);
        Assert.Contains(dashboard.Modules, module => module.Scope == "museums" && module.Secondary.Current >= 1);
    }

    [Theory]
    [InlineData("/api/admin/dashboard?days=7")]
    [InlineData("/api/admin/analytics/museums?days=30")]
    [InlineData("/api/admin/analytics/sessions?days=30")]
    [InlineData("/api/admin/analytics/prices?days=30")]
    [InlineData("/api/admin/analytics/reservations?days=30")]
    [InlineData("/api/admin/analytics/users?days=90")]
    public async Task Analytics_endpoints_return_period_data_for_administrator(string path)
    {
        var response = await (await factory.CreateAdminClientAsync()).GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType!.MediaType);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(14)]
    [InlineData(365)]
    public async Task Analytics_rejects_unsupported_periods_with_problem_details(int days)
    {
        var response = await (await factory.CreateAdminClientAsync()).GetAsync($"/api/admin/analytics/museums?days={days}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
    }

    [Fact]
    public async Task Museum_can_be_found_by_slug_and_is_hidden_once_deactivated()
    {
        var admin = await factory.CreateAdminClientAsync();
        var name = $"Museo Slug {Guid.NewGuid():N}";
        var museum = (await (await admin.PostAsJsonAsync("/api/admin/museums", new MuseumUpsertRequest(
            name, null, MuseumType.National, "Detalle.", "Av. Uno 1", "Lince", "Lima", null, null), Json)).Content.ReadFromJsonAsync<MuseumDetailDto>(Json))!;
        var anonymous = factory.CreateClient();

        var bySlug = await anonymous.GetFromJsonAsync<MuseumDetailDto>($"/api/museums/{museum.Slug}", Json);
        Assert.Equal(museum.Id, bySlug!.Id);

        await admin.DeleteAsync($"/api/admin/museums/{museum.Id}");

        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync($"/api/museums/{museum.Id}")).StatusCode);
    }
}
