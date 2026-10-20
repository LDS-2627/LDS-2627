namespace DockIn.Application.Exceptions;

public sealed class ErroArtigoException : Exception
{
    public TipoErroArtigo Tipo { get; }

    public string Codigo { get; }

    public string? Campo { get; }

    public ErroArtigoException(
        TipoErroArtigo tipo,
        string codigo,
        string mensagem,
        string? campo = null)
        : base(mensagem)
    {
        Tipo = tipo;
        Codigo = codigo;
        Campo = campo;
    }
}