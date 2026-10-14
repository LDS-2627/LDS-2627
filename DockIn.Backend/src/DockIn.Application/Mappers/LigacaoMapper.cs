using DockIn.Application.Dtos.Ligacao;
using DockIn.Domain.Entities;
namespace DockIn.Application.Mappers;

public static class LigacaoMapper
{
    public static LigacaoDto ToDto(this LigacaoLocalizacao objeto) => new(objeto.ArmazemId, objeto.LocalizacaoAId, objeto.LocalizacaoBId);
}
