using DockIn.Domain.Exceptions;
namespace DockIn.Domain.Exceptions;

public class CodigoLocalizacaoDuplicadoException : DomainException
{
    public CodigoLocalizacaoDuplicadoException(string mensagem) : base(mensagem) { }
}
