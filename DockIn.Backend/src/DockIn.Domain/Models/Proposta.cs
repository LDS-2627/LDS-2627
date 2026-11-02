namespace DockIn.Domain.Models;

public sealed class Proposta
{
    public long Id { get; private set; }
    public long LicitacaoId { get; private set; }
    public long LicitadorId { get; private set; }
    public decimal ValorTotal { get; private set; }
    public int PrazoEntregaDias { get; private set; }
    public DateTimeOffset DataSubmissao { get; private set; }

    private Proposta()
    {
    }

    internal static Proposta Criar(long licitacaoId, long licitadorId, decimal valorTotal,
        int prazoEntregaDias, DateTimeOffset agora)
    {
        if (licitacaoId <= 0) throw new ArgumentOutOfRangeException(nameof(licitacaoId));

        if (licitadorId <= 0) throw new ArgumentOutOfRangeException(nameof(licitadorId));

        if (valorTotal <= 0 || valorTotal >= 1000000000000000m || decimal.Round(valorTotal, 2) != valorTotal)
            throw new ArgumentException(
                "O valor em EUR deve ser positivo, inferior a 10^15 e ter até duas casas decimais.",
                nameof(valorTotal));

        if (prazoEntregaDias <= 0) throw new ArgumentOutOfRangeException(nameof(prazoEntregaDias));

        return new Proposta
        {
            LicitacaoId = licitacaoId,
            LicitadorId = licitadorId,
            ValorTotal = valorTotal,
            PrazoEntregaDias = prazoEntregaDias,
            DataSubmissao = agora.ToUniversalTime()
        };
    }
}