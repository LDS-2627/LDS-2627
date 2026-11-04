using DockIn.Application.Dtos.Adjacencias;
using DockIn.Application.Dtos.Existencias;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Models;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;

namespace DockIn.Application.Service;

public class ConsultaExistenciasService
{
    private readonly IConsultaInventario _repository;
    private readonly IAutorizacao _autorizacao;
    private readonly TimeProvider _relogio;

    public ConsultaExistenciasService(IConsultaInventario repository, IAutorizacao autorizacao, TimeProvider relogio)
    {
        _repository = repository;
        _autorizacao = autorizacao;
        _relogio = relogio;
    }

    public async Task<LocalizacaoExistenciasDto> ConsultarAsync(long localizacaoId)
    {
        _autorizacao.ExigirConsultaExistencias();

        IdentificacaoConsultaDto localizacao = await ExigirLocalizacao(localizacaoId);

        return await ConstruirResultado(localizacao);
    }

    public async Task<AdjacenciasExistenciasDto> ConsultarAdjacentesAsync(long localizacaoId)
    {
        _autorizacao.ExigirConsultaExistencias();

        IdentificacaoConsultaDto origem = await ExigirLocalizacao(localizacaoId);

        // O repositório devolve só as localizações ligadas diretamente, no armazém da origem.
        IReadOnlyList<long> idsAdjacentes =
            await _repository.ObterAdjacentesAsync(origem.LocalizacaoId, origem.ArmazemId);

        var adjacentes = new List<LocalizacaoExistenciasDto>();
        foreach (long id in idsAdjacentes.Distinct().OrderBy(id => id))
        {
            if (id <= 0 || id == origem.LocalizacaoId)
            {
                throw new DadosConsultaInconsistentesException("Adjacência com extremo inválido.");
            }

            IdentificacaoConsultaDto vizinha = await ExigirLocalizacao(id);
            if (vizinha.ArmazemId != origem.ArmazemId)
            {
                throw new DadosConsultaInconsistentesException("Adjacências devem pertencer ao mesmo armazém.");
            }

            adjacentes.Add(await ConstruirResultado(vizinha));
        }

        return new AdjacenciasExistenciasDto(origem.LocalizacaoId,
            origem.ArmazemId,
            origem.Codigo,
            origem.Ativa,
            adjacentes);
    }

    private async Task<IdentificacaoConsultaDto> ExigirLocalizacao(long id)
    {
        if (id <= 0)
        {
            throw new ConsultaExistenciasInvalidaException("O identificador deve ser positivo.");
        }

        IdentificacaoConsultaDto? localizacao = await _repository.ObterLocalizacaoAsync(id);
        if (localizacao == null)
        {
            throw new LocalizacaoConsultaNaoEncontradaException("Localização não encontrada.");
        }

        return localizacao;
    }

    private async Task<LocalizacaoExistenciasDto> ConstruirResultado(IdentificacaoConsultaDto localizacao)
    {
        DateOnly hoje = DateOnly.FromDateTime(_relogio.GetUtcNow().UtcDateTime);

        IReadOnlyList<ExistenciaResultado> existencias =
            await _repository.ObterExistenciasAsync(localizacao.LocalizacaoId, hoje);

        if (existencias.Any(e => e.Quantidade < 0 || !PrecisaoValida(e.Quantidade, e.Unidade)) ||
            existencias.GroupBy(e => new { e.ArtigoId, e.LoteId }).Any(g => g.Count() > 1) ||
            existencias.GroupBy(e => e.ArtigoId).Any(g => g.Select(e => e.Unidade).Distinct().Count() > 1))
        {
            throw new DadosConsultaInconsistentesException("Existências inconsistentes com a localização consultada.");
        }

        bool temStock = existencias.Any(e => e.Quantidade > 0);
        bool temRegistos = existencias.Count > 0;

        return new LocalizacaoExistenciasDto(localizacao.LocalizacaoId,
            localizacao.ArmazemId,
            localizacao.Codigo,
            localizacao.Tipo,
            localizacao.Ativa,
            temStock,
            temRegistos,
            existencias);
    }

    private static bool PrecisaoValida(decimal quantidade, string unidadeStr)
    {
        if (!Enum.TryParse<UnidadeMedida>(unidadeStr, ignoreCase: true, out var unidade))
        {
            return false;
        }

        try
        {
            PoliticaQuantidade.ValidarQuantidade(unidade, quantidade);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
