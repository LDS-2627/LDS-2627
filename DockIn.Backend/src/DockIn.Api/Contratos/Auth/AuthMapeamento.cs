using DockIn.Application.DTOs;

namespace DockIn.Api.Contratos.Auth;

public static class AuthMapeamento
{
    public static LoginDTO ParaEntrada(this LoginRequest pedido)
    {
        return new LoginDTO
        {
            Email = pedido.Email,
            PalavraPasse = pedido.PalavraPasse,
            Plataforma = pedido.Plataforma
        };
    }
}
