using DockIn.Application.DTOs.Ligacao;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Mappers;
using DockIn.Domain.Exceptions;
using DockIn.Domain.Models;

namespace DockIn.Application.Service;

public class LigacaoService(
    ILigacaoRepository ligacoes,
    ILocalizacaoRepository localizacoes,
    IArmazemRepository armazens)
{
    public async Task<(IReadOnlyList<LigacaoDTO> Itens, long Total)> ListarAsync(FiltroLigacoesDTO filtro)
    {
        ArgumentNullException.ThrowIfNull(filtro);

        if (filtro.NumeroPagina < 1 || filtro.TamanhoPagina is < 1 or > 100)
        {
            throw new ArgumentException("Paginação inválida.");
        }

        var (itens, total) = await ligacoes.ListarAsync(filtro.NumeroPagina, filtro.TamanhoPagina, filtro.ArmazemId);

        return (itens.Select(l => l.ParaDTO()).ToArray(), total);
    }

    public async Task<LigacaoDTO> AssegurarAsync(long localizacaoAId, long localizacaoBId)
    {
        ValidarParCanonico(localizacaoAId, localizacaoBId);

        var origem = await ExigirLocalizacao(localizacaoAId);
        var destino = await ExigirLocalizacao(localizacaoBId);
        LigacaoLocalizacao ligacao;
        try
        {
            ligacao = LigacaoLocalizacao.Criar(origem, destino);
        }
        catch (LigacaoInvalidaException erro)
        {
            throw new PedidoInvalidoException(erro.Message);
        }
        await ExigirArmazemAtivo(ligacao.ArmazemId);

        var existente = await ligacoes.ObterAsync(localizacaoAId, localizacaoBId);
        if (existente is not null)
        {
            return existente.ParaDTO();
        }

        try
        {
            await ligacoes.AdicionarAsync(ligacao);
            return ligacao.ParaDTO();
        }
        catch (LigacaoDuplicadaException)
        {
            // Outro pedido criou a mesma ligação entretanto; a operação é idempotente.
            return (await ligacoes.ObterAsync(localizacaoAId, localizacaoBId))!.ParaDTO();
        }
    }

    public async Task RemoverAsync(long localizacaoAId, long localizacaoBId)
    {
        ValidarParCanonico(localizacaoAId, localizacaoBId);

        var ligacao = await ligacoes.ObterAsync(localizacaoAId, localizacaoBId)
                      ?? throw new LigacaoNaoEncontradaException("Ligação não encontrada.");
        await ExigirArmazemAtivo(ligacao.ArmazemId);

        await ligacoes.RemoverAsync(ligacao);
    }

    private static void ValidarParCanonico(long localizacaoAId, long localizacaoBId)
    {
        if (localizacaoAId <= 0 || localizacaoBId <= localizacaoAId)
        {
            throw new ArgumentException("Os identificadores devem ser positivos e respeitar A < B.");
        }
    }

    private async Task<Localizacao> ExigirLocalizacao(long id)
    {
        return await localizacoes.ObterPorIdAsync(id)
               ?? throw new LocalizacaoNaoEncontradaException("Localização não encontrada.");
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
