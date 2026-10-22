
namespace DockIn.Application.Models.Consultas;

public sealed record PoliticaValidade
{
    public DateOnly DataReferencia { get; init; }

    public int AntecedenciaDias { get; init; } = 30;

    public bool IncluirExpirados { get; init; } = true;

    public bool IncluirQuantidadeZero { get; init; } = false;

    // Último dia incluído nos alertas.
    public DateOnly DataLimite =>
        DataReferencia.AddDays(AntecedenciaDias);

    // Verifica se o lote deve aparecer nos alertas.
    public bool Sinalizar(DateOnly? validade, decimal quantidade)
    {
        if (!validade.HasValue)
            return false;

        if (!IncluirQuantidadeZero && quantidade <= 0)
            return false;

        if (!IncluirExpirados && validade.Value < DataReferencia)
            return false;

        return validade.Value <= DataLimite;
    }

    // Um lote está expirado quando a validade
    // é anterior à data de referência.
    public bool Expirado(DateOnly validade)
    {
        return validade < DataReferencia;
    }
}
