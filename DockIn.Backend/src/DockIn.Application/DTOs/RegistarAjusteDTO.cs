namespace DockIn.Application.DTOs;

public sealed record RegistarAjusteDTO(
    long LocalizacaoId,
    long LoteId,
    decimal Quantidade,
    string? Justificacao,
    long VersaoObservada);
