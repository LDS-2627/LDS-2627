using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Artigos;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Mappers;
using DockIn.Domain.Enums;
using DockIn.Domain.Exceptions;
using DockIn.Domain.Models;

namespace DockIn.Application.Service;

public sealed class ArtigoService : IArtigoService
{
    private readonly IArtigoRepository _artigoRepository;

    public ArtigoService(IArtigoRepository artigoRepository)
    {
        _artigoRepository = artigoRepository
            ?? throw new ArgumentNullException(nameof(artigoRepository));
    }

    public async Task<ArtigoDto> CriarAsync(CriarArtigoDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        ValidarNomeObrigatorio(dto.Nome);

        var unidade = ConverterUnidade(dto.Unidade);
        var minimo = ConverterQuantidade(dto.NivelMinimoStock);

        ValidarQuantidade(unidade, minimo);
        await ValidarNomeDuplicadoAsync(dto.Nome);

        var artigo = ArtigoMapper.ParaModelo(
            dto.Nome,
            dto.Descricao,
            unidade,
            dto.RequerValidade,
            minimo);

        await _artigoRepository.AdicionarAsync(artigo);

        return artigo.ParaDto();
    }

    public async Task<ArtigoDto> ObterPorIdAsync(long id)
    {
        var artigo = await ObterEntidadePorIdAsync(id);

        return artigo.ParaDto();
    }

    public async Task<PaginaDto<ArtigoDto>> ListarAsync(
        FiltroArtigosDto filtro)
    {
        ArgumentNullException.ThrowIfNull(filtro);

        if (filtro.NumeroPagina < 1 ||
            filtro.TamanhoPagina is < 1 or > 100)
        {
            throw new ErroArtigoException(
                TipoErroArtigo.Validacao,
                "PEDIDO_INVALIDO",
                "Os parâmetros de paginação são inválidos.");
        }

        var (itens, total) = await _artigoRepository.ListarAsync(
            filtro.NumeroPagina,
            filtro.TamanhoPagina,
            filtro.Pesquisa,
            filtro.Ativo);

        IReadOnlyList<ArtigoDto> artigos = itens
            .Select(artigo => artigo.ParaDto())
            .ToArray();

        return new PaginaDto<ArtigoDto>(
            artigos,
            filtro.NumeroPagina,
            filtro.TamanhoPagina,
            total.ToString(CultureInfo.InvariantCulture));
    }

    public async Task<ArtigoDto> AtualizarAsync(
        long id,
        AtualizarArtigoDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        ValidarNomeObrigatorio(dto.Nome);

        var unidade = ConverterUnidade(dto.Unidade);
        var minimo = ConverterQuantidade(dto.NivelMinimoStock);

        ValidarQuantidade(unidade, minimo);

        var artigo = await ObterEntidadePorIdAsync(id);

        if (artigo.Unidade != unidade)
        {
            bool temReferencias =
                await _artigoRepository.TemReferenciasAsync(id);

            if (temReferencias)
            {
                throw new ErroArtigoException(
                    TipoErroArtigo.Conflito,
                    "UNIDADE_EM_USO",
                    "Não é possível alterar a unidade de medida " +
                    "de um artigo com lotes ou itens de licitação associados.");
            }
        }

        await ValidarNomeDuplicadoAsync(dto.Nome, id);

        artigo.AlterarDados(dto.Nome, dto.Descricao);
        artigo.AlterarExigenciaValidade(dto.RequerValidade);

        if (artigo.Unidade == unidade)
        {
            artigo.DefinirMinimo(minimo);
        }
        else
        {
            int precisaoAtual =
                PoliticaQuantidade.ObterCasasDecimais(artigo.Unidade);

            int novaPrecisao =
                PoliticaQuantidade.ObterCasasDecimais(unidade);

            if (novaPrecisao <= precisaoAtual)
            {
                artigo.DefinirMinimo(minimo);
                artigo.AlterarUnidade(unidade);
            }
            else
            {
                artigo.AlterarUnidade(unidade);
                artigo.DefinirMinimo(minimo);
            }
        }

        await _artigoRepository.AtualizarAsync(artigo);

        return artigo.ParaDto();
    }

