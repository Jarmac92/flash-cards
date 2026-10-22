using FlashCards.Application.Interfaces;
using FlashCards.Domain.Entities;
using FreeMediator;

namespace FlashCards.Application.Progress.Queries.PullProgress;

public class PullProgressQueryHandler
    : IRequestHandler<PullProgressQuery, IReadOnlyList<CardProgress>>
{
    private readonly IProgressRepository _progressRepository;

    public PullProgressQueryHandler(
        IProgressRepository progressRepository
    )
    {
        _progressRepository = progressRepository;
    }
    public async Task<IReadOnlyList<CardProgress>> Handle(
        PullProgressQuery request,
        CancellationToken ct)
    {
        var progressIds = request.Ids.ToArray();

        return await _progressRepository.GetCardProgressAsync(progressIds, ct);
    }
}