namespace DockIn.Domain.Exceptions;

public class AcessoNaoAutorizadoException : UnauthorizedAccessException
{
    public AcessoNaoAutorizadoException(string mensagem) : base(mensagem) { }
}