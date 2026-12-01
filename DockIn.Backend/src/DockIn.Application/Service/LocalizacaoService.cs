using DockIn.Application.DTOs.Localizacao;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Mappers;
using DockIn.Domain.Exceptions;
using DockIn.Domain.Models;

namespace DockIn.Application.Service;

public class LocalizacaoService(ILocalizacaoRepository localizacoes, IArmazemRepository armazens)
{
    public async Task<LocalizacaoDTO> ObterPorIdAsync(long id)
    {
        return (await ExigirLocalizacao(id)).ParaDTO();
    }

    public async Task<(IReadOnlyList<LocalizacaoDTO> Itens, long Total)> ListarAsync(FiltroLocalizacoesDTO filtro)
    {
        ArgumentNullException.ThrowIfNull(filtro);
        ValidarPaginacao(filtro.NumeroPagina, filtro.TamanhoPagina);

        var (itens, total) = await localizacoes.ListarAsync(
            filtro.NumeroPagina, filtro.TamanhoPagina, filtro.ArmazemId, filtro.Ativa);

        return (itens.Select(l => l.ParaDTO()).ToArray(), total);
    }

    // Localizações de um armazém concreto. Um armazém inativo continua consultável (mantém o histórico);
    // um armazém inexistente dá 404, em vez da página vazia que o filtro genérico devolveria.
    public async Task<(IReadOnlyList<LocalizacaoDTO> Itens, long Total)> ListarPorArmazemAsync(
        long armazemId, int numeroPagina, int tamanhoPagina, bool? ativa)
    {
        ValidarPaginacao(numeroPagina, tamanhoPagina);

        _ = await armazens.ObterPorIdAsync(armazemId)
            ?? throw new NotFoundException("Armazém não encontrado.");

        return await ListarAsync(new FiltroLocalizacoesDTO(numeroPagina, tamanhoPagina, armazemId, ativa));
    }

    private static void ValidarPaginacao(int numeroPagina, int tamanhoPagina)
    {
        if (numeroPagina < 1 || tamanhoPagina is < 1 or > 100)
        {
            throw new ArgumentException("Paginação inválida.");
        }
    }

    public async Task<LocalizacaoDTO> CriarAsync(CriarLocalizacaoDTO dto)
    {
        await ExigirArmazemAtivo(dto.ArmazemId);
        Localizacao localizacao;
        try
        {
            localizacao = Localizacao.Criar(dto.ArmazemId, dto.Codigo, dto.Tipo);
        }
        catch (LocalizacaoInvalidaException erro)
        {
            throw new PedidoInvalidoException(erro.Message);
        }
        await ExigirCodigoLivre(localizacao.ArmazemId, localizacao.Codigo, null);

        await localizacoes.AdicionarAsync(localizacao);

        return localizacao.ParaDTO();
    }

    public async Task<LocalizacaoDTO> AlterarAsync(long id, AlterarLocalizacaoDTO dto)
    {
        var localizacao = await ExigirLocalizacao(id);
        await ExigirArmazemAtivo(localizacao.ArmazemId);
        try
        {
            localizacao.AlterarDados(dto.Codigo, dto.Tipo);
        }
        catch (LocalizacaoInvalidaException erro)
        {
            throw new PedidoInvalidoException(erro.Message);
        }
        await ExigirCodigoLivre(localizacao.ArmazemId, localizacao.Codigo, id);

        await localizacoes.AtualizarAsync(localizacao);

        return localizacao.ParaDTO();
    }

    public async Task<LocalizacaoDTO> AlterarEstadoAsync(long id, bool ativa)
    {
        var localizacao = await ExigirLocalizacao(id);
        await ExigirArmazemAtivo(localizacao.ArmazemId);

        if (ativa)
        {
            localizacao.Ativar();
        }
        else
        {
            localizacao.Inativar();
        }

        await localizacoes.AtualizarAsync(localizacao);

        return localizacao.ParaDTO();
    }

    private async Task<Localizacao> ExigirLocalizacao(long id)
    {
        return await localizacoes.ObterPorIdAsync(id)
               ?? throw new LocalizacaoNaoEncontradaException("Localização não encontrada.");
    }

    private async Task ExigirCodigoLivre(long armazemId, string codigo, long? excluirId)
    {
        if (await localizacoes.CodigoExisteAsync(armazemId, codigo, excluirId))
        {
            throw new ConflitoException("O código já existe neste armazém.", "REFERENCIA_DUPLICADA");
        }
    }

    private async Task ExigirArmazemAtivo(long armazemId)
    {
        var armazem = await armazens.ObterPorIdAsync(armazemId)
                      ?? throw new NotFoundException("Armazém não encontrado.");

        if (!armazem.Ativo)
        {
            throw new RecursoInativoException("O armazém está inativo.");
        }
    }
}
