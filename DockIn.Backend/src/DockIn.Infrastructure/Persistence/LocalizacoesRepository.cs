using System.Data;
using DockIn.Domain;
using DockIn.Application;
using Microsoft.EntityFrameworkCore;
using Npgsql;
namespace DockIn.Infrastructure;

public sealed class LocalizacoesRepository(DockInContext db) : ILocalizacoesRepository
{
    private static LocalizacaoDto Dto(Localizacao l) => new(l.Id, l.ArmazemId, l.Codigo, l.Tipo, l.Ativa);
    private static LigacaoDto Dto(LigacaoLocalizacao l) => new(l.ArmazemId, l.LocalizacaoAId, l.LocalizacaoBId);
    private static void Paginar(int pagina, int tamanho)
    {
        if (pagina < 1 || tamanho is < 1 or > 100 || ((long)pagina - 1) * tamanho > int.MaxValue)
            throw new RegraException(400, "PAGINACAO_INVALIDA", "numeroPagina >= 1; tamanhoPagina entre 1 e 100.");
    }
    public async Task<Localizacao> Local(long id, CancellationToken ct)
    {
        Guard.Id(id);
        return await db.Localizacoes.SingleOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new RegraException(404, "LOCALIZACAO_INEXISTENTE", "Localização não encontrada.");
    }
    public async Task BloquearArmazemAtivo(long id, CancellationToken ct)
    {
        Guard.Id(id);
        var itens = await db.Armazens.FromSqlInterpolated($"SELECT * FROM armazem WHERE id = {id} FOR UPDATE").ToListAsync(ct);
        var a = itens.SingleOrDefault() ?? throw new RegraException(404, "ARMAZEM_INEXISTENTE", "Armazém não encontrado.");
        a.ExigirAtivo();
    }
    // Serialização no armazém e restrições SQL protegem a organização sob pedidos simultâneos.
    public async Task<T> Transacao<T>(Func<Task<T>> operacao, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            var resultado = await operacao();
            await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return resultado;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == "23505")
        {
            throw new RegraException(409, "REGISTO_DUPLICADO", "Já existe um código ou ligação equivalente.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState is "40001" or "40P01")
        {
            throw new RegraException(409, "CONFLITO_CONCORRENCIA", "A organização foi alterada em simultâneo; volte a consultar e repetir.");
        }
        catch (PostgresException ex) when (ex.SqlState is "40001" or "40P01")
        {
            throw new RegraException(409, "CONFLITO_CONCORRENCIA", "Operação concorrente; volte a consultar e repetir.");
        }
    }
    public async Task<Pagina<LocalizacaoDto>> Listar(long? armazemId, bool? ativa, int pagina, int tamanho, CancellationToken ct)
    {
        Paginar(pagina, tamanho); if (armazemId.HasValue) Guard.Id(armazemId.Value);
        var q = db.Localizacoes.AsNoTracking().AsQueryable();
        if (armazemId.HasValue) q = q.Where(x => x.ArmazemId == armazemId.Value);
        if (ativa.HasValue) q = q.Where(x => x.Ativa == ativa.Value);
        var total = await q.CountAsync(ct);
        var dados = await q.OrderBy(x => x.Id).Skip((pagina - 1) * tamanho).Take(tamanho).ToListAsync(ct);
        return new(dados.Select(Dto).ToArray(), pagina, tamanho, total);
    }
    public async Task<Pagina<LigacaoDto>> ListarLigacoes(long? armazemId, int pagina, int tamanho, CancellationToken ct)
    {
        Paginar(pagina, tamanho); if (armazemId.HasValue) Guard.Id(armazemId.Value);
        var q = db.Ligacoes.AsNoTracking().AsQueryable();
        if (armazemId.HasValue) q = q.Where(x => x.ArmazemId == armazemId.Value);
        var total = await q.CountAsync(ct);
        var dados = await q.OrderBy(x => x.LocalizacaoAId).ThenBy(x => x.LocalizacaoBId)
            .Skip((pagina - 1) * tamanho).Take(tamanho).ToListAsync(ct);
        return new(dados.Select(Dto).ToArray(), pagina, tamanho, total);
    }
    public async Task<Pagina<LocalizacaoDto>> Adjacentes(long id, long armazem, int pagina, int tamanho, CancellationToken ct)
    {
        Paginar(pagina, tamanho);
        var ids = db.Ligacoes.Where(x => x.ArmazemId == armazem &&
            (x.LocalizacaoAId == id || x.LocalizacaoBId == id))
            .Select(x => x.LocalizacaoAId == id ? x.LocalizacaoBId : x.LocalizacaoAId);
        var q = db.Localizacoes.AsNoTracking().Where(x => x.ArmazemId == armazem && ids.Contains(x.Id));
        var total = await q.CountAsync(ct);
        var dados = await q.OrderBy(x => x.Id).Skip((pagina - 1) * tamanho).Take(tamanho).ToListAsync(ct);
        // Topologia física: locais inativos permanecem visíveis com o estado explícito.
        return new(dados.Select(Dto).ToArray(), pagina, tamanho, total);
    }
 public Task<bool> CodigoExiste(long a,string c,long exceto,CancellationToken ct)=>db.Localizacoes.AnyAsync(x=>x.ArmazemId==a && x.Codigo==c && x.Id!=exceto,ct);
 public async Task<LigacaoLocalizacao?> Ligacao(long a,long b,CancellationToken ct)=>await db.Ligacoes.FindAsync([a,b],ct);
 public void Adicionar(Localizacao l)=>db.Localizacoes.Add(l);
 public void Adicionar(LigacaoLocalizacao l)=>db.Ligacoes.Add(l);
 public void Remover(LigacaoLocalizacao l)=>db.Ligacoes.Remove(l);
 public async Task Guardar(CancellationToken ct)=>await db.SaveChangesAsync(ct);

}
