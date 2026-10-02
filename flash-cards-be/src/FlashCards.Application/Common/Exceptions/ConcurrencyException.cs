namespace FlashCards.Application.Common.Exceptions;

public class ConcurrencyException : Exception
{
    public ConcurrencyException(Exception? innerException = null)
        : base("a concurrency conflict occurred.", innerException)
    { }
}