namespace DockIn.Application.Exceptions;

public class LocalizacaoNaoEncontradaException : NotFoundException
{
    public LocalizacaoNaoEncontradaException(string mensagem) : base(mensagem)
    {
    }
}