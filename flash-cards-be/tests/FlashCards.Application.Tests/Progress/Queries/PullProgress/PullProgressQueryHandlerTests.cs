using FlashCards.Application.Interfaces;
using FlashCards.Application.Progress.Queries.PullProgress;
using FlashCards.Application.Tests.TestData;
using Moq;

namespace FlashCards.Application.Tests.Progress.Queries.PullProgress;

public class PullProgressQueryHandlerTests
{
    private readonly Mock<IProgressRepository> _progressRepository = new();
    private PullProgressQueryHandler Handler => new(
        _progressRepository.Object
    );

    [Fact]
    public async Task Should_Return_Progress()
    {
        var id = Guid.NewGuid();
        var id2 = Guid.NewGuid();
        var id3 = Guid.NewGuid();

        var progress = ProgressFactory.ValidProgress(id: id);
        var progress2 = ProgressFactory.ValidProgress(id: id2);
        var progress3 = ProgressFactory.ValidProgress(id: id3);

        _progressRepository
            .Setup(x => x.GetCardProgressAsync(
                It.Is<Guid[]>(ids => ids.SequenceEqual(new[] { id, id2, id3 })),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([progress, progress2, progress3]);

        var query = new PullProgressQuery([id, id2, id3]);

        var result = await Handler.Handle(query, CancellationToken.None);

        Assert.Equal(3, result.Count);
        Assert.Contains(result, item => item.Id == progress.Id);
        Assert.Contains(result, item => item.Id == progress2.Id);
        Assert.Contains(result, item => item.Id == progress3.Id);
    }
}