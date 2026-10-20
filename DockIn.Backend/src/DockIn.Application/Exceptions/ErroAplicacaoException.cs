namespace DockIn.Application.Exceptions;

public sealed class ErroAplicacaoException : Exception
{
    public TipoErroAplicacao Tipo { get; }

    public string? Campo { get; }

    public ErroAplicacaoException(
        TipoErroAplicacao tipo,
        string mensagem,
        string? campo = null)
        : base(mensagem)
    {
        Tipo = tipo;
        Campo = campo;
    }
}