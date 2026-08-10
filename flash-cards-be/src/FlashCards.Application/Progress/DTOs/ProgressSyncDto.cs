using FlashCards.Domain.Entities;

namespace FlashCards.Application.Progress.DTOs;

public class ProgressSyncDto
{
    public CardProgress[] Progresses {get;set;} = [];
    public long? Sequence { get; set; }
}