namespace DockIn.Application.DTOs;

public class PaginaUtilizadorDTO
{
    public List<UtilizadorRespostaDTO> Itens { get; set; } = [];
    public int NumeroPagina { get; set; }
    public int TamanhoPagina { get; set; }
    public string Total { get; set; } = "0";
}
