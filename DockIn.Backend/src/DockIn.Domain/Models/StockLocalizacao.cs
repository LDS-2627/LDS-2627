namespace DockIn.Domain.Models;

public class StockLocalizacao
{
    public long Id { get; private set; }

    public long LocalizacaoId { get; private set; }

    public long LoteId { get; private set; }

    public decimal Quantidade { get; private set; }

    public long Versao { get; private set; }

    private StockLocalizacao()
    {
    }

    public static StockLocalizacao CriarVazio(long localizacaoId, long loteId)
    {
        return new StockLocalizacao
        {
            LocalizacaoId = localizacaoId,
            LoteId = loteId
        };
    }

    public void AlocarPara(StockLocalizacao destino,
        decimal quantidade,
        Lote lote,
        Artigo artigo)
    {
        if (lote.Id != LoteId || lote.ArtigoId != artigo.Id)
        {
            throw new ArgumentException("O lote ou o artigo não correspondem a esta existência.");
        }

        if (destino.LoteId != LoteId || destino.LocalizacaoId == LocalizacaoId)
        {
            throw new ArgumentException("O destino deve ser outra localização do mesmo lote.");
        }

        if (quantidade <= 0)
        {
            throw new ArgumentException("A quantidade deve ser positiva.", nameof(quantidade));
        }

        PoliticaQuantidade.ValidarQuantidade(artigo.Unidade, quantidade);

        if (quantidade > Quantidade)
        {
            throw new ArgumentException(
                "A quantidade é superior à disponível na localização de origem.",
                nameof(quantidade));
        }

        PoliticaQuantidade.ValidarQuantidade(artigo.Unidade, destino.Quantidade + quantidade);

        Quantidade -= quantidade;
        destino.Quantidade += quantidade;
    }
}