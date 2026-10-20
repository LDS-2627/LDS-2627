using DockIn.Domain.Entidades;

namespace DockIn.Application.Interfaces;

public interface ITokenService
{
    TokenGerado Criar(Utilizador utilizador);
}
