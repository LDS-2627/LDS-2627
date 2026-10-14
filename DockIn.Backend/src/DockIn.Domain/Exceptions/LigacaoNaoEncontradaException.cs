namespace DockIn.Domain.Exceptions;

public class LigacaoNaoEncontradaException : NotFoundException
{
    public LigacaoNaoEncontradaException(string mensagem) : base(mensagem) { }
}
