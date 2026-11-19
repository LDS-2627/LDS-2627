namespace DockIn.Application.DTOs.Existencias;

public record AlocarStockDTO(
    long LoteId,
    long LocalizacaoOrigemId,
    long LocalizacaoDestinoId,
    decimal Quantidade);
