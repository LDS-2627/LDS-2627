namespace DockIn.Application.Exceptions;

public sealed class ConflitoException(string mensagem, Exception? innerException = null)
    : Exception(mensagem, innerException);