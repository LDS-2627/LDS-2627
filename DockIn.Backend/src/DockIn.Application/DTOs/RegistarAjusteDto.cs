namespace DockIn.Application.DTOs;

public sealed record RegistarAjusteDto(
    long LocalizacaoId,
    long LoteId,
    decimal Quantidade,
    string? Justificacao,
    long VersaoObservada);
