using DockIn.Application.DTOs;

namespace DockIn.Application.Interfaces.Auth;

public interface IAuthService
{
    Task<SessaoRespostaDTO> LoginAsync(LoginDTO dto);
    Task<SessaoAutenticada?> ValidarAsync(string tokenId, long id);
    void Logout(string tokenId);
    Task<UtilizadorAutenticadoDTO> ObterAtualAsync(long id);
}