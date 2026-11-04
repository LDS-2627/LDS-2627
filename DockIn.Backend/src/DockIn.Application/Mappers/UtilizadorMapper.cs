using System.Globalization;
using DockIn.Application.DTOs;
using DockIn.Domain.Entidades;

namespace DockIn.Application.Mappers;

public static class UtilizadorMapper
{
    public static UtilizadorAutenticadoDTO ParaUtilizadorAutenticadoDTO(Utilizador u)
    {
        return new()
        {
            Id = u.Id.ToString(CultureInfo.InvariantCulture),
            Nome = u.Nome,
            Email = u.EmailNormalizado,
            Perfil = u.Perfil.ToString(),
            Ativo = u.Ativo
        };
    }

    public static UtilizadorRespostaDTO ParaUtilizadorRespostaDTO(Utilizador u)
    {
        return new()
        {
            Id = u.Id.ToString(CultureInfo.InvariantCulture),
            Nome = u.Nome,
            Email = u.EmailNormalizado,
            Perfil = u.Perfil,
            Ativo = u.Ativo
        };
    }

    public static List<UtilizadorRespostaDTO> ParaListaUtilizadorRespostaDTO(IEnumerable<Utilizador> users)
    {
        return users.Select(ParaUtilizadorRespostaDTO).ToList();
    }
}