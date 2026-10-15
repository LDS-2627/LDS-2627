namespace DockIn.Application.Exceptions;

public sealed class PedidoInvalidoException : Exception
{
    public PedidoInvalidoException(string mensagem) : base(mensagem)
    {
    }
}
