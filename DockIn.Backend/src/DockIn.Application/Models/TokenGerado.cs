namespace DockIn.Application.Interfaces.Auth;

public class TokenGerado
{
    public string Id { get; set; } = string.Empty;

    public string Valor { get; set; } = string.Empty;

    public DateTimeOffset ExpiraEm { get; set; }
}
