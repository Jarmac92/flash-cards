using FlashCards.Domain.Entities;

namespace FlashCards.Api.Progress.DTOs;

public class ReviewProgressRequest
{
    public required CardProgress progress;
}