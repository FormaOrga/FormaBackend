namespace Forma.Application.Exceptions;

public class TooManyRequestsException : Exception
{
    public int? RetryAfterSeconds { get; }

    public TooManyRequestsException(string message, int? retryAfterSeconds = null) : base(message)
    {
        RetryAfterSeconds = retryAfterSeconds;
    }
}
