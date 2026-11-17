using DockIn.Application.DTOs;

namespace DockIn.Api.Contratos.Utilizadores;

public static class UtilizadoresMapeamento
{
    public static FiltroUtilizadoresDTO ParaFiltro(this ListarUtilizadoresRequest pedido)
    {
        return new FiltroUtilizadoresDTO(pedido.NumeroPagina, pedido.TamanhoPagina, pedido.Pesquisa, pedido.Ativo);
    }

    public static CriarUtilizadorDTO ParaEntrada(this CriarUtilizadorRequest pedido)
    {
        return new CriarUtilizadorDTO
        {
            Nome = pedido.Nome,
            Email = pedido.Email,
            PalavraPasse = pedido.PalavraPasse,
            Perfil = pedido.Perfil?.ToString()
        };
    }

    public static EditarUtilizadorDTO ParaEntrada(this EditarUtilizadorRequest pedido)
    {
        return new EditarUtilizadorDTO
        {
            Nome = pedido.Nome,
            Email = pedido.Email
        };
    }
}
