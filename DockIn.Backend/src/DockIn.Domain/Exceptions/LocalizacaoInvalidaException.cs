namespace DockIn.Domain.Exceptions;

public class LocalizacaoInvalidaException : DomainException
{
    public LocalizacaoInvalidaException(string mensagem) : base(mensagem) { }
}
