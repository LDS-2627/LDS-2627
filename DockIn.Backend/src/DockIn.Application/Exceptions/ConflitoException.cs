namespace DockIn.Application.Exceptions;

public sealed class ConflitoException : Exception
{
    public ConflitoException(string mensagem, Exception? innerException = null)
        : base(mensagem, innerException)
    {
    }
}
