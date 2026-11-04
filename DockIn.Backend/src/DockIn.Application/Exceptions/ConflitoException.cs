namespace DockIn.Application.Exceptions;

public class ConflitoException : Exception
{
    public string Codigo { get; }

    public ConflitoException(string mensagem, string codigo = "CONFLITO", Exception? innerException = null)
        : base(mensagem, innerException)
    {
        Codigo = codigo;
    }

    public ConflitoException(string mensagem, Exception? innerException)
        : this(mensagem, "CONFLITO", innerException)
    {
    }
}
