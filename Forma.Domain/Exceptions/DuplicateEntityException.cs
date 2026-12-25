namespace Forma.Domain.Exceptions;

public class DuplicateEntityException : Exception
{
    public DuplicateEntityException(string message, Exception? innerException = null)
        : base(message, innerException) { }
}