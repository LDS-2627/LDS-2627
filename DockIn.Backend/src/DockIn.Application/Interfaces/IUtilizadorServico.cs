using DockIn.Application.DTOs;
using DockIn.Domain.Enums;

namespace DockIn.Application.Interfaces;

public interface IUtilizadorServico
{
    Task<UtilizadorRespostaDTO> CriarUtilizador(CriarUtilizadorDTO dto);

    Task<UtilizadorRespostaDTO> EditarUtilizador(
        long id, EditarUtilizadorDTO dto);

    Task<UtilizadorRespostaDTO> AlterarPerfil(long id, Perfil perfil);

    Task<UtilizadorRespostaDTO> AlterarEstado(long id, bool ativo);

    Task<UtilizadorRespostaDTO> AtivarConta(long id);

    Task<UtilizadorRespostaDTO> DesativarConta(long id);

    Task<UtilizadorRespostaDTO> ObterUtilizador(long id);

    Task<PaginaUtilizadorDTO> ListarUtilizadores(
        int pagina = 1,
        int tamanho = 30,
        string? pesquisa = null,
        bool? ativo = null);
}