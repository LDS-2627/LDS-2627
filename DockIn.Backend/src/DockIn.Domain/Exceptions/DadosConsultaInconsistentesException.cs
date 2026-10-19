namespace DockIn.Domain.Exceptions;

public class DadosConsultaInconsistentesException : InvalidOperationException
{
    public DadosConsultaInconsistentesException(string mensagem) : base(mensagem) { }
}
