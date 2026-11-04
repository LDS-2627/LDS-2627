namespace DockIn.Application.Exceptions;

public class LocalizacaoConsultaNaoEncontradaException : KeyNotFoundException
{
    public LocalizacaoConsultaNaoEncontradaException(string mensagem) : base(mensagem)
    {
    }
}