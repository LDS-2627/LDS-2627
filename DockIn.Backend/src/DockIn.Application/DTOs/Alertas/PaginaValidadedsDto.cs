namespace DockIn.Application.Dtos.Alertas;

public sealed record ValidadeDto(
    long LoteId, 
    long ArtigoId, 
    string NomeArtigo,
    string ReferenciaLote, 
    DateOnly Validade, 
    long ArmazemId, 
    long LocalizacaoId,
    string CodigoLocalizacao, 
    string Unidade, 
    decimal Quantidade, 
    bool Expirado);

public sealed record PaginaValidadesDto(IReadOnlyList<ValidadeDto> Itens,
    int NumeroPagina, 
    int TamanhoPagina, 
    long Total, 
    DateOnly DataReferencia,
    int AntecedenciaDias, 
    bool IncluirExpirados, 
    bool IncluirQuantidadeZero);
