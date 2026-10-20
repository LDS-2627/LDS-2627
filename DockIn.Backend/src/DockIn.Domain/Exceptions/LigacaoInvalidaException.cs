using DockIn.Domain.Exceptions;
namespace DockIn.Domain.Exceptions;

public class LigacaoInvalidaException : DomainException
{
    public LigacaoInvalidaException(string mensagem) : base(mensagem) { }
}
