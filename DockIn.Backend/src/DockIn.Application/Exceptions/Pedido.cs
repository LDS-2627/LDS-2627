namespace DockIn.Application.Exceptions;

public class Pedido : ArgumentException
{
    public Pedido(string mensagem) : base(mensagem)
    {
    }
}