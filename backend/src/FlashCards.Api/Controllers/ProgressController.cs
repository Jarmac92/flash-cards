using FlashCards.Api.Progress.DTOs;
using FlashCards.Application.Progress.Commands.ResetProgress;
using FlashCards.Application.Progress.Commands.ReviewProgress;
using FlashCards.Application.Progress.Queries.PullProgress;
using FreeMediator;
using Microsoft.AspNetCore.Mvc;

namespace FlashCards.Api.Controllers;

[ApiController]
[Route("api/progress")]
public class ProgressController : ControllerBase
{
    private readonly IMediator _mediator;

    public ProgressController(
        IMediator mediator
    )
    {
        _mediator = mediator;
    }

    [HttpPost("pull")]
    public async Task<IActionResult> PullProgress([FromBody] PullProgressRequest request, CancellationToken ct)
    {
        var query = new PullProgressQuery(request.Ids);

        var result = await _mediator.Send(query, ct);

        return Ok(result);
    }

    [HttpPost("review")]
    public async Task<IActionResult> ReviewProgress([FromBody] ReviewProgressRequest request, CancellationToken ct)
    {
        var command = new ReviewProgressCommand(request.Progress);

        var result = await _mediator.Send(command, ct);

        return Ok(result);
    }

    [HttpPatch("reset")]
    public async Task<IActionResult> ResetProgress([FromBody] ResetProgressRequest request, CancellationToken ct)
    {
        var command = new ResetProgressCommand(request.DeckId, request.DeckListId, request.NextReview);

        var result = await _mediator.Send(command, ct);

        return Ok(result);
    }
}