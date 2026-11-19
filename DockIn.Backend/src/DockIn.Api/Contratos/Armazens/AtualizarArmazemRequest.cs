namespace DockIn.Api.Contratos.Armazens;

public sealed record AtualizarArmazemRequest(
    string? Nome,
    string? Descricao);
