namespace DockIn.Application.DTOs;

public class SessaoRespostaDTO
{
    public string AccessToken { get; set; } = string.Empty;
    public string TokenType { get; set; } = "Bearer";
    public DateTime ExpiraEm { get; set; }
    public UtilizadorAutenticadoDTO Utilizador { get; set; } = new UtilizadorAutenticadoDTO();
}
