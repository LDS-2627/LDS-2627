namespace DockIn.Application.DTOs.Armazem;

public sealed record ArmazemDTO(
    string Id,
    string Nome,
    string? Descricao,
    bool Ativo);