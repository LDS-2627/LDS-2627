using DockIn.Domain;
namespace DockIn.Application;
public sealed class LocalizacoesService(ILocalizacoesRepository repo) : ILocalizacoesService
{
 private static LocalizacaoDto Dto(Localizacao l) => new(l.Id,l.ArmazemId,l.Codigo,l.Tipo,l.Ativa);
 private static LigacaoDto Dto(LigacaoLocalizacao l) => new(l.ArmazemId,l.LocalizacaoAId,l.LocalizacaoBId);
 private static void Paginar(int p,int t) {
  if(p<1 || t is <1 or >100 || ((long)p-1)*t>int.MaxValue)
   throw new RegraException(400,"PAGINACAO_INVALIDA","numeroPagina >= 1; tamanhoPagina entre 1 e 100.");
 }
 private async Task CodigoLivre(long a,string c,long id,CancellationToken ct) {
  if(await repo.CodigoExiste(a,c,id,ct))throw new RegraException(409,"CODIGO_DUPLICADO","O código já existe neste armazém.");
 }
 public Task<Pagina<LocalizacaoDto>> Listar(long? a,bool? ativa,int p,int t,CancellationToken ct) {
  Paginar(p,t);if(a.HasValue)Guard.Id(a.Value);return repo.Listar(a,ativa,p,t,ct);
 }
 public async Task<LocalizacaoDto> Obter(long id,CancellationToken ct) => Dto(await repo.Local(Guard.Id(id),ct));
 public Task<LocalizacaoDto> Criar(CriarLocalizacaoPedido p,CancellationToken ct) => repo.Transacao(async()=> {
  if(!p.ArmazemId.HasValue)throw new RegraException(400,"DADOS_INVALIDOS","armazemId obrigatório.");
  var l=Localizacao.Criar(p.ArmazemId.Value,p.Codigo,p.Tipo);
  await repo.BloquearArmazemAtivo(l.ArmazemId,ct);await CodigoLivre(l.ArmazemId,l.Codigo,0,ct);
  repo.Adicionar(l);await repo.Guardar(ct);return Dto(l);
 },ct);
 public Task<LocalizacaoDto> Alterar(long id,AlterarLocalizacaoPedido p,CancellationToken ct)=>repo.Transacao(async()=> {
  var l=await repo.Local(Guard.Id(id),ct);await repo.BloquearArmazemAtivo(l.ArmazemId,ct);
  var codigo=Guard.Texto(p.Codigo,"codigo");var tipo=Guard.Texto(p.Tipo,"tipo");
  await CodigoLivre(l.ArmazemId,codigo,l.Id,ct);l.AlterarDados(codigo,tipo);return Dto(l);
 },ct);
 public Task<LocalizacaoDto> Estado(long id,bool ativa,CancellationToken ct)=>repo.Transacao(async()=> {
  var l=await repo.Local(Guard.Id(id),ct);await repo.BloquearArmazemAtivo(l.ArmazemId,ct);
  if(ativa)l.Ativar();else l.Inativar();return Dto(l);
 },ct);
 public Task<Pagina<LigacaoDto>> Ligacoes(long? a,int p,int t,CancellationToken ct) {
  Paginar(p,t);if(a.HasValue)Guard.Id(a.Value);return repo.ListarLigacoes(a,p,t,ct);
 }
 public Task<LigacaoDto> Ligar(long a,long b,CancellationToken ct)=>repo.Transacao(async()=> {
  var ids=LigacaoLocalizacao.Canonizar(a,b);var la=await repo.Local(ids.A,ct);var lb=await repo.Local(ids.B,ct);
  var g=LigacaoLocalizacao.Criar(la,lb);await repo.BloquearArmazemAtivo(g.ArmazemId,ct);
  if(await repo.Ligacao(ids.A,ids.B,ct)is not null)
   throw new RegraException(409,"LIGACAO_DUPLICADA","Já existe uma ligação entre estas localizações.");
  repo.Adicionar(g);return Dto(g);
 },ct);
 public async Task RemoverLigacao(long a,long b,CancellationToken ct) {
  await repo.Transacao(async()=> {
   var ids=LigacaoLocalizacao.Canonizar(a,b);var la=await repo.Local(ids.A,ct);var lb=await repo.Local(ids.B,ct);
   var g=LigacaoLocalizacao.Criar(la,lb);await repo.BloquearArmazemAtivo(g.ArmazemId,ct);
   var atual=await repo.Ligacao(ids.A,ids.B,ct);if(atual is not null)repo.Remover(atual);return true;
  },ct);
 }
 public async Task<Pagina<LocalizacaoDto>> Adjacentes(long id,int p,int t,CancellationToken ct) {
  Paginar(p,t);var l=await repo.Local(Guard.Id(id),ct);return await repo.Adjacentes(l.Id,l.ArmazemId,p,t,ct);
 }
}
