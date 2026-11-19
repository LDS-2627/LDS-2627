namespace DockIn.Api.Contratos.Movimentos;

public sealed record RegistarSaidaRequest(
    decimal Quantidade,
    long LoteId,
    long LocalizacaoId);
