namespace DockIn.Domain.Exceptions;

public class ConsultaExistenciasInvalidaException : ArgumentException
{
    public ConsultaExistenciasInvalidaException(string mensagem) : base(mensagem) { }
}
