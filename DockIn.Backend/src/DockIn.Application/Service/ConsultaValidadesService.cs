using DockIn.Application.Dtos.Alertas;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Models;
using DockIn.Application.Models.Consultas;
using DockIn.Domain.Models;

namespace DockIn.Application.Service;

public sealed class ConsultaValidadesService
{
    private readonly IConsultaInventario _repository;
    private readonly IAutorizacao _autorizacao;
    private readonly TimeProvider _relogio;

    public ConsultaValidadesService(IConsultaInventario repository, IAutorizacao autorizacao, TimeProvider relogio)
    {
        _repository = repository;
        _autorizacao = autorizacao;
        _relogio = relogio;
    }

    public async Task<PaginaValidades> ConsultarAsync(FiltroValidadesDto filtro)
    {
        _autorizacao.ExigirConsultaExistencias();
        if (filtro == null)
        {
            throw new ArgumentNullException(nameof(filtro));
        }

        ValidarPaginacao(filtro);
        ValidarIdentificadores(filtro);

        DateOnly dataReferencia = DateOnly.FromDateTime(_relogio.GetUtcNow()
            .UtcDateTime);

        var politica = new PoliticaValidade
        {
            DataReferencia = dataReferencia,
            AntecedenciaDias = 30,
            IncluirExpirados = true,
            IncluirQuantidadeZero = false
        };

        var filtroInventario = new FiltroInventario
        {
            ArmazemId = filtro.ArmazemId,
            LocalizacaoId = filtro.LocalizacaoId,
            ArtigoId = filtro.ArtigoId,
            LoteId = filtro.LoteId,
            Pesquisa = filtro.Pesquisa?.Trim(),
            NumeroPagina = filtro.NumeroPagina,
            TamanhoPagina = filtro.TamanhoPagina
        };

        return await _repository.ConsultarValidadesAsync(politica, filtroInventario);
    }

    private static void ValidarPaginacao(FiltroValidadesDto filtro)
    {
        if (filtro.NumeroPagina < 1 || filtro.TamanhoPagina is < 1 or > 100)
        {
            throw new ArgumentException("Página inválida: número >= 1 e tamanho entre 1 e 100.");
        }

        var registosIgnorados = (long)(filtro.NumeroPagina - 1) * filtro.TamanhoPagina;

        if (registosIgnorados > int.MaxValue)
        {
            throw new ArgumentException("Página inválida: número >= 1 e tamanho entre 1 e 100.");
        }
    }

    private static void ValidarIdentificadores(FiltroValidadesDto filtro)
    {
        if (filtro.ArmazemId is <= 0 ||
            filtro.LocalizacaoId is <= 0 ||
            filtro.ArtigoId is <= 0 ||
            filtro.LoteId is <= 0)
        {
            throw new ArgumentException("Os identificadores devem ser positivos.");
        }
    }
}