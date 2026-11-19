namespace DockIn.Application.DTOs.Licitacoes;

public sealed record FiltrarHistoricoConsultas(
    int pagina = 1,
    int tamanho = 30);
