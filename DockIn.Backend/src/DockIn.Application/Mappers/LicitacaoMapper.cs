using System.Globalization;
using DockIn.Application.Dtos.Licitacoes;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;

namespace DockIn.Application.Mappers;

    public static class LicitacaoMapper
    {

        public static Licitacao ParaModelo(
        long artigoId,
        UnidadeMedida unidadeArtigo,
        decimal quantidadePretendida,
        long criadaPorId,
        DateTimeOffset dataCriacao,
        DateTimeOffset prazoSubmissao)
    {
        return Licitacao.Criar(
            artigoId,
            unidadeArtigo,
            quantidadePretendida,
            criadaPorId,
            dataCriacao,
            prazoSubmissao);
    }
    public static LicitacaoDto ParaDto(this Licitacao licitacao)
    {
        ArgumentNullException.ThrowIfNull(licitacao);

        return new LicitacaoDto(
            licitacao.Id.ToString(CultureInfo.InvariantCulture),
            licitacao.ArtigoId.ToString(CultureInfo.InvariantCulture),
            licitacao.QuantidadePretendida.ToString(
                "0.###",
                CultureInfo.InvariantCulture),
            licitacao.CriadaPorId.ToString(CultureInfo.InvariantCulture),
            licitacao.DataCriacao.UtcDateTime.ToString(
                "yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'",
                CultureInfo.InvariantCulture),
            licitacao.PrazoSubmissao.UtcDateTime.ToString(
                "yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'",
                CultureInfo.InvariantCulture),
            licitacao.Estado.ToString());
    }
}