using FlashCards.Api.DeckCards.DTOs;
using FlashCards.Api.Decks.DTOs;
using FlashCards.Application.Decks.Commands.AddDeckCards;
using FlashCards.Application.Decks.Commands.CreateDeck;
using FlashCards.Application.Decks.Commands.DeleteDeck;
using FlashCards.Application.Decks.Commands.EditDeckCards;
using FlashCards.Application.Decks.Commands.EditDeck;
using FlashCards.Application.Decks.Queries.PullDecks;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using FlashCards.Application.Decks.Commands.DeleteDeckCards;
using FlashCards.Application.Decks.Commands.RestoreDeck;

namespace FlashCards.Api.Controllers;

[ApiController]
[Route("api/deck")]
public class DeckController : ControllerBase
{
    private readonly IMediator _mediator;

    public DeckController(
        IMediator mediator
    )
    {
        _mediator = mediator;
    }

    [HttpPost("pull")]
    public async Task<IActionResult> PullDecks([FromBody] PullDecksRequest request, CancellationToken ct)
    {
        var query = new PullDecksQuery(request.Ids);

        var result = await _mediator.Send(query, ct);

        return Ok(result);
    }

    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] DeckRequest request, CancellationToken ct)
    {
        var command = new CreateDeckCommand(request.Deck, request.DeckCards, request.DeckChildren);

        var result = await _mediator.Send(command, ct);

        return Ok(result);
    }

    [HttpPatch("edit")]
    public async Task<IActionResult> Edit([FromBody] DeckRequest request, CancellationToken ct)
    {
        var command = new EditDeckCommand(request.Deck, request.DeckCards, request.DeckChildren);

        var result = await _mediator.Send(command, ct);

        return Ok(result);
    }

    [HttpPatch("delete")]
    public async Task<IActionResult> Delete([FromBody] DeleteDeckRequest request, CancellationToken ct)
    {
        var command = new DeleteDeckCommand(request.Items);

        var result = await _mediator.Send(command, ct);

        return Ok(result);
    }

    [HttpPatch("restore")]
    public async Task<IActionResult> Restore([FromBody] DeckRequest request, CancellationToken ct)
    {
        var command = new RestoreDeckCommand(request.Deck, request.DeckCards, request.DeckChildren);

        var result = await _mediator.Send(command, ct);

        return Ok(result);
    }

    // [HttpPost("{deckId:guid}/cards")]
    // public async Task<IActionResult> AddDeckCards(
    //     Guid deckId,
    //     [FromBody] DeckCardsRequest request,
    //     CancellationToken ct)
    // {
    //     var command = new AddDeckCardsCommand(request.DeckCards, deckId);

    //     var result = await _mediator.Send(command, ct);

    //     return Ok(result);
    // }

    // [HttpPatch("{deckId:guid}/cards")]
    // public async Task<IActionResult> EditDeckCards(
    //     Guid deckId,
    //     [FromBody] DeckCardsRequest request,
    //     CancellationToken ct)
    // {
    //     var command = new EditDeckCardsCommand(request.DeckCards, deckId);

    //     var result = await _mediator.Send(command, ct);

    //     return Ok(result);
    // }

    // [HttpDelete("{deckId:guid}/cards")]
    // public async Task<IActionResult> DeleteDeckCards(
    //     Guid deckId,
    //     [FromBody] DeleteDeckCardsRequest request,
    //     CancellationToken ct)
    // {
    //     var command = new DeleteDeckCardsCommand(request.CardIds, deckId);

    //     var result = await _mediator.Send(command, ct);

    //     return Ok(result);
    // }
}