    public async Task<ArtigoDto> AlterarEstadoAsync(
        long id,
        AlterarEstadoArtigoDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var artigo = await ObterEntidadePorIdAsync(id);

        if (dto.Ativo is null)
        {
            throw new ErroArtigoException(
                TipoErroArtigo.Validacao,
                "PEDIDO_INVALIDO",
                "O estado do artigo é obrigatório.");
        }

        if (dto.Ativo.Value)
        {
            artigo.Ativar();
        }
        else
        {
            artigo.Desativar();
        }

        await _artigoRepository.AtualizarAsync(artigo);

        return ArtigoMapper.ParaDto(artigo);
    }

    public async Task<PaginaDto<UnidadeMedidaDto>>
        ListarUnidadesAsync()
    {
        var unidades =
            await _artigoRepository.ListarUnidadesAsync();

        IReadOnlyList<UnidadeMedidaDto> itens = unidades
            .Select(unidade => new UnidadeMedidaDto(
                unidade.ToString(),
                PoliticaQuantidade.ObterCasasDecimais(unidade)))
            .ToArray();

        return new PaginaDto<UnidadeMedidaDto>(
            itens,
            1,
            30,
            itens.Count.ToString(CultureInfo.InvariantCulture));
    }

    private async Task<Artigo> ObterEntidadePorIdAsync(long id)
    {
        if (id <= 0)
        {
            throw new ErroArtigoException(
                TipoErroArtigo.Validacao,
                "PEDIDO_INVALIDO",
                "O identificador do artigo é inválido.");
        }

        var artigo = await _artigoRepository.ObterPorIdAsync(id);

        if (artigo is null)
        {
            throw new ErroArtigoException(
                TipoErroArtigo.NaoEncontrado,
                "ARTIGO_NAO_ENCONTRADO",
                $"O artigo com o ID {id} não foi encontrado.");
        }

        return artigo;
    }

    private static UnidadeMedida ConverterUnidade(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor) ||
            !Enum.TryParse<UnidadeMedida>(
                valor,
                false,
                out var unidade) ||
            !Enum.IsDefined(unidade) ||
            !string.Equals(
                valor,
                unidade.ToString(),
                StringComparison.Ordinal))
        {
            throw new ErroArtigoException(
                TipoErroArtigo.Validacao,
                "PEDIDO_INVALIDO",
                "A unidade de medida indicada é inválida.");
        }

        return unidade;
    }

    private static decimal ConverterQuantidade(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor) ||
            !decimal.TryParse(
                valor,
                NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out decimal quantidade))
        {
            throw new ErroArtigoException(
                TipoErroArtigo.Validacao,
                "QUANTIDADE_INVALIDA",
                "O nível mínimo de stock deve ser um número válido.");
        }

        return quantidade;
    }

    private static void ValidarNomeObrigatorio([NotNull] string? nome)
    {
        if (string.IsNullOrWhiteSpace(nome))
        {
            throw new ErroArtigoException(
                TipoErroArtigo.PedidoInvalido,
                "PEDIDO_INVALIDO",
                "O nome do artigo é obrigatório.",
                "nome");
        }
    }

    private async Task ValidarNomeDuplicadoAsync(
        string? nome,
        long? excluirId = null)
    {
        ValidarNomeObrigatorio(nome);

        if (await _artigoRepository.ExisteNomeAsync(
            nome.Trim(), excluirId))
        {
            throw new ErroArtigoException(
                TipoErroArtigo.Conflito,
                "ARTIGO_NOME_DUPLICADO",
                "Já existe um artigo com esse nome.",
                "nome");
        }
    }

    private static void ValidarQuantidade(
        UnidadeMedida unidade,
        decimal quantidade)
    {
        try
        {
            PoliticaQuantidade.ValidarQuantidade(unidade, quantidade);
        }
        catch (ArgumentOutOfRangeException)
        {
            throw new ErroArtigoException(
                TipoErroArtigo.Validacao,
                "QUANTIDADE_INVALIDA",
                "A quantidade deve estar entre 0 e 10^15 (exclusivo).",
                "nivelMinimoStock");
        }
        catch (ArgumentException)
        {
            throw new ErroArtigoException(
                TipoErroArtigo.Validacao,
                "PRECISAO_INVALIDA",
                "A quantidade excede a precisão permitida.",
                "nivelMinimoStock");
        }
    }
}
