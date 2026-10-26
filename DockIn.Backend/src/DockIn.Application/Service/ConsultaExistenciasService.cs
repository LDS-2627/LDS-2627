using DockIn.Application.Dtos.Adjacencias;
using DockIn.Application.Dtos.Existencias;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Models;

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
        foreach (long id in idsAdjacentes)
        {
            IdentificacaoConsultaDto vizinha = await ExigirLocalizacao(id);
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
        IdentificacaoConsultaDto? localizacao = await _repository.ObterLocalizacaoAsync(id);
        if (localizacao == null)
        {
            throw new LocalizacaoConsultaNaoEncontradaException("Localização não encontrada.");
        }

        return localizacao;
    }

    private async Task<LocalizacaoExistenciasDto> ConstruirResultado(IdentificacaoConsultaDto localizacao)
    {
        DateOnly hoje = DateOnly.FromDateTime(_relogio.GetUtcNow()
            .UtcDateTime);

        IReadOnlyList<ExistenciaResultado> existencias =
            await _repository.ObterExistenciasAsync(localizacao.LocalizacaoId, hoje);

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
}