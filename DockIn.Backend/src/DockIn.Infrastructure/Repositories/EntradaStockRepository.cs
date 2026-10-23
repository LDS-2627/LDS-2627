using System.Data;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Stocks;
using DockIn.Domain.Entidades;
using Microsoft.Extensions.Configuration;
using Npgsql;
using NpgsqlTypes;
namespace DockIn.Infrastructure.Repositories;

// SQL explícito para o esquema aprovado: não depende das classes CLR da I022/I023.
public sealed class EntradaStockRepository(IConfiguration configuration) : IEntradaStockRepository
{
    private NpgsqlConnection CriarLigacao() => new(configuration.GetConnectionString("DockIn")
        ?? throw new ConfiguracaoPendenteException("Configurar ConnectionStrings__DockIn."));

    public async Task<ITransacaoEntradaStock> IniciarAsync(CancellationToken ct)
    {
        var connection = CriarLigacao();
        try
        {
            await connection.OpenAsync(ct);
            var transaction = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
            return new Transacao(connection, transaction, configuration);
        }
        catch { await connection.DisposeAsync(); throw; }
    }

    public async Task<MovimentoEntrada?> ObterMovimentoAsync(long id, long responsavelId, CancellationToken ct)
    {
        await using var connection = CriarLigacao();
        await connection.OpenAsync(ct);
        await using var command = new NpgsqlCommand("""
            SELECT id, stock_localizacao_id, utilizador_id, tipo, quantidade_anterior, quantidade_nova, data
            FROM public.operacao_stock WHERE id = @id AND utilizador_id = @responsavel
            """, connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("responsavel", responsavelId);
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? LerMovimento(reader) : null;
    }

    private static MovimentoEntrada LerMovimento(NpgsqlDataReader r) => new(r.GetInt64(0), r.GetInt64(1),
        r.GetInt64(2), r.GetString(3), r.GetDecimal(4), r.GetDecimal(5),
        new DateTimeOffset(DateTime.SpecifyKind(r.GetDateTime(6), DateTimeKind.Utc)));

    private sealed class Transacao(NpgsqlConnection connection, NpgsqlTransaction transaction,
        IConfiguration configuration) : ITransacaoEntradaStock
    {
        private NpgsqlCommand Command(string sql, params (string Nome, object Valor)[] parametros)
        {
            var command = new NpgsqlCommand(sql, connection, transaction);
            foreach (var (nome, valor) in parametros) command.Parameters.AddWithValue(nome, valor);
            return command;
        }

        public async Task<ArtigoParaEntrada?> ObterArtigoAsync(long id, CancellationToken ct)
        {
            await using var cmd = Command("""
                SELECT id, unidade_codigo, ativo FROM public.artigo WHERE id = @id FOR SHARE
                """, ("id", id));
            await using var r = await cmd.ExecuteReaderAsync(ct);
            if (!await r.ReadAsync(ct)) return null;
            var regra = configuration[$"I031:ValidadePorArtigo:{id}"];
            bool? exigeValidade = bool.TryParse(regra, out var valor) ? valor : null;
            return new(r.GetInt64(0), r.GetString(1), r.GetBoolean(2), exigeValidade);
        }
        public async Task<DestinoParaEntrada?> ObterDestinoAsync(long id, CancellationToken ct)
        {
            await using var cmd = Command("""
                SELECT l.armazem_id, l.ativa, a.ativo FROM public.localizacao l
                JOIN public.armazem a ON a.id = l.armazem_id WHERE l.id = @id FOR SHARE OF l, a
                """, ("id", id));
            await using var r = await cmd.ExecuteReaderAsync(ct);
            return await r.ReadAsync(ct) ? new(r.GetInt64(0), r.GetBoolean(1), r.GetBoolean(2)) : null;
        }
        public async Task<LoteEntrada?> ObterLoteAsync(long id, CancellationToken ct)
        {
            await using var cmd = Command("""
                SELECT id, artigo_id, armazem_id, referencia, validade FROM public.lote WHERE id = @id FOR SHARE
                """, ("id", id));
            await using var r = await cmd.ExecuteReaderAsync(ct);
            return await r.ReadAsync(ct) ? new(r.GetInt64(0), r.GetInt64(1), r.GetInt64(2), r.GetString(3),
                r.IsDBNull(4) ? null : r.GetFieldValue<DateOnly>(4)) : null;
        }
        public async Task<bool> ExisteReferenciaAsync(long artigoId, string referencia, CancellationToken ct)
        {
            await using var cmd = Command("""
                SELECT EXISTS(SELECT 1 FROM public.lote WHERE artigo_id = @artigo AND referencia = @referencia)
                """, ("artigo", artigoId), ("referencia", referencia));
            return (bool)(await cmd.ExecuteScalarAsync(ct))!;
        }
        public async Task<LoteEntrada> CriarLoteAsync(long artigoId, long armazemId, string referencia,
            DateOnly? validade, CancellationToken ct)
        {
            await using var cmd = Command("""
                INSERT INTO public.lote (artigo_id, armazem_id, referencia, validade)
                VALUES (@artigo, @armazem, @referencia, @validade) RETURNING id
                """, ("artigo", artigoId), ("armazem", armazemId), ("referencia", referencia));
            cmd.Parameters.Add("validade", NpgsqlDbType.Date).Value = (object?)validade ?? DBNull.Value;
            try
            {
                var id = (long)(await cmd.ExecuteScalarAsync(ct))!;
                return new(id, artigoId, armazemId, referencia, validade);
            }
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
            { throw new ConflitoException("Referência já existente neste artigo; utilize loteId.", ex); }
        }
        public async Task<StockEntrada> ObterOuCriarStockAsync(long localizacaoId, long loteId, CancellationToken ct)
        {
            // O índice único resolve a primeira entrada concorrente; FOR UPDATE serializa as seguintes.
            await using (var inserir = Command("""
                INSERT INTO public.stock_localizacao (localizacao_id, lote_id, quantidade, versao)
                VALUES (@localizacao, @lote, 0, 0) ON CONFLICT (localizacao_id, lote_id) DO NOTHING
                """, ("localizacao", localizacaoId), ("lote", loteId)))
                await inserir.ExecuteNonQueryAsync(ct);
            await using var cmd = Command("""
                SELECT id, versao, quantidade FROM public.stock_localizacao
                WHERE localizacao_id = @localizacao AND lote_id = @lote FOR UPDATE
                """, ("localizacao", localizacaoId), ("lote", loteId));
            await using var r = await cmd.ExecuteReaderAsync(ct);
            if (!await r.ReadAsync(ct)) throw new InvalidOperationException("Stock não disponível na transação.");
            return new(r.GetInt64(0), r.GetInt64(1), r.GetDecimal(2));
        }
        public async Task<MovimentoEntrada> GuardarEntradaAsync(StockEntrada stock, decimal novaQuantidade,
            long responsavelId, DateTimeOffset data, CancellationToken ct)
        {
            if (stock.Versao == long.MaxValue) throw new ConflitoException("Limite de versão do stock atingido.");
            await using (var cmd = Command("""
                UPDATE public.stock_localizacao SET quantidade = @nova, versao = versao + 1
                WHERE id = @id AND versao = @versao
                """, ("nova", novaQuantidade), ("id", stock.Id), ("versao", stock.Versao)))
            {
                if (await cmd.ExecuteNonQueryAsync(ct) != 1)
                    throw new ConflitoException("O stock foi alterado. Volte a consultar e repita a operação.");
            }
            await using var inserir = Command("""
                INSERT INTO public.operacao_stock
                (stock_localizacao_id, utilizador_id, tipo, quantidade_anterior, quantidade_nova, justificacao, data)
                VALUES (@stock, @responsavel, 'Entrada', @anterior, @nova, NULL, @data) RETURNING id
                """, ("stock", stock.Id), ("responsavel", responsavelId), ("anterior", stock.Quantidade),
                ("nova", novaQuantidade), ("data", data.ToUniversalTime()));
            var id = (long)(await inserir.ExecuteScalarAsync(ct))!;
            return new(id, stock.Id, responsavelId, "Entrada", stock.Quantidade, novaQuantidade, data.ToUniversalTime());
        }
        public Task ConfirmarAsync(CancellationToken ct) => transaction.CommitAsync(ct);
        public async ValueTask DisposeAsync()
        {
            // Npgsql reverte automaticamente uma transação que não foi confirmada.
            try { await transaction.DisposeAsync(); }
            finally { await connection.DisposeAsync(); }
        }
    }
}
