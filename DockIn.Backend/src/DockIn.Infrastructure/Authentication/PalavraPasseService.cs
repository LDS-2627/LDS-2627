using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Domain.Entidades;
using Microsoft.AspNetCore.Identity;

namespace DockIn.Infrastructure.Authentication;

public class PalavraPasseService : IPalavraPasseService
{
    private readonly PasswordHasher<Utilizador> _hasher = new();

    public string GerarHash(Utilizador utilizador, string palavraPasse)
    {
        return _hasher.HashPassword(utilizador, palavraPasse);
    }

    public ResultadoVerificacaoPalavraPasse VerificarHash(Utilizador utilizador, string hash, string palavraPasse)
    {
        var resultado = _hasher.VerifyHashedPassword(utilizador, hash, palavraPasse);
        if (resultado == PasswordVerificationResult.Success)
        {
            return ResultadoVerificacaoPalavraPasse.Valida;
        }

        if (resultado == PasswordVerificationResult.SuccessRehashNeeded)
        {
            return ResultadoVerificacaoPalavraPasse.RequerAtualizacao;
        }

        return ResultadoVerificacaoPalavraPasse.Invalida;
    }
}