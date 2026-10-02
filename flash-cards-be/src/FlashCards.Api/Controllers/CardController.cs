using FlashCards.Api.Cards.DTOs;
using FlashCards.Application.Cards.Commands.CreateCard;
using FlashCards.Application.Cards.Commands.DeleteCard;
using FlashCards.Application.Cards.Commands.EditCard;
using FlashCards.Application.Cards.Commands.RestoreCard;
using FlashCards.Application.Cards.Queries.PullCards;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace FlashCards.Api.Controllers;

[ApiController]
[Route("api/card")]
public class CardController : ControllerBase
{
    private readonly IMediator _mediator;

    public CardController(
        IMediator mediator
    ){
        _mediator = mediator;   
    }

    [HttpPost("pull")]
    public async Task<IActionResult> PullCards([FromBody] PullCardsRequest request, CancellationToken ct)
    {
        var query = new PullCardsQuery(request.Ids, request.DeckIds);

        var result = await _mediator.Send(query, ct);

        return Ok(result);
    }

    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] CardRequest request, CancellationToken ct)
    {
        var command = new CreateCardCommand(request.Card, request.Blocks, request.DeckCards);

        var result = await _mediator.Send(command, ct);

        return Ok(result);
    }

    [HttpPatch("edit")]
    public async Task<IActionResult> Edit([FromBody] CardRequest request, CancellationToken ct)
    {
        var command = new EditCardCommand(request.Card, request.Blocks, request.DeckCards);

        var result = await _mediator.Send(command, ct);

        return Ok(result);
    }

    [HttpPatch("delete")]
    public async Task<IActionResult> Delete([FromBody] DeleteCardRequest request, CancellationToken ct)
    {
        var command = new DeleteCardCommand(request.Items);

        var result = await _mediator.Send(command, ct);

        return Ok(result);
    }

    [HttpPatch("restore")]
    public async Task<IActionResult> Restore([FromBody] CardRequest request, CancellationToken ct)
    {
        var command = new RestoreCardCommand(request.Card, request.Blocks, request.DeckCards);

        var result = await _mediator.Send(command, ct);

        return Ok(result);
    }
}