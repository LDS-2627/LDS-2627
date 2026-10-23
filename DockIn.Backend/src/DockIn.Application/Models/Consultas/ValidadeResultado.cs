using DockIn.Domain.Enums;
namespace DockIn.Application.Models.Consultas;

public sealed record ValidadeResultado(
    long LoteId, 
    long ArtigoId, 
    string NomeArtigo,
    string ReferenciaLote, 
    DateOnly Validade, 
    long ArmazemId, 
    long LocalizacaoId, 
    string CodigoLocalizacao,
    UnidadeMedida Unidade, 
    decimal Quantidade, 
    bool Expirado);
