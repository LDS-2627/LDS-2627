namespace DockIn.Application.DTOs;

public record RegistarSaidaDTO(
    decimal Quantidade,
    long LoteId,
    long LocalizacaoId);
