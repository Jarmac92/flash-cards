namespace FlashCards.Application.Common.Exceptions;

public class UpdateFailedException : Exception
{
    public UpdateFailedException(string message)
        : base(message)
    {
    }
}