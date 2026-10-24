using System.Globalization;
using System.Security.Claims;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Stocks;

namespace DockIn.Api.Authentication;

public sealed class OperadorEntradaHttp(IHttpContextAccessor accessor) : IOperadorEntradaAtual
{
    public long ExigirOperadorMobile()
    {
        var user = accessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
            throw new UnauthorizedAccessException("É necessário iniciar sessão.");
        if (!user.IsInRole("Operador") || user.FindFirstValue("plataforma") != "Mobile")
            throw new AcessoNegadoException("Entrada reservada ao Operador no Mobile.");
        if (!long.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), NumberStyles.None,
                CultureInfo.InvariantCulture, out var id) || id <= 0)
            throw new UnauthorizedAccessException("Responsável inválido.");
        return id;
    }
}