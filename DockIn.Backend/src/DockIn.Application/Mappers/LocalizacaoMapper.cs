using DockIn.Application.DTOs.Localizacao;
using DockIn.Domain.Models;
namespace DockIn.Application.Mappers;

public static class LocalizacaoMapper
{
    public static LocalizacaoDTO ParaDTO(this Localizacao objeto) => new(objeto.Id, objeto.ArmazemId, objeto.Codigo, objeto.Tipo, objeto.Ativo);
}
