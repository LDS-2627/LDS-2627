namespace DockIn.Application.Exceptions;

public class ConflitoException(string mensagem, Exception? innerException = null)
    : Exception(mensagem, innerException);