using DockIn.Application.Dtos.Adjacencias;
using DockIn.Application.Dtos.Existencias;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Mappers;
using DockIn.Application.Models.Consultas;
using DockIn.Domain.Entidades;
using DockIn.Domain.Exceptions;

namespace DockIn.Application.Service;

public class ConsultaExistenciasService
{
    private readonly IConsultaExistenciasRepository _repository;
    private readonly TimeProvider _relogio;
    private readonly IAutorizacao _autorizacao;

    public ConsultaExistenciasService(
        IConsultaExistenciasRepository repository,
        IAutorizacao autorizacao,
        TimeProvider? relogio = null)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _relogio = relogio ?? TimeProvider.System;
        _autorizacao = autorizacao ?? throw new ArgumentNullException(nameof(autorizacao));
    }

    public async Task<LocalizacaoExistenciasDto> ConsultarAsync(long localizacaoId)
    {
        _autorizacao.ExigirConsultaExistencias();
        var localizacao = await ExigirLocalizacao(localizacaoId);
        return await ConstruirResultado(localizacao);
    }

    public async Task<AdjacenciasExistenciasDto> ConsultarAdjacentesAsync(long localizacaoId)
    {
        _autorizacao.ExigirConsultaExistencias();
        var origem = await ExigirLocalizacao(localizacaoId);
        var ids = await _repository.ObterAdjacentesAsync(origem.LocalizacaoId, origem.ArmazemId);
        var resultado = new List<LocalizacaoExistenciasDto>();
        // Apenas os IDs diretamente ligados. Não há procura recursiva de percursos.
        foreach (var id in ids.Distinct().OrderBy(id => id))
        {
            if (id <= 0 || id == origem.LocalizacaoId)
            {
                throw new DadosConsultaInconsistentesException("Adjacência com extremo inválido.");
            }

            var vizinha = await ExigirLocalizacao(id);
            if (vizinha.ArmazemId != origem.ArmazemId)
            {
                throw new DadosConsultaInconsistentesException("Adjacências devem pertencer ao mesmo armazém.");
            }

            resultado.Add(await ConstruirResultado(vizinha));
        }

        return new(origem.LocalizacaoId, origem.ArmazemId, origem.Codigo, origem.Ativa, resultado.AsReadOnly());
    }

    private async Task<IdentificacaoConsultaDto> ExigirLocalizacao(long id)
    {
        if (id <= 0)
        {
            throw new ConsultaExistenciasInvalidaException("O identificador deve ser positivo.");
        }

        var localizacao = await _repository.ObterLocalizacaoAsync(id)
            ?? throw new LocalizacaoConsultaNaoEncontradaException("Localização não encontrada.");
        if (localizacao.LocalizacaoId != id || localizacao.ArmazemId <= 0 ||
            string.IsNullOrWhiteSpace(localizacao.Codigo) || string.IsNullOrWhiteSpace(localizacao.Tipo))
        {
            throw new DadosConsultaInconsistentesException("Identificação da localização inconsistente.");
        }

        return localizacao;
    }

    private async Task<LocalizacaoExistenciasDto> ConstruirResultado(IdentificacaoConsultaDto localizacao)
    {
        var dados = await _repository.ObterExistenciasAsync(localizacao.LocalizacaoId);
        if (dados.Any(e => e.LocalizacaoId != localizacao.LocalizacaoId || e.Quantidade < 0 ||
            e.Quantidade >= 1_000_000_000_000_000m || e.Versao < 0 ||
            !PrecisaoValida(e.Quantidade, e.Unidade) || e.StockLocalizacaoId <= 0 || e.ArtigoId <= 0 || e.LoteId <= 0 ||
            string.IsNullOrWhiteSpace(e.NomeArtigo) || string.IsNullOrWhiteSpace(e.ReferenciaLote) ||
            string.IsNullOrWhiteSpace(e.Unidade)) ||
            dados.GroupBy(e => e.StockLocalizacaoId).Any(g => g.Count() > 1) ||
            dados.GroupBy(e => new { e.ArtigoId, e.LoteId }).Any(g => g.Count() > 1) ||
            dados.GroupBy(e => e.ArtigoId).Any(g => g.Select(e => e.Unidade).Distinct().Count() > 1))
        {
            throw new DadosConsultaInconsistentesException("Existências inconsistentes com a localização consultada.");
        }

        var hoje = DateOnly.FromDateTime(_relogio.GetUtcNow().UtcDateTime);
        var linhas = dados.OrderBy(e => e.ArtigoId).ThenBy(e => e.LoteId)
            .Select(e => e.ToDto(hoje)).ToList().AsReadOnly();
        return new(localizacao.LocalizacaoId, localizacao.ArmazemId, localizacao.Codigo,
            localizacao.Tipo, localizacao.Ativa, linhas.Any(e => e.Quantidade > 0), linhas.Count > 0, linhas);
    }

    private static bool PrecisaoValida(decimal quantidade, string unidade)
    {
        try
        {
            EntradaStock.ValidarQuantidade(unidade, quantidade, permiteZero: true);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
