namespace DockIn.Application.Exceptions;

public sealed class PedidoInvalidoException(string mensagem) : Exception(mensagem);
