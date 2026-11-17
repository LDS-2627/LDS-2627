namespace DockIn.Api.Contratos.Licitacoes;

// Os nomes dos parâmetros são os da query string (?pagina=&tamanho=).
public sealed record HistoricoLicitacoesRequest(
    int pagina = 1,
    int tamanho = 30);
