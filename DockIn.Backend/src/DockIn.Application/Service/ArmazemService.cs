using System.Globalization;
using DockIn.Application.Abstractions;
using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Armazem;
using DockIn.Application.Mapper;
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

    public async Task<ArmazemDto> CriarAsync(CriarArmazemDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var armazem = ArmazemMapper.ParaModelo(dto);

        await _armazemRepository.AdicionarAsync(armazem);

        return armazem.ParaDto();
    }

    public async Task<ArmazemDto> AtualizarAsync(
        long id,
        AtualizarArmazemDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (string.IsNullOrWhiteSpace(dto.Nome))
        {
            throw new ArgumentException(
                "O nome do armazém é obrigatório.",
                nameof(dto.Nome));
        }

        if (dto.Descricao is not null &&
            string.IsNullOrWhiteSpace(dto.Descricao))
        {
            throw new ArgumentException(
                "A descrição, quando fornecida, não pode estar vazia.",
                nameof(dto.Descricao));
        }

        var armazem = await ObterEntidadePorIdAsync(id);

        armazem.AlterarDados(dto.Nome, dto.Descricao);

        await _armazemRepository.AtualizarAsync(armazem);

        return armazem.ParaDto();
    }

    public async Task<ArmazemDto> AlterarEstadoAsync(
        long id,
        AlterarEstadoArmazemDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (dto.Ativo is null)
        {
            throw new ArgumentException(
                "O estado do armazém é obrigatório.",
                nameof(dto.Ativo));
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

        return armazem.ParaDto();
    }

    public async Task<ArmazemDto> ObterPorIdAsync(long id)
    {
        var armazem = await ObterEntidadePorIdAsync(id);

        return armazem.ParaDto();
    }

    public async Task<PaginaDto<ArmazemDto>> ListarAsync(
        FiltroArmazensDto filtro)
    {
        ArgumentNullException.ThrowIfNull(filtro);

        if (filtro.NumeroPagina < 1 ||
            filtro.TamanhoPagina is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(
                filtro.NumeroPagina < 1
                    ? nameof(filtro.NumeroPagina)
                    : nameof(filtro.TamanhoPagina),
                "Os parâmetros de paginação são inválidos.");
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
            .Select(armazem => armazem.ParaDto())
            .ToArray();

        return new PaginaDto<ArmazemDto>(
            armazens,
            filtro.NumeroPagina,
            filtro.TamanhoPagina,
            total.ToString(CultureInfo.InvariantCulture));
    }

    private async Task<Armazem> ObterEntidadePorIdAsync(long id)
    {
        if (id <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(id),
                "O identificador do armazém deve ser positivo.");
        }

        var armazem = await _armazemRepository.ObterPorIdAsync(id);

        if (armazem is null)
        {
            throw new KeyNotFoundException(
                "O armazém indicado não foi encontrado.");
        }

        return armazem;
    }
}