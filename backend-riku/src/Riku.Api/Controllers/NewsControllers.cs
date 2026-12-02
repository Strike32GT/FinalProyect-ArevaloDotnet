using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Riku.Api.Http;
using Riku.Application.Administration;
using Riku.Application.Common;

namespace Riku.Api.Controllers;

[ApiController]
[Route("api/news")]
[AllowAnonymous]
[Tags("News")]
public sealed class NewsController(NewsService news) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<NewsArticleDto>> List([FromQuery] NewsQuery query, CancellationToken cancellationToken) =>
        news.ListAsync(query, includeUnpublished: false, cancellationToken);
}

[ApiController]
[Route("api/admin/news")]
[Authorize(Policy = AuthorizationPolicies.Administrator)]
[Tags("Administration")]
public sealed class AdminNewsController(NewsService news) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<NewsArticleDto>> List([FromQuery] NewsQuery query, CancellationToken cancellationToken) =>
        news.ListAsync(query, includeUnpublished: true, cancellationToken);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<NewsArticleDto>> Get(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await news.GetAsync(id, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<NewsArticleDto>> Create(NewsUpsertRequest request, CancellationToken cancellationToken) =>
        this.ToCreatedResult(await news.CreateAsync(request, cancellationToken), nameof(Get), article => new { id = article.Id });

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<NewsArticleDto>> Update(Guid id, NewsUpsertRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await news.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await news.DeleteAsync(id, cancellationToken));
}
