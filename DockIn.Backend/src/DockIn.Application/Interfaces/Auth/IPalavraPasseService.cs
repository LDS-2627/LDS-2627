using DockIn.Domain.Entidades;

namespace DockIn.Application.Interfaces.Auth;

public enum ResultadoVerificacaoPalavraPasse
{
    Invalida,
    Valida,
    RequerAtualizacao
}

public interface IPalavraPasseService
{
    string GerarHash(Utilizador utilizador, string palavraPasse);
    ResultadoVerificacaoPalavraPasse VerificarHash(Utilizador utilizador, string hash, string palavraPasse);
}