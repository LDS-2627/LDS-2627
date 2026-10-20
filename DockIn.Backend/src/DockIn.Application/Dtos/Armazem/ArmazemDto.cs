namespace DockIn.Application.Dtos.Armazem;

public sealed record ArmazemDto(
    string Id,
    string Nome,
    string? Descricao,
    bool Ativo);