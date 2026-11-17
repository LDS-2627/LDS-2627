using System.Globalization;
using DockIn.Application.DTOs;
using DockIn.Application.DTOs.Armazem;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Mappers;
using DockIn.Domain.Exceptions;
using DockIn.Domain.Models;

namespace DockIn.Application.Service;

public sealed class ArmazemService : IArmazemService
{
    private readonly IArmazemRepository _armazemRepository;

    public ArmazemService(IArmazemRepository armazemRepository)
    {
        ArgumentNullException.ThrowIfNull(armazemRepository);

        _armazemRepository = armazemRepository;
    }

    public async Task<ArmazemDTO> CriarAsync(CriarArmazemDTO? dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (string.IsNullOrWhiteSpace(dto.Nome))
        {
            throw new ErroAplicacaoException(
                TipoErroAplicacao.Validacao,
                "O nome do armazém é obrigatório.",
                "nome");
        }

        if (dto.Descricao is not null &&
            string.IsNullOrWhiteSpace(dto.Descricao))
        {
            throw new ErroAplicacaoException(
                TipoErroAplicacao.Validacao,
                "A descrição, quando fornecida, não pode estar vazia.",
                "descricao");
        }

        var armazem = ArmazemMapper.ParaModelo(dto);

        await _armazemRepository.AdicionarAsync(armazem);

        return armazem.ParaDTO();
    }

    public async Task<ArmazemDTO> AtualizarAsync(
        long id,
        AtualizarArmazemDTO? dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (string.IsNullOrWhiteSpace(dto.Nome))
        {
            throw new ErroAplicacaoException(
                TipoErroAplicacao.Validacao,
                "O nome do armazém é obrigatório.",
                "nome");
        }

        if (dto.Descricao is not null &&
            string.IsNullOrWhiteSpace(dto.Descricao))
        {
            throw new ErroAplicacaoException(
                TipoErroAplicacao.Validacao,
                "A descrição, quando fornecida, não pode estar vazia.",
                "descricao");
        }

        var armazem = await ObterEntidadePorIdAsync(id);

        armazem.AlterarDados(dto.Nome, dto.Descricao);

        await _armazemRepository.AtualizarAsync(armazem);

        return armazem.ParaDTO();
    }

    public async Task<ArmazemDTO> AlterarEstadoAsync(
        long id,
        AlterarEstadoArmazemDTO dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (dto.Ativo is null)
        {
            throw new ErroAplicacaoException(
                TipoErroAplicacao.PedidoInvalido,
                "O estado do armazém é obrigatório.",
                "ativo");
        }

        var armazem = await ObterEntidadePorIdAsync(id);

        if (dto.Ativo.Value)
        {
            armazem.Ativar();
        }
        else
        {
            armazem.Inativar();
        }

        await _armazemRepository.AtualizarAsync(armazem);

        return armazem.ParaDTO();
    }

    public async Task<ArmazemDTO> ObterPorIdAsync(long id)
    {
        var armazem = await ObterEntidadePorIdAsync(id);

        return armazem.ParaDTO();
    }

    public async Task<Pagina<ArmazemDTO>> ListarAsync(FiltroArmazensDTO filtro)
    {
        ArgumentNullException.ThrowIfNull(filtro);

        if (filtro.NumeroPagina < 1 ||
            filtro.TamanhoPagina is < 1 or > 100)
        {
            throw new ErroAplicacaoException(
                TipoErroAplicacao.PedidoInvalido,
                "Os parâmetros de paginação são inválidos.",
                filtro.NumeroPagina < 1
                    ? "numeroPagina"
                    : "tamanhoPagina");
        }

        var pesquisa = string.IsNullOrWhiteSpace(filtro.Pesquisa)
            ? null
            : filtro.Pesquisa.Trim();

        var (itens, total) = await _armazemRepository.ListarAsync(
            filtro.NumeroPagina,
            filtro.TamanhoPagina,
            pesquisa,
            filtro.Ativo);

        var armazens = itens
            .Select(armazem => armazem.ParaDTO())
            .ToArray();

        return new Pagina<ArmazemDTO>(
            armazens,
            filtro.NumeroPagina,
            filtro.TamanhoPagina,
            total);
    }

    private async Task<Armazem> ObterEntidadePorIdAsync(long id)
    {
        if (id <= 0)
        {
            throw new ErroAplicacaoException(
                TipoErroAplicacao.PedidoInvalido,
                "O identificador do armazém deve ser positivo.",
                "id");
        }

        var armazem = await _armazemRepository.ObterPorIdAsync(id);

        if (armazem is null)
        {
            throw new ErroAplicacaoException(
                TipoErroAplicacao.NaoEncontrado,
                "O armazém indicado não foi encontrado.");
        }

        return armazem;
    }
}