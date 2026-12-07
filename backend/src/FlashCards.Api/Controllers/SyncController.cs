using FlashCards.Api.Sync.DTOs;
using FlashCards.Application.Sync.Queries.GetChanges;
using FlashCards.Application.Sync.Queries.GetFullSync;
using FlashCards.Application.Sync.Queries.GetSyncHealth;
using FreeMediator;
using Microsoft.AspNetCore.Mvc;

namespace FlashCards.Api.Controllers;

[ApiController]
[Route("api/sync")]
public class SyncController : ControllerBase
{
    private readonly IMediator _mediator;

    public SyncController(
        IMediator mediator
    ){
        _mediator = mediator;   
    }

    [HttpPost("health")]
    public async Task<IActionResult> Health([FromBody] HealthCheckRequest request, CancellationToken ct)
    {
        var query = new GetSyncHealthQuery(request.CurrentSequence);

        var result = await _mediator.Send(query, ct);

        return Ok(result);
    }

    [HttpPost("changes")]
    public async Task<IActionResult> Changes([FromBody] HealthCheckRequest request, CancellationToken ct)
    {
        var query = new GetChangesQuery(request.CurrentSequence);

        var result = await _mediator.Send(query, ct);

        return Ok(result);
    }

    [HttpGet("full")]
    public async Task<IActionResult> FullSync(CancellationToken ct)
    {
        var query = new GetFullSyncQuery();

        var result = await _mediator.Send(query, ct);

        return Ok(result);
    }
}