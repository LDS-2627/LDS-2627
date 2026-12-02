namespace DockIn.Application.DTOs;

public sealed record NovoLoteEntradaDTO(
    long ArtigoId,
    string Referencia,
    DateOnly? Validade = null);
