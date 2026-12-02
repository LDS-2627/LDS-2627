using DockIn.Application.Models;
using DockIn.Domain.Entidades;

namespace DockIn.Application.Interfaces.Auth;

public interface ITokenService
{
    TokenGerado Criar(Utilizador utilizador);
}
