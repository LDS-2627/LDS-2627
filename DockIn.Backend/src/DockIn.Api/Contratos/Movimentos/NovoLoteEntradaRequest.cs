namespace DockIn.Api.Contratos.Movimentos;

public sealed record NovoLoteEntradaRequest(
    long ArtigoId,
    string Referencia,
    DateOnly? Validade = null);
