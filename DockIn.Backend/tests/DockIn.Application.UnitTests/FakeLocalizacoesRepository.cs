using DockIn.Application;
using DockIn.Domain;
namespace DockIn.TestSupport;
public sealed class FakeLocalizacoesRepository : ILocalizacoesRepository
{
 public Dictionary<long,bool> Armazens { get; } = new() { [1]=true,[2]=true,[3]=false };
 public List<Localizacao> Locais { get; } = [];
 public List<LigacaoLocalizacao> Links { get; } = [];
 public Task<T> Transacao<T>(Func<Task<T>> f,CancellationToken ct)=>f();
 public Task<Localizacao> Local(long id,CancellationToken ct) => Task.FromResult(Locais.SingleOrDefault(x=>x.Id==id)??throw new RegraException(404,"LOCALIZACAO_INEXISTENTE","Local não encontrado."));
 public Task BloquearArmazemAtivo(long id,CancellationToken ct) {
  if(!Armazens.TryGetValue(id,out var ativa))throw new RegraException(404,"ARMAZEM_INEXISTENTE","Armazém não encontrado.");
  if(!ativa)throw new RegraException(409,"ARMAZEM_INATIVO","Armazém inativo.");return Task.CompletedTask;
 }
 public Task<bool> CodigoExiste(long a,string c,long exceto,CancellationToken ct)=>Task.FromResult(Locais.Any(x=>x.ArmazemId==a&&x.Codigo==c&&x.Id!=exceto));
 public Task<LigacaoLocalizacao?> Ligacao(long a,long b,CancellationToken ct)=>Task.FromResult(Links.SingleOrDefault(x=>x.LocalizacaoAId==a&&x.LocalizacaoBId==b));
 public void Adicionar(Localizacao l){typeof(Localizacao).GetProperty("Id")!.SetValue(l,(long)Locais.Count+1);Locais.Add(l);}
 public void Adicionar(LigacaoLocalizacao l)=>Links.Add(l);
 public void Remover(LigacaoLocalizacao l)=>Links.Remove(l);
 public Task Guardar(CancellationToken ct)=>Task.CompletedTask;
 static LocalizacaoDto D(Localizacao l)=>new(l.Id,l.ArmazemId,l.Codigo,l.Tipo,l.Ativa);
 public Task<Pagina<LocalizacaoDto>> Listar(long? a,bool? ativa,int p,int t,CancellationToken ct){var q=Locais.Where(x=>(a==null||x.ArmazemId==a)&&(ativa==null||x.Ativa==ativa)).ToArray();return Task.FromResult(new Pagina<LocalizacaoDto>(q.Skip((p-1)*t).Take(t).Select(D).ToArray(),p,t,q.Length));}
 public Task<Pagina<LigacaoDto>> ListarLigacoes(long? a,int p,int t,CancellationToken ct){var q=Links.Where(x=>a==null||x.ArmazemId==a).ToArray();return Task.FromResult(new Pagina<LigacaoDto>(q.Skip((p-1)*t).Take(t).Select(x=>new LigacaoDto(x.ArmazemId,x.LocalizacaoAId,x.LocalizacaoBId)).ToArray(),p,t,q.Length));}
 public Task<Pagina<LocalizacaoDto>> Adjacentes(long id,long a,int p,int t,CancellationToken ct){var ids=Links.Where(x=>x.LocalizacaoAId==id||x.LocalizacaoBId==id).Select(x=>x.LocalizacaoAId==id?x.LocalizacaoBId:x.LocalizacaoAId).ToHashSet();var q=Locais.Where(x=>x.ArmazemId==a&&ids.Contains(x.Id)).ToArray();return Task.FromResult(new Pagina<LocalizacaoDto>(q.Skip((p-1)*t).Take(t).Select(D).ToArray(),p,t,q.Length));}
}
