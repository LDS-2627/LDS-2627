using System.Security.Claims;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;

namespace DockIn.Api.Authentication;

public sealed class AutorizacaoAtual(IHttpContextAccessor accessor) : IAutorizacao
{
    public void ExigirGestaoUtilizadores()
    {
        var user = accessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
            throw new UnauthorizedAccessException("É necessário iniciar sessão.");
        if (!user.IsInRole("Administrador") || user.FindFirstValue("plataforma") != "Web")
            throw new AcessoNegadoException("A gestão de utilizadores exige Administrador na Web.");
    }

    public void ExigirConsultaExistencias()
    {
        var user = accessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
        {
            throw new UnauthorizedAccessException("É necessário iniciar sessão.");
        }

        if (!user.IsInRole("GestorStock") || user.FindFirstValue("plataforma") is not ("Web" or "Mobile"))
        {
            throw new AcessoNegadoException("A consulta de existências exige GestorStock na Web ou no Mobile.");
        }
    }

    public void ExigirPesquisaInventario()
    {
        var user = accessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
            throw new UnauthorizedAccessException("É necessário iniciar sessão.");

        var plataforma = user.FindFirstValue("plataforma");
        if (!(user.IsInRole("GestorStock") && plataforma is "Web" or "Mobile") &&
            !(user.IsInRole("Operador") && plataforma == "Mobile"))
            throw new AcessoNegadoException("A pesquisa de inventário exige GestorStock na Web/Mobile ou Operador no Mobile.");
    }

    public void ExigirAlocacaoStock()
    {
        var user = accessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
        {
            throw new UnauthorizedAccessException("É necessário iniciar sessão.");
        }

        if (!user.IsInRole("GestorStock") || user.FindFirstValue("plataforma") != "Web")
        {
            throw new AcessoNegadoException("A alocação de stock exige GestorStock na Web.");
        }
    }
}