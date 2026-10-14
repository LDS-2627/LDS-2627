using DockIn.Domain;
namespace DockIn.Application;
public interface ILocalizacoesRepository
{
 Task<T> Transacao<T>(Func<Task<T>> operacao, CancellationToken ct);
 Task<Localizacao> Local(long id, CancellationToken ct);
 Task BloquearArmazemAtivo(long id, CancellationToken ct);
 Task<bool> CodigoExiste(long armazem, string codigo, long exceto, CancellationToken ct);
 Task<LigacaoLocalizacao?> Ligacao(long a, long b, CancellationToken ct);
 void Adicionar(Localizacao l);
 void Adicionar(LigacaoLocalizacao l);
 void Remover(LigacaoLocalizacao l);
 Task Guardar(CancellationToken ct);
 Task<Pagina<LocalizacaoDto>> Listar(long? armazem, bool? ativa, int pagina, int tamanho, CancellationToken ct);
 Task<Pagina<LigacaoDto>> ListarLigacoes(long? armazem, int pagina, int tamanho, CancellationToken ct);
 Task<Pagina<LocalizacaoDto>> Adjacentes(long id, long armazem, int pagina, int tamanho, CancellationToken ct);
}
