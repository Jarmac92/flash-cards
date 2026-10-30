namespace FlashCards.Application.Common.Exceptions;

public abstract class ConflictException : Exception
{
    public abstract object? ServerValue { get; }

    protected ConflictException(string message)
        : base(message)
    { }
}

public sealed class ConflictException<T> : ConflictException
{
    public T Value { get; }

    public override object? ServerValue => Value;

    public ConflictException(
        string message,
        T serverValue)
        : base(message)
    {
        Value = serverValue;
    }
}