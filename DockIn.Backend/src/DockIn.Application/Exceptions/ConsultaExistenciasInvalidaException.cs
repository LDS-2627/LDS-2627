namespace DockIn.Application.Exceptions;

public class ConsultaExistenciasInvalidaException : ArgumentException
{
    public ConsultaExistenciasInvalidaException(string mensagem) : base(mensagem)
    {
    }
}