using DockIn.Application.DTOs;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Models;
using DockIn.Domain.Entidades;

namespace DockIn.Application.Mappers;

public static class AutenticacaoMapper
{
    public static SessaoRespostaDTO ParaSessaoRespostaDTO(TokenGerado token, Utilizador utilizador)
    {
        return new SessaoRespostaDTO
        {
            AccessToken = token.Valor,
            TokenType = "Bearer",
            ExpiraEm = token.ExpiraEm.UtcDateTime,
            Utilizador = UtilizadorMapper.ParaUtilizadorAutenticadoDTO(utilizador)
        };
    }
}
