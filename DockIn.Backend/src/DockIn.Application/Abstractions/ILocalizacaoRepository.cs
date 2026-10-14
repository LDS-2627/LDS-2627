using DockIn.Domain.Entities;
namespace DockIn.Application.Abstractions;

public interface ILocalizacaoRepository
{
    Task<Localizacao?> ObterLocalizacao(long armazemId, long localizacaoId);
    Task<IEnumerable<Localizacao>> ObterLocalizacaoPaginada(int pagina = 1, int tamanho = 5);
    Task<bool> CodigoExiste(long armazemId, string codigo, long ignorarId = 0);
    Task<Localizacao> CriarLocalizacao(Localizacao localizacao);
    Task GuardarAlteracoes();
}
