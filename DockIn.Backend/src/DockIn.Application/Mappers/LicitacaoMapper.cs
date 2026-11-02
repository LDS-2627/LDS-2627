using DockIn.Application.Dtos.Licitacoes;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;

namespace DockIn.Application.Mappers;

public static class LicitacaoMapper
{
    public static LicitacaoPublica ParaPublica(this Licitacao licitacao, string nomeArtigo, UnidadeMedida unidade)
    {
        ArgumentNullException.ThrowIfNull(licitacao);

        return new LicitacaoPublica(licitacao.Id, licitacao.ArtigoId, nomeArtigo, unidade,
            licitacao.QuantidadePretendida, licitacao.PrazoSubmissao, licitacao.Estado);
    }

    public static LicitacaoDto ParaDto(this Licitacao licitacao, Artigo artigo)
    {
        ArgumentNullException.ThrowIfNull(licitacao);
        ArgumentNullException.ThrowIfNull(artigo);

        return new LicitacaoDto(licitacao.Id, licitacao.ArtigoId, artigo.Nome, artigo.Unidade,
            licitacao.QuantidadePretendida,
            licitacao.CriadaPorId, licitacao.DataCriacao, licitacao.PrazoSubmissao, licitacao.Estado,
            licitacao.EncerradaPorId, licitacao.DataEncerramento, licitacao.JustificacaoEncerramento,
            licitacao.PropostaSelecionadaId);
    }
}
