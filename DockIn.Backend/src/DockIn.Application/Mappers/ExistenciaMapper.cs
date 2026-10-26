using DockIn.Application.Dtos.Existencias;
using DockIn.Application.Models;
using DockIn.Application.Models.Consultas;

namespace DockIn.Application.Mappers;

public static class ExistenciaMapper
{
    public static ExistenciaDto ToDto(this ExistenciaResultado existencia, DateOnly hoje)
        => new(existencia.StockLocalizacaoId, existencia.ArtigoId, existencia.NomeArtigo,
            existencia.ArtigoAtivo, existencia.LoteId, existencia.ReferenciaLote, existencia.Validade,
            existencia.Validade.HasValue && existencia.Validade.Value < hoje,
            existencia.Quantidade, existencia.Unidade, existencia.Versao);
}
