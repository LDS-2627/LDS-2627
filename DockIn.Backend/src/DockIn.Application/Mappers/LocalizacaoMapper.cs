using DockIn.Application.Dtos.Localizacao;
using DockIn.Domain.Models;
namespace DockIn.Application.Mappers;

public static class LocalizacaoMapper
{
    public static LocalizacaoDto ToDto(this Localizacao objeto) => new(objeto.LocalizacaoId, objeto.ArmazemId, objeto.Codigo, objeto.Tipo, objeto.Ativo);
}
