namespace DockIn.Application.Exceptions;

public sealed class AcessoNegadoException : Exception
{
    public AcessoNegadoException(string mensagem)
        : base(mensagem)
    {
    }
}