using DockIn.Application.DTOs;

namespace DockIn.Application.Interfaces.Auth;

public interface ISessoesStore
{
    void Criar(string tokenId, SessaoAutenticada sessao, DateTimeOffset expiraEm);
    SessaoAutenticada? Obter(string tokenId);
    void Remover(string tokenId);
}