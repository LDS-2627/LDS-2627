using DockIn.Application;
using DockIn.Domain;
using DockIn.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;
namespace DockIn.Infrastructure.IntegrationTests;

public sealed class PostgresI022Fixture : IAsyncLifetime
{
 public string ConnectionString { get; private set; } = "";
 private readonly string schema = "i022_test_" + Guid.NewGuid().ToString("N");
 private string baseConnection = "";
 public async Task InitializeAsync()
 {
  baseConnection = Environment.GetEnvironmentVariable("DOCKIN_TEST_POSTGRES")
   ?? throw new InvalidOperationException("Defina DOCKIN_TEST_POSTGRES para executar testes reais PostgreSQL. Não há sucesso simulado sem base.");
  await using var c=new NpgsqlConnection(baseConnection);await c.OpenAsync();
  await using(var cmd=new NpgsqlCommand($"CREATE SCHEMA {schema}",c)){await cmd.ExecuteNonQueryAsync();}
  var cs=new NpgsqlConnectionStringBuilder(baseConnection){SearchPath=schema};ConnectionString=cs.ConnectionString;
  await using var isolated=new NpgsqlConnection(ConnectionString);await isolated.OpenAsync();
  await using(var cmd=new NpgsqlCommand(await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory,"001-localizacoes.sql")),isolated)){await cmd.ExecuteNonQueryAsync();}
  await using(var cmd=new NpgsqlCommand("INSERT INTO armazem (id,nome,ativo) VALUES (1,'Norte',true),(2,'Sul',true),(3,'Inativo',false)",isolated)){await cmd.ExecuteNonQueryAsync();}
 }
 public DockInContext Contexto()=>new(new DbContextOptionsBuilder<DockInContext>().UseNpgsql(ConnectionString).Options);
 public async Task DisposeAsync()
 {
  if(string.IsNullOrEmpty(baseConnection))return;
  await using var c=new NpgsqlConnection(baseConnection);await c.OpenAsync();
  await using var cmd=new NpgsqlCommand($"DROP SCHEMA IF EXISTS {schema} CASCADE",c);await cmd.ExecuteNonQueryAsync();
 }
}
public sealed class LocalizacoesPostgresTests(PostgresI022Fixture f) : IClassFixture<PostgresI022Fixture>
{
 private async Task<T> Operar<T>(Func<LocalizacoesService,Task<T>> acao){await using var db=f.Contexto();return await acao(new(new LocalizacoesRepository(db)));}
 [Fact]public async Task DadosPersistidosCodigoDuplicadoEUnicidadePorArmazem()
 {
  var a=await Operar(s=>s.Criar(new(1,"PG-A","Zona"),default));
  var e=await Assert.ThrowsAsync<RegraException>(()=>Operar(s=>s.Criar(new(1," PG-A ","Zona"),default)));
  Assert.Equal(409,e.Status);
  await Operar(s=>s.Criar(new(2,"PG-A","Corredor"),default));
  await using var db=f.Contexto();var dados=await db.Localizacoes.AsNoTracking().Where(l=>l.Codigo=="PG-A").ToListAsync();
  Assert.Equal(2,dados.Count);Assert.Contains(dados,l=>l.Id==a.Id&&l.Tipo=="Zona"&&l.Ativa);
 }
 [Fact]public async Task LigacoesCanonicasDiretasERemocaoPreservamLocais()
 {
  var a=await Operar(s=>s.Criar(new(1,"PG-B1","Zona"),default));var b=await Operar(s=>s.Criar(new(1,"PG-B2","Zona"),default));var c=await Operar(s=>s.Criar(new(1,"PG-B3","Zona"),default));
  await Operar(s=>s.Ligar(a.Id,b.Id,default));await Operar(s=>s.Ligar(b.Id,c.Id,default));
  var e=await Assert.ThrowsAsync<RegraException>(()=>Operar(s=>s.Ligar(b.Id,a.Id,default)));Assert.Equal("LIGACAO_DUPLICADA",e.Codigo);
  var q=await Operar(s=>s.Adjacentes(a.Id,1,20,default));Assert.Equal(b.Id,Assert.Single(q.Itens).Id);
  await Operar(async s=>{await s.RemoverLigacao(a.Id,b.Id,default);return true;});
  await using var db=f.Contexto();Assert.Equal(3,await db.Localizacoes.CountAsync(l=>l.Codigo.StartsWith("PG-B")));
  Assert.False(await db.Ligacoes.AnyAsync(l=>l.LocalizacaoAId==a.Id&&l.LocalizacaoBId==b.Id));
 }
 [Fact]public async Task OperacoesInvalidasNaoPersistemAssociacoes()
 {
  var a=await Operar(s=>s.Criar(new(1,"PG-C1","Zona"),default));var b=await Operar(s=>s.Criar(new(2,"PG-C2","Zona"),default));
  await Assert.ThrowsAsync<RegraException>(()=>Operar(s=>s.Ligar(a.Id,b.Id,default)));
  await Assert.ThrowsAsync<RegraException>(()=>Operar(s=>s.Criar(new(3,"PG-INATIVO","Zona"),default)));
  await using var db=f.Contexto();Assert.False(await db.Localizacoes.AnyAsync(l=>l.Codigo=="PG-INATIVO"));
  Assert.False(await db.Ligacoes.AnyAsync(l=>l.LocalizacaoAId==a.Id&&l.LocalizacaoBId==b.Id));
 }
 [Fact]public async Task DuasCriacoesConcorrentesNaoPersistemCodigoDuplicado()
 {
  async Task<bool> Criar(){try{await Operar(s=>s.Criar(new(1,"PG-CONCORRENTE","Zona"),default));return true;}catch(RegraException e)when(e.Status==409){return false;}}
  var resultados=await Task.WhenAll(Criar(),Criar());Assert.Single(resultados.Where(x=>x));
  await using var db=f.Contexto();Assert.Equal(1,await db.Localizacoes.CountAsync(l=>l.ArmazemId==1&&l.Codigo=="PG-CONCORRENTE"));
 }
}
