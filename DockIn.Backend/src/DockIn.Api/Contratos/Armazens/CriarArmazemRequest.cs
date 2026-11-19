namespace DockIn.Api.Contratos.Armazens;

public sealed record CriarArmazemRequest(
    string? Nome,
    string? Descricao);
