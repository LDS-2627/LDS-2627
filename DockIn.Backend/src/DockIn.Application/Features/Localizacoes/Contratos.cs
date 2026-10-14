using System.ComponentModel.DataAnnotations;
namespace DockIn.Application;

public sealed record CriarLocalizacaoPedido([property: Required] long? ArmazemId,
    [property: Required] string Codigo, [property: Required] string Tipo);
public sealed record AlterarLocalizacaoPedido([property: Required] string Codigo, [property: Required] string Tipo);
public sealed record EstadoLocalizacaoPedido([property: Required] bool? Ativa);
public sealed record LocalizacaoDto(long Id, long ArmazemId, string Codigo, string Tipo, bool Ativa);
public sealed record LigacaoDto(long ArmazemId, long LocalizacaoAId, long LocalizacaoBId);
public sealed record Pagina<T>(IReadOnlyList<T> Itens, int NumeroPagina, int TamanhoPagina, int Total);
public interface ILocalizacoesService
{
    Task<Pagina<LocalizacaoDto>> Listar(long? armazemId, bool? ativa, int pagina, int tamanho, CancellationToken ct);
    Task<LocalizacaoDto> Obter(long id, CancellationToken ct);
    Task<LocalizacaoDto> Criar(CriarLocalizacaoPedido pedido, CancellationToken ct);
    Task<LocalizacaoDto> Alterar(long id, AlterarLocalizacaoPedido pedido, CancellationToken ct);
    Task<LocalizacaoDto> Estado(long id, bool ativa, CancellationToken ct);
    Task<Pagina<LigacaoDto>> Ligacoes(long? armazemId, int pagina, int tamanho, CancellationToken ct);
    Task<LigacaoDto> Ligar(long a, long b, CancellationToken ct);
    Task RemoverLigacao(long a, long b, CancellationToken ct);
    Task<Pagina<LocalizacaoDto>> Adjacentes(long id, int pagina, int tamanho, CancellationToken ct);
}
