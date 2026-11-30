using DockIn.Domain.Enums;

namespace DockIn.Domain.Models;

public class StockLocalizacao
{
    public long Id { get; private set; }

    public long LocalizacaoId { get; private set; }

    public long LoteId { get; private set; }

    public decimal Quantidade { get; private set; }

    public long Versao { get; private set; }

    public Lote Lote { get; private set; } = null!;

    public Localizacao Localizacao { get; private set; } = null!;

    private StockLocalizacao()
    {
    }

    public static StockLocalizacao CriarVazio(Localizacao localizacao, Lote lote)
    {
        return new StockLocalizacao
        {
            LocalizacaoId = localizacao.Id,
            Localizacao = localizacao,
            LoteId = lote.Id,
            Lote = lote
        };
    }

    public OperacaoStock RegistarEntrada(decimal quantidade,
        Lote lote,
        Artigo artigo,
        long utilizadorId,
        DateTimeOffset agora)
    {
        ValidarLote(lote, artigo);

        if (lote.Validade < DateOnly.FromDateTime(agora.UtcDateTime))
        {
            throw new ArgumentException("Não é possível dar entrada num lote expirado.");
        }

        ValidarQuantidadeOperacao(artigo.Unidade, quantidade);

        decimal quantidadeResultante = Quantidade + quantidade;
        PoliticaQuantidade.ValidarQuantidade(artigo.Unidade, quantidadeResultante);

        return Aplicar(TipoOperacaoStock.Entrada, quantidadeResultante, null, utilizadorId, agora);
    }

    public OperacaoStock RegistarSaida(decimal quantidade,
        Lote lote,
        Artigo artigo,
        long utilizadorId,
        DateTimeOffset agora)
    {
        ValidarLote(lote, artigo);
        ValidarQuantidadeOperacao(artigo.Unidade, quantidade);

        if (quantidade > Quantidade)
        {
            throw new ArgumentException("A quantidade é superior à disponível nesta localização.");
        }

        return Aplicar(TipoOperacaoStock.Saida, Quantidade - quantidade, null, utilizadorId, agora);
    }

    public OperacaoStock Ajustar(decimal novaQuantidade,
        string justificacao,
        Lote lote,
        Artigo artigo,
        long utilizadorId,
        DateTimeOffset agora)
    {
        ValidarLote(lote, artigo);
        PoliticaQuantidade.ValidarQuantidade(artigo.Unidade, novaQuantidade);

        // F014: um ajuste para a mesma quantidade não é uma alteração efetiva — sem movimento nem nova versão.
        if (novaQuantidade == Quantidade)
        {
            throw new ArgumentException("A quantidade contada deve ser diferente da quantidade atual.",
                nameof(novaQuantidade));
        }

        return Aplicar(TipoOperacaoStock.Ajuste, novaQuantidade, justificacao, utilizadorId, agora);
    }

    public void AlocarPara(StockLocalizacao destino,
        decimal quantidade,
        Lote lote,
        Artigo artigo)
    {
        ValidarLote(lote, artigo);

        if (destino.LoteId != LoteId || destino.LocalizacaoId == LocalizacaoId)
        {
            throw new ArgumentException("O destino deve ser outra localização do mesmo lote.");
        }

        ValidarQuantidadeOperacao(artigo.Unidade, quantidade);

        if (quantidade > Quantidade)
        {
            throw new ArgumentException("A quantidade é superior à disponível na localização de origem.",
                nameof(quantidade));
        }

        PoliticaQuantidade.ValidarQuantidade(artigo.Unidade, destino.Quantidade + quantidade);

        Quantidade -= quantidade;
        destino.Quantidade += quantidade;

        AvancarVersao();
        destino.AvancarVersao();
    }

    // O EF só compara o Versao no UPDATE; quem o faz subir é o domínio, sempre que a quantidade muda.
    private void AvancarVersao()
    {
        Versao++;
    }

    // O movimento é criado antes de alterar a quantidade, para que uma recusa não deixe o stock alterado.
    private OperacaoStock Aplicar(TipoOperacaoStock tipo,
        decimal quantidadeResultante,
        string? justificacao,
        long utilizadorId,
        DateTimeOffset agora)
    {
        var operacao = OperacaoStock.Criar(this, utilizadorId, tipo, quantidadeResultante, justificacao, agora);
        Quantidade = quantidadeResultante;
        AvancarVersao();

        return operacao;
    }

    private void ValidarLote(Lote lote, Artigo artigo)
    {
        if (lote.Id != LoteId || lote.ArtigoId != artigo.Id)
        {
            throw new ArgumentException("O lote ou o artigo não correspondem a esta existência.");
        }
    }

    private static void ValidarQuantidadeOperacao(UnidadeMedida unidade, decimal quantidade)
    {
        if (quantidade <= 0)
        {
            throw new ArgumentException("A quantidade deve ser positiva.", nameof(quantidade));
        }

        PoliticaQuantidade.ValidarQuantidade(unidade, quantidade);
    }
}
