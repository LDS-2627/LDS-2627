namespace DockIn.Domain.Models;

public sealed record PoliticaValidade(DateOnly DataReferencia)
{
    public int AntecedenciaDias => 30;

    public bool IncluirExpirados => true;

    public bool IncluirQuantidadeZero => false;

    public DateOnly DataLimite => DataReferencia.AddDays(AntecedenciaDias);

    public bool Sinalizar(DateOnly? validade, decimal quantidade)
    {
        return quantidade > 0 &&
               validade.HasValue &&
               validade.Value <= DataLimite;
    }

    public bool Expirado(DateOnly validade)
    {
        return validade < DataReferencia;
    }
}