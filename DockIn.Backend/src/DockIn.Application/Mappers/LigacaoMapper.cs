using DockIn.Application.DTOs.Ligacao;
using DockIn.Domain.Models;
namespace DockIn.Application.Mappers;

public static class LigacaoMapper
{
    public static LigacaoDTO ParaDTO(this LigacaoLocalizacao objeto) => new(objeto.ArmazemId, objeto.LocalizacaoAId, objeto.LocalizacaoBId);
}
