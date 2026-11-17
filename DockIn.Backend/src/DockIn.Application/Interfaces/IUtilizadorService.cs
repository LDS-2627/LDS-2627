using DockIn.Application.DTOs;

namespace DockIn.Application.Interfaces;

public interface IUtilizadorService
{
    Task<UtilizadorRespostaDTO> CriarUtilizador(CriarUtilizadorDTO dto);

    Task<UtilizadorRespostaDTO> EditarUtilizador(
        long id, EditarUtilizadorDTO dto);

    Task<UtilizadorRespostaDTO> AlterarPerfil(long id, string? perfil);

    Task<UtilizadorRespostaDTO> AlterarEstado(long id, bool ativo);

    Task<UtilizadorRespostaDTO> AtivarConta(long id);

    Task<UtilizadorRespostaDTO> DesativarConta(long id);

    Task<UtilizadorRespostaDTO> ObterUtilizador(long id);

    Task<PaginaUtilizadorDTO> ListarUtilizadores(FiltroUtilizadoresDTO filtro);
}