namespace DockIn.Domain.Exceptions;

public class LocalizacaoNaoEncontradaException : NotFoundException
{
    public LocalizacaoNaoEncontradaException(string mensagem) : base(mensagem) { }
}
