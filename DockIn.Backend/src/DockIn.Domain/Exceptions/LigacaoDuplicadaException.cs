using DockIn.Domain.Exceptions;
namespace DockIn.Domain.Exceptions;

public class LigacaoDuplicadaException : DomainException
{
    public LigacaoDuplicadaException(string mensagem) : base(mensagem) { }
}